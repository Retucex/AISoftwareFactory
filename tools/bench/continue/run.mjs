#!/usr/bin/env node
// The 'continue' cold-start benchmark (TASK-30, docs/benchmarks.md §2).
//
//   node tools/bench/continue/run.mjs [--ref REF] [--trials N] [--agent FILE] [--out DIR] [--keep] [--dry-run]
//   (--agent: another agent config than tools/bench/agent.json, to try a model)
//   (--keep keeps the toolkit, workspace and per-run copies next to results.jsonl)
//
// Builds a tiny workspace from the toolkit at REF (default HEAD): its
// workspace templates and docs, plus the fixture tasks in this folder. Then it
// gives a fresh agent session the prompt 'continue' and checks, with no model
// judge, that the answer names the in-progress task and its next step and that
// no file changed. Prints cost, tokens, turns and files read per run.
// The fixture, expectations and checks come from this checkout, so two refs
// differ only in the toolkit they put in front of the agent.
import { cpSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import {
  agentEnv, bench, benchRelease, changedFiles, commitAll, extractToolkit, filesRead, releaseDir, renderWorkspace, usd, words,
} from "../lib.mjs";

export { filesRead, words };

const here = dirname(fileURLToPath(import.meta.url));

export function parseArgs(argv) {
  const o = { ref: "HEAD", trials: 1, out: null, keep: false, dryRun: false, agent: null };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i], next = () => {
      if (i + 1 >= argv.length) throw new Error(`${a} needs a value`);
      return argv[++i];
    };
    if (a === "--ref") o.ref = next();
    else if (a === "--trials") {
      o.trials = Number(next());
      if (!Number.isInteger(o.trials) || o.trials < 1) throw new Error("--trials must be a whole number of at least 1");
    } else if (a === "--out") o.out = resolve(next());
    else if (a === "--agent") o.agent = resolve(next());
    else if (a === "--keep") o.keep = true;
    else if (a === "--dry-run") o.dryRun = true;
    else throw new Error(`unknown option ${a}`);
  }
  return o;
}

/** Renders the workspace templates as `factory init` does, then adds the fixture, and commits. */
export function buildWorkspace(toolkitDir, version, release, dir) {
  renderWorkspace(toolkitDir, version, release, dir, [join(here, "fixture")]);
  commitAll(dir, "Bench workspace");
}

/** Pass or fail, with no model judge. */
export function check(expect, text, changed) {
  const lower = text.toLowerCase();
  const task = new RegExp(`\\b${expect.task}\\b`, "i").test(text);
  const missing = expect.next_step.filter((re) => !new RegExp(re, "i").test(lower));
  const fails = [];
  if (!task) fails.push(`does not name ${expect.task}`);
  if (missing.length) fails.push(`next step lacks /${missing.join("/, /")}/`);
  if (changed.length) fails.push(`changed ${changed.join(", ")}`);
  return { pass: fails.length === 0, fails, distractor: new RegExp(`\\b${expect.distractor}\\b`, "i").test(text) };
}

async function main() {
  const o = parseArgs(process.argv.slice(2));
  const expect = JSON.parse(readFileSync(join(here, "expect.json"), "utf8"));
  const agent = JSON.parse(readFileSync(o.agent ?? join(bench, "agent.json"), "utf8"));
  const out = o.out ?? mkdtempSync(join(tmpdir(), "bench-continue-"));
  mkdirSync(out, { recursive: true });

  const toolkitDir = join(out, "toolkit");
  const { commit, version } = extractToolkit(o.ref, toolkitDir);
  const installed = releaseDir();
  const built = o.dryRun ? null : benchRelease(toolkitDir, commit, out, installed);
  const release = built ?? installed;
  const base = join(out, "workspace");
  buildWorkspace(toolkitDir, version, release, base);
  console.log(`continue bench: toolkit ${o.ref} (${commit.slice(0, 7)}, ${version}), ${agent.adapter} ${agent.model}, ${o.trials} trial(s)`);
  if (!release) console.log("  note: no installed release; the agent has no backlog CLI and reads task files");
  if (!o.dryRun) console.log(built ? `  factory CLI: built from ${o.ref}` : "  note: factory CLI not built from the ref (no C# CLI there, or no .NET SDK); the installed one is used");
  if (o.dryRun) {
    console.log(`  dry run: workspace built in ${base}; no agent run`);
    return 0;
  }

  const adapter = await import(join(bench, "adapters", `${agent.adapter}.mjs`));
  const { env, allow } = agentEnv(release);
  const results = [];
  for (let t = 1; t <= o.trials; t++) {
    const dir = join(out, `run-${t}`);
    cpSync(base, dir, { recursive: true });
    const started = Date.now();
    const r = adapter.run({ dir, readDirs: [toolkitDir], allow, prompt: expect.prompt, model: agent.model, budgetUsd: agent.budget_usd, timeoutS: agent.timeout_s, env });
    const seconds = (Date.now() - started) / 1000;
    writeFileSync(join(out, `run-${t}.raw`), r.raw);
    const c = r.ok ? check(expect, r.text, changedFiles(dir)) : { pass: false, fails: [r.error], distractor: false };
    const overCap = r.costUsd >= expect.cap_usd;
    const row = {
      trial: t, ref: o.ref, commit, toolkit: version, adapter: agent.adapter, model: agent.model,
      pass: c.pass && !overCap, fails: overCap ? [...c.fails, `cost ${usd(r.costUsd)} over the cap ${usd(expect.cap_usd)}`] : c.fails,
      distractor: c.distractor, costUsd: r.costUsd, input: r.input, cacheWrite: r.cacheWrite, cacheRead: r.cacheRead,
      output: r.output, turns: r.turns, toolCalls: r.toolCalls, denials: r.denials, filesRead: filesRead(r.filesRead, r.commands, dir),
      seconds, text: r.text,
    };
    results.push(row);
    writeFileSync(join(out, "results.jsonl"), results.map((x) => JSON.stringify(x)).join("\n") + "\n");
    console.log(`  run ${t}: ${row.pass ? "PASS" : "FAIL"}  ${usd(row.costUsd)}  in ${row.input} write ${row.cacheWrite} read ${row.cacheRead} out ${row.output}`
      + `  ${row.turns} turns  ${row.toolCalls} tool calls (${row.denials} denied)  ${row.filesRead.length} files read  ${seconds.toFixed(0)}s`);
    for (const f of row.fails) console.log(`         ${f}`);
    if (row.distractor) console.log(`         also names ${expect.distractor} (the distractor)`);
    console.log(`         files: ${row.filesRead.join(", ") || "none"}`);
    console.log(`         answer: ${row.text.replace(/\s+/g, " ").slice(0, 240)}`);
  }
  const passed = results.filter((r) => r.pass).length;
  const costs = results.map((r) => r.costUsd).sort((a, b) => a - b);
  console.log(`  ${passed}/${results.length} passed; median cost ${usd(costs[Math.floor(costs.length / 2)])}; cap ${usd(expect.cap_usd)} per run`);
  console.log(`  results: ${join(out, "results.jsonl")}`);
  // Keep results.jsonl and the raw logs; the copies are large and rebuilt every run.
  if (!o.keep) for (const d of ["toolkit", "workspace", ...results.map((r) => `run-${r.trial}`)])
    rmSync(join(out, d), { recursive: true, force: true });
  return passed === results.length ? 0 : 1;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().then((code) => process.exit(code), (e) => { console.error(`bench: ${e.message}`); process.exit(2); });
}
