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
import { spawnSync } from "node:child_process";
import { chmodSync, cpSync, symlinkSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, dirname, join, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const bench = resolve(here, "..");
const repo = resolve(bench, "../..");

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

function sh(cmd, args, opts = {}) {
  const p = spawnSync(cmd, args, { encoding: "utf8", ...opts });
  if (p.status !== 0) throw new Error(`${cmd} ${args.join(" ")} failed: ${(p.stderr || p.error?.message || "").trim()}`);
  return p.stdout;
}

/** The toolkit at `ref`, extracted to `dir`. Returns its commit and version. */
function extractToolkit(ref, dir) {
  const commit = sh("git", ["-C", repo, "rev-parse", "--verify", `${ref}^{commit}`]).trim();
  mkdirSync(dir, { recursive: true });
  const tar = spawnSync("git", ["-C", repo, "archive", commit], { maxBuffer: 512 * 1024 * 1024 });
  if (tar.status !== 0) throw new Error(`git archive ${ref} failed`);
  sh("tar", ["-x", "-C", dir], { input: tar.stdout });
  for (const need of ["templates/workspace/CLAUDE.md", "docs/workflow.md", "factory.lock.yml"])
    if (!existsSync(join(dir, need))) throw new Error(`toolkit at ${ref} has no ${need}; it predates workspaces`);
  const version = /^toolkit:\s*"?([^"\s#]+)/m.exec(readFileSync(join(dir, "factory.lock.yml"), "utf8"))?.[1] ?? "unknown";
  return { commit, version };
}

/** The release folder of the installed toolkit, for the pinned tools; null when none is installed. */
function releaseDir() {
  const p = spawnSync("sh", [join(repo, "tools/factory/factory"), "env"], { encoding: "utf8" });
  const rel = /FACTORY_RELEASE="([^"]+)"/.exec(p.stdout ?? "")?.[1];
  return rel && existsSync(join(rel, "bin")) ? rel : null;
}

/**
 * A release folder for the agent: bin/factory is the ref's own CLI, so the agent
 * runs the commands that ref ships (built once per commit, a plain publish:
 * faster than AOT, same behaviour, cached in the temp folder). bin/backlog and
 * bin/openspec link to the installed release. `factory env` puts this bin/ on
 * PATH, as the workspace CLAUDE.md tells agents to run. Null when the ref has
 * no C# CLI or the .NET SDK is missing; the installed release is used then.
 */
function benchRelease(toolkitDir, commit, out, installed) {
  const proj = join(toolkitDir, "tools/factory/Factory.Cli");
  if (!existsSync(proj) || process.platform === "win32") return null;
  const cache = join(tmpdir(), `bench-factory-${commit.slice(0, 12)}`);
  if (!existsSync(join(cache, "factory"))) {
    const p = spawnSync("dotnet", ["publish", proj, "-c", "Release", "-p:PublishAot=false", "-o", cache], { encoding: "utf8" });
    if (p.status !== 0) { rmSync(cache, { recursive: true, force: true }); return null; }
  }
  const rel = join(out, "release"), bin = join(rel, "bin");
  mkdirSync(bin, { recursive: true });
  writeFileSync(join(bin, "factory"), [
    "#!/bin/sh",
    `if [ "\${1:-}" = env ]; then printf 'export FACTORY_RELEASE="%s"\\nexport PATH="%s:$PATH"\\n' '${rel}' '${bin}'; exit 0; fi`,
    `FACTORY_BIN='${join(cache, "factory")}' exec sh '${join(toolkitDir, "tools/factory/factory")}' "$@"`,
    "",
  ].join("\n"));
  chmodSync(join(bin, "factory"), 0o755);
  for (const tool of ["backlog", "openspec"])
    if (installed && existsSync(join(installed, "bin", tool))) symlinkSync(join(installed, "bin", tool), join(bin, tool));
  return rel;
}

/** Renders the workspace templates as `factory init` does, then adds the fixture, and commits. */
export function buildWorkspace(toolkitDir, version, release, dir) {
  mkdirSync(dir, { recursive: true });
  const vars = { name: "bench", kind: "personal", toolkit: version, toolkit_dir: toolkitDir, release: release ?? join(toolkitDir, ".no-release") };
  for (const f of ["CLAUDE.md", "factory.yml", "GLOSSARY.md"]) {
    const src = join(toolkitDir, "templates/workspace", f);
    if (!existsSync(src)) continue;
    writeFileSync(join(dir, f), readFileSync(src, "utf8").replace(/\{\{(\w+)\}\}/g, (m, k) => vars[k] ?? m));
  }
  for (const d of ["knowledge/ideas", "knowledge/research", "knowledge/questions", "knowledge/repos", "targets"]) {
    mkdirSync(join(dir, d), { recursive: true });
    writeFileSync(join(dir, d, ".gitkeep"), "");
  }
  cpSync(join(here, "fixture"), dir, { recursive: true });
  sh("git", ["init", "-q", "-b", "main", dir]);
  const git = ["-C", dir, "-c", "user.name=bench", "-c", "user.email=bench@example.invalid", "-c", "commit.gpgsign=false"];
  sh("git", [...git, "add", "-A"]);
  sh("git", [...git, "commit", "-q", "-m", "Bench workspace"]);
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

/** Shell-like words of a command line: quotes and backslashes honoured, operators split off. */
export function words(command) {
  const out = [];
  let cur = "", q = null, any = false;
  for (let i = 0; i < command.length; i++) {
    const ch = command[i];
    if (q) {
      if (ch === q) q = null;
      else if (ch === "\\" && q === '"' && i + 1 < command.length) cur += command[++i];
      else cur += ch;
    } else if (ch === "'" || ch === '"') { q = ch; any = true; }
    else if (ch === "\\" && i + 1 < command.length) { cur += command[++i]; any = true; }
    else if (/[\s;&|<>()]/.test(ch)) { if (any || cur) out.push(cur); cur = ""; any = false; }
    else { cur += ch; any = true; }
  }
  if (any || cur) out.push(cur);
  return out;
}

/** Files an agent read: its read-tool paths, plus words of its shell commands that name a file, globs included. */
export function filesRead(paths, commands, dir) {
  const found = new Set();
  const add = (p) => found.add(relative(dir, p).replace(/\\/g, "/"));
  const isFile = (p) => { try { return statSync(p).isFile(); } catch { return false; } };
  for (const p of paths) add(resolve(dir, p));
  for (const w of commands.flatMap(words)) {
    if (!w || w.startsWith("-")) continue;
    const full = resolve(dir, w);
    if (!w.includes("*")) { if (isFile(full)) add(full); continue; }
    // One level of glob in the last part, as in backlog/tasks/*.md.
    const d = dirname(full), re = new RegExp("^" + basename(full).replace(/[.+^${}()|[\]\\]/g, "\\$&").replace(/\*/g, ".*") + "$");
    if (!d.includes("*") && existsSync(d)) for (const f of readdirSync(d)) if (re.test(f) && isFile(join(d, f))) add(join(d, f));
  }
  return [...found].sort();
}

function changedFiles(dir) {
  return sh("git", ["-C", dir, "status", "--porcelain", "--untracked-files=all"])
    .split("\n").filter(Boolean).map((l) => l.slice(3));
}

const usd = (v) => `$${v.toFixed(4)}`;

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
  const env = { ...process.env };
  const sep = process.platform === "win32" ? ";" : ":";
  if (release) env.PATH = `${join(release, "bin")}${sep}${env.PATH}`;
  // The workspace CLAUDE.md says to run this in each shell; allow exactly it, not eval in general.
  const allow = release ? [`eval "$(${join(release, "bin")}/factory env)"`, `${join(release, "bin")}/factory env`] : [];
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
