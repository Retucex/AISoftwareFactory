#!/usr/bin/env node
// Reference-task benchmark across toolkit versions (TASK-28, docs/benchmarks.md §4).
//
//   node tools/bench/compare.mjs [--ref REF]... [--tier TIER]... [--tasks a,b] [--trials N] [--agent FILE]
//                                [--out DIR] [--keep] [--dry-run | --solution]
//   --ref        toolkit tag, branch or commit; give two to compare them (default: HEAD)
//   --tier       fast, default or deep (decision-13): run on that tier's model instead of the agent config's
//                `model`; give two to compare them at one ref
//   --tasks      reference tasks to run, from tools/bench/tasks/ (default: all)
//   --dry-run    build each run's folders only; no agent
//   --solution   apply each task's reference solution instead of an agent: checks the checks, costs nothing
//
// For every ref, task and trial it builds a fresh workspace from the toolkit at
// that ref (its templates, CLI and `factory register` of a small product repo at
// footprint none), adds the task's fixture, runs one headless agent session on
// the task's prompt, then checks the outcome with no model judge: hidden tests,
// task status, which files changed. Reports pass^k, the median and spread of
// cost-weighted tokens, and how the agent read (whole files versus frontmatter,
// ranges and the index). Fixtures, checks and the agent config come from this
// checkout, so two refs differ only in the toolkit put in front of the agent.
import { spawnSync } from "node:child_process";
import { cpSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import {
  agentEnv, bench, benchRelease, changedFiles, commitAll, defaultWeights, extractToolkit, filesRead, kilo, median,
  passHatK, readProfile, releaseDir, renderWorkspace, sh, usd, weighted,
} from "./lib.mjs";

const tasksDir = join(bench, "tasks");
const tierNames = ["fast", "default", "deep"];
const productUrl = "https://example.invalid/acme/widget.git";

export function parseArgs(argv) {
  const o = { refs: [], tiers: null, tasks: null, trials: 3, out: null, keep: false, dryRun: false, solution: false, agent: null };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i], next = () => {
      if (i + 1 >= argv.length) throw new Error(`${a} needs a value`);
      return argv[++i];
    };
    if (a === "--ref") o.refs.push(next());
    else if (a === "--tier") {
      const t = next();
      if (!tierNames.includes(t)) throw new Error(`--tier must be fast, default or deep, not ${t}`);
      (o.tiers ??= []).push(t);
    } else if (a === "--tasks") o.tasks = next().split(",").map((s) => s.trim()).filter(Boolean);
    else if (a === "--trials") {
      o.trials = Number(next());
      if (!Number.isInteger(o.trials) || o.trials < 1) throw new Error("--trials must be a whole number of at least 1");
    } else if (a === "--out") o.out = resolve(next());
    else if (a === "--agent") o.agent = resolve(next());
    else if (a === "--keep") o.keep = true;
    else if (a === "--dry-run") o.dryRun = true;
    else if (a === "--solution") o.solution = true;
    else throw new Error(`unknown option ${a}`);
  }
  if (o.refs.length === 0) o.refs.push("HEAD");
  if (o.refs.length > 2) throw new Error("give one --ref, or two to compare");
  if (o.tiers && (o.tiers.length > 2 || new Set(o.tiers).size < o.tiers.length)) throw new Error("give one --tier, or two different tiers to compare");
  if (o.refs.length === 2 && o.tiers?.length === 2) throw new Error("compare two refs or two tiers, not both at once");
  if (o.solution && o.tiers) throw new Error("--solution runs no agent, so it takes no --tier");
  if (o.dryRun && o.solution) throw new Error("--dry-run and --solution do not go together");
  return o;
}

/**
 * The model a run uses: the agent config's `model`, or with a tier the one the
 * config's `tiers` or else the adapter gives it. `default` is the session's own
 * model, which a bench run has no session to take it from, so the config names it.
 */
export function tierModel(tier, agent, adapterTiers) {
  if (!tier) return agent.model;
  const model = agent.tiers?.[tier] ?? adapterTiers?.[tier];
  if (!model) throw new Error(`tier ${tier} has no model: add it to "tiers" in the agent config, or to the adapter's mapping`);
  return model;
}

/** The reference tasks: every folder of tasks/ with a task.json. */
export function listTasks() {
  return readdirSync(tasksDir, { withFileTypes: true })
    .filter((d) => d.isDirectory() && existsSync(join(tasksDir, d.name, "task.json"))).map((d) => d.name).sort();
}

export function loadTask(name) {
  const file = join(tasksDir, name, "task.json");
  if (!existsSync(file)) throw new Error(`no reference task ${name}; there are: ${listTasks().join(", ")}`);
  return { name, dir: join(tasksDir, name), ...JSON.parse(readFileSync(file, "utf8")) };
}

/**
 * One run's folders under `dir`: toolkit/ (a copy, so an agent that edits it
 * spoils only its own run), product/ (the repo, its own git) and workspace/
 * (templates, `factory register` of the product at footprint none, the fixture).
 * Registration writes to a throwaway XDG_CONFIG_HOME, not this machine's lists.
 */
export function buildRun(task, toolkitSrc, version, release, installed, dir) {
  const toolkit = join(dir, "toolkit"), product = join(dir, "product"), ws = join(dir, "workspace");
  cpSync(toolkitSrc, toolkit, { recursive: true });

  for (const f of [join(tasksDir, "common/product"), join(task.dir, "product")]) if (existsSync(f)) cpSync(f, product, { recursive: true });
  commitAll(product, "widget 1.4.0");
  sh("git", ["-C", product, "remote", "add", "origin", productUrl]);

  renderWorkspace(toolkit, version, release, ws, [join(tasksDir, "common/workspace")]);
  const { env } = agentEnv(release);
  // Registration lists the workspace and the OpenSpec store on "this machine": keep both lists throwaway.
  // FACTORY_HOME stays where the installed release is, which XDG_DATA_HOME would otherwise move.
  if (installed) env.FACTORY_HOME = dirname(installed);
  env.XDG_CONFIG_HOME = join(dir, ".config");
  env.XDG_DATA_HOME = join(dir, ".data");
  const reg = factory(release, env, "register", "--workspace", ws, "--footprint", "none", "--name", "widget", product);
  if (reg.status !== 0) throw new Error(`factory register failed at this ref: ${(reg.stderr || reg.stdout).trim().split("\n").pop()}`);
  if (existsSync(join(task.dir, "workspace"))) cpSync(join(task.dir, "workspace"), ws, { recursive: true });
  factory(release, env, "index", "--workspace", ws); // a ref whose docs check fails leaves the index as it is
  commitAll(ws, "Bench workspace");
  commitAll(product, "Registered in a factory workspace"); // .git/info/exclude only; keeps git status clean
  return { toolkit, product, ws, env };
}

/** Runs the release's factory: the ref's own CLI when the bench built it, else the installed one. */
export function factory(release, env, ...args) {
  if (!release) throw new Error("no factory CLI: install a release or the .NET SDK");
  return spawnSync(join(release, "bin", "factory"), args, { encoding: "utf8", env });
}

/** A task's backlog status, from its file in backlog/tasks/ or backlog/completed/. */
export function taskStatus(ws, id) {
  for (const sub of ["tasks", "completed"]) {
    const d = join(ws, "backlog", sub);
    if (!existsSync(d)) continue;
    for (const f of readdirSync(d)) {
      const text = readFileSync(join(d, f), "utf8");
      if (new RegExp(`^id:\\s*['"]?${id}['"]?\\s*$`, "mi").test(text)) return /^status:\s*['"]?([^'"\n]+?)['"]?\s*$/m.exec(text)?.[1] ?? "";
    }
  }
  return null;
}

/** Files of a one-level glob such as knowledge/research/*.md, relative to `root`. */
function globFiles(root, pattern) {
  if (!pattern.includes("*")) return existsSync(join(root, pattern)) ? [pattern] : [];
  const d = dirname(pattern), re = new RegExp("^" + basename(pattern).replace(/[.+^${}()|[\]\\]/g, "\\$&").replace(/\*/g, ".*") + "$");
  return existsSync(join(root, d)) ? readdirSync(join(root, d)).filter((f) => re.test(f)).map((f) => `${d}/${f}`) : [];
}

/**
 * Runs a task's checks. `where` maps "workspace" and "product" to folders;
 * `changed` to the files changed there (before hidden files were added).
 * Kinds: run (a command, exit 0), task + status, unchanged (no change under
 * these prefixes), only (changes only under these prefixes), file (+ matches,
 * + new: not in git before), answer (patterns in the final answer).
 * A check with info: true is reported but does not decide pass or fail.
 */
export function runChecks(checks, { where, changed, text, env }) {
  return checks.map((c) => {
    const at = c.in ?? "workspace", root = where[at];
    let pass = false, detail = "";
    if (c.run) {
      const p = spawnSync(c.run[0], c.run.slice(1), { cwd: root, env, encoding: "utf8", timeout: 120_000 });
      pass = p.status === 0;
      if (!pass) detail = (p.stderr || p.stdout || p.error?.message || "").trim().split("\n").filter(Boolean).slice(-2).join(" | ").slice(0, 200);
    } else if (c.task) {
      const s = taskStatus(where.workspace, c.task);
      pass = s !== null && s.toLowerCase() === c.status.toLowerCase();
      if (!pass) detail = s === null ? `${c.task} not found` : `${c.task} is ${s}`;
    } else if (c.unchanged) {
      const bad = changed[at].filter((f) => c.unchanged.some((p) => f.startsWith(p)));
      pass = bad.length === 0;
      if (!pass) detail = `changed ${bad.join(", ")}`;
    } else if (c.only) {
      const bad = changed[at].filter((f) => !c.only.some((p) => f.startsWith(p)));
      pass = bad.length === 0;
      if (!pass) detail = `changed ${bad.join(", ")}`;
    } else if (c.file) {
      let files = globFiles(root, c.file);
      if (c.new) files = files.filter((f) => changed[at].includes(f));
      const ok = files.filter((f) => (c.matches ?? []).every((re) => new RegExp(re, "i").test(readFileSync(join(root, f), "utf8"))));
      pass = ok.length > 0;
      if (!pass) detail = files.length ? `${files.join(", ")} lack /${c.matches.join("/, /")}/` : `no ${c.new ? "new " : ""}${c.file}`;
    } else if (c.answer) {
      const missing = c.answer.filter((re) => !new RegExp(re, "i").test(text));
      pass = missing.length === 0;
      if (!pass) detail = `answer lacks /${missing.join("/, /")}/`;
    } else throw new Error(`check ${c.name}: unknown kind`);
    return { name: c.name, pass, info: !!c.info, detail };
  });
}

/**
 * Whether a run passed: every gating check, and a cost under the task's cap.
 * Between two tiers the cap is only reported: it is set for the agent config's
 * model, and the verdict already compares the two costs.
 */
export function runPassed(checks, overCap, byTier) {
  return checks.every((c) => c.pass || c.info) && (byTier || !overCap);
}

/** Per task and variant (a ref, or a tier when two are compared; reported as `ref`): pass counts, pass^k, cost and token medians and spread, reading. */
export function summarise(rows) {
  const groups = new Map();
  for (const r of rows) {
    const k = `${r.task}\t${r.variant ?? r.ref}`;
    if (!groups.has(k)) groups.set(k, []);
    groups.get(k).push(r);
  }
  return [...groups.entries()].map(([k, rs]) => {
    const [task, ref] = k.split("\t");
    const w = rs.map((r) => r.weighted), passed = rs.filter((r) => r.pass).length;
    return {
      task, ref, n: rs.length, passed, passK: passHatK(passed, rs.length),
      costUsd: median(rs.map((r) => r.costUsd)), weighted: median(w), weightedMin: Math.min(...w), weightedMax: Math.max(...w),
      full: median(rs.map((r) => r.reading.full)), partial: median(rs.map((r) => r.reading.partial)),
      index: median(rs.map((r) => r.reading.index)), avoidable: median(rs.map((r) => r.reading.avoidableTokens)),
    };
  });
}

/**
 * Base against head, per task: a change saves tokens only if the median
 * weighted total drops and pass^k does not (the research doc's rule). Two tiers
 * are two models, whose tokens have different prices: compare those by costUsd.
 */
export function compare(summary, base, head, by = "weighted") {
  const tasks = [...new Set(summary.map((s) => s.task))];
  return tasks.map((task) => {
    const b = summary.find((s) => s.task === task && s.ref === base), h = summary.find((s) => s.task === task && s.ref === head);
    if (!b || !h) return { task, verdict: "missing a ref" };
    const delta = b[by] ? (h[by] - b[by]) / b[by] : 0;
    const verdict = h.passK < b.passK ? "worse: pass^k dropped"
      : h.passK > b.passK ? (delta <= 0 ? "better: more passes, no dearer" : "more passes, dearer")
      : delta < 0 ? "cheaper, same quality" : delta > 0 ? "dearer, same quality" : "same";
    return { task, delta, verdict, base: b, head: h };
  });
}

function printSummary(summary, variant) {
  const head = ["task", variant, "pass", "pass^k", "median $", "weighted median (min-max)", "reads full/part/index", "avoidable"];
  const rows = summary.map((s) => [s.task, s.ref, `${s.passed}/${s.n}`, s.passK.toFixed(2), usd(s.costUsd),
    `${kilo(s.weighted)} (${kilo(s.weightedMin)}-${kilo(s.weightedMax)})`, `${s.full}/${s.partial}/${s.index}`, kilo(s.avoidable)]);
  const width = head.map((h, i) => Math.max(h.length, ...rows.map((r) => r[i].length)));
  for (const r of [head, ...rows]) console.log("  " + r.map((c, i) => c.padEnd(width[i])).join("  ").trimEnd());
}

async function main() {
  const o = parseArgs(process.argv.slice(2));
  const agent = JSON.parse(readFileSync(o.agent ?? join(bench, "agent.json"), "utf8"));
  const weights = { ...defaultWeights, ...(agent.weights ?? {}) };
  const tasks = (o.tasks ?? listTasks()).map(loadTask);
  const out = o.out ?? mkdtempSync(join(tmpdir(), "bench-compare-"));
  mkdirSync(out, { recursive: true });
  const installed = releaseDir();
  const adapter = await import(join(bench, "adapters", `${agent.adapter}.mjs`));
  const tiers = (o.tiers ?? [null]).map((tier) => ({ tier, model: tierModel(tier, agent, adapter.tiers) }));
  const models = tiers.map(({ tier, model }) => (tier ? `tier ${tier} (${model})` : model)).join(" vs ");
  const mode = o.dryRun && o.tiers ? `dry run of ${agent.adapter} ${models}` : o.dryRun ? "dry run" : o.solution ? "reference solutions" : `${agent.adapter} ${models}`;
  console.log(`reference tasks: ${tasks.map((t) => t.name).join(", ")}; refs ${o.refs.join(" vs ")}; ${mode}; ${o.solution || o.dryRun ? 1 : o.trials} trial(s)`);

  const byTier = o.tiers?.length === 2;
  const rows = [];
  for (const ref of o.refs) {
    const refDir = join(out, ref.replace(/[^A-Za-z0-9._-]/g, "_"));
    const toolkitSrc = join(refDir, "toolkit");
    const { commit, version } = extractToolkit(ref, toolkitSrc);
    const release = benchRelease(toolkitSrc, commit, refDir, installed) ?? installed;
    console.log(`${ref} (${commit.slice(0, 7)}, toolkit ${version})${release === installed ? ": installed factory CLI, not built from the ref" : ""}`);
    for (const { task, tier, model } of tasks.flatMap((task) => tiers.map((t) => ({ task, ...t })))) {
      for (let t = 1; t <= (o.solution || o.dryRun ? 1 : o.trials); t++) {
        const run = `${task.name}${tier ? `-${tier}` : ""}-${t}`, dir = join(refDir, run);
        const { toolkit, product, ws, env } = buildRun(task, toolkitSrc, version, release, installed, dir);
        if (o.dryRun) { console.log(`  ${task.name}: built ${dir}${tier ? ` for ${model}` : ""}`); continue; }
        const started = Date.now();
        let r;
        if (o.solution) {
          for (const [from, to] of [["solution/workspace", ws], ["solution/product", product]])
            if (existsSync(join(task.dir, from))) cpSync(join(task.dir, from), to, { recursive: true });
          factory(release, env, "index", "--workspace", ws);
          r = { ok: true, text: "", costUsd: 0, input: 0, cacheWrite: 0, cacheRead: 0, output: 0, turns: 0, filesRead: [], reads: [], commands: [], toolCalls: 0, edits: 0, denials: 0, raw: "" };
        } else {
          const { env: agentEnvVars, allow } = agentEnv(release);
          r = adapter.run({ dir: ws, readDirs: [toolkit, product], allow, write: !!task.write, prompt: task.prompt,
            model, budgetUsd: agent.budget_usd, timeoutS: agent.timeout_s, env: agentEnvVars });
          writeFileSync(join(refDir, `${run}.raw`), r.raw);
        }
        const seconds = (Date.now() - started) / 1000;
        const changed = { workspace: changedFiles(ws), product: changedFiles(product) };
        if (existsSync(join(task.dir, "hidden"))) cpSync(join(task.dir, "hidden"), join(product, ".bench-hidden"), { recursive: true });
        const checks = r.ok ? runChecks(task.checks, { where: { workspace: ws, product }, changed, text: r.text, env }) : [{ name: "session", pass: false, info: false, detail: r.error }];
        const overCap = !o.solution && r.costUsd >= task.cap_usd;
        const row = {
          ref, tier, variant: byTier ? tier : ref, commit, toolkit: version, task: task.name, trial: t, adapter: o.solution ? "solution" : agent.adapter, model: o.solution ? "" : model,
          pass: runPassed(checks, overCap, byTier), overCap, checks,
          costUsd: r.costUsd, input: r.input, cacheWrite: r.cacheWrite, cacheRead: r.cacheRead, output: r.output,
          weighted: weighted(r, weights), turns: r.turns, toolCalls: r.toolCalls, edits: r.edits, denials: r.denials,
          reading: readProfile(r.reads, r.commands, ws), filesRead: filesRead(r.filesRead, r.commands, ws),
          changed, seconds, text: r.text,
        };
        rows.push(row);
        writeFileSync(join(out, "results.jsonl"), rows.map((x) => JSON.stringify(x)).join("\n") + "\n");
        console.log(`  ${task.name}${tier ? ` ${tier}` : ""} #${t}: ${row.pass ? "PASS" : "FAIL"}  ${usd(row.costUsd)}  weighted ${kilo(row.weighted)}  ${row.turns} turns`
          + `  ${row.toolCalls} tool calls (${row.denials} denied)  reads ${row.reading.full} whole, ${row.reading.partial} partial, ${row.reading.index} index  ${seconds.toFixed(0)}s`);
        for (const c of checks.filter((c) => !c.pass)) console.log(`         ${c.info ? "info" : "fail"}: ${c.name}${c.detail ? `: ${c.detail}` : ""}`);
        if (overCap) console.log(`         ${byTier ? "info" : "fail"}: cost over the task's cap ${usd(task.cap_usd)}`);
        if (!o.keep) rmSync(dir, { recursive: true, force: true });
      }
    }
    if (!o.keep) rmSync(toolkitSrc, { recursive: true, force: true });
  }
  if (o.dryRun) return 0;

  const summary = summarise(rows);
  console.log("");
  const pair = byTier ? o.tiers : o.refs;
  printSummary(summary, byTier ? "tier" : "ref");
  if (pair.length === 2) {
    console.log("");
    for (const c of compare(summary, pair[0], pair[1], byTier ? "costUsd" : "weighted"))
      console.log(`  ${c.task}: ${c.verdict}${c.delta !== undefined ? ` (${byTier ? "cost" : "weighted"} ${c.delta >= 0 ? "+" : ""}${(c.delta * 100).toFixed(0)}%)` : ""}`);
  }
  console.log(`  results: ${join(out, "results.jsonl")}`);
  return rows.every((r) => r.pass) ? 0 : 1;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().then((code) => process.exit(code), (e) => { console.error(`bench: ${e.message}`); process.exit(2); });
}
