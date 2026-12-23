#!/usr/bin/env node
// Times the factory CLI's reading commands and `factory view` on a fixed
// workspace: this repo at a pinned commit (docs/benchmarks.md §5). No agent
// runs, so it costs nothing. Several versions are timed in turn, run by run,
// so a slow moment on the machine hits all of them.
import { spawnSync } from "node:child_process";
import { chmodSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { cpus, release as kernel, tmpdir } from "node:os";
import { basename, delimiter, dirname, join, resolve } from "node:path";
import { pathToFileURL } from "node:url";
import { extractToolkit, median, releaseDir, repo, sh } from "../lib.mjs";
import { open } from "./terminal.mjs";

/** The workspace every version reads. Move it only with a new baseline: times on two fixtures do not compare. */
export const FIXTURE = "f558ca01c1e2e6679babd687f92b8ef1e72a9672";

/** What is timed. `in` is the folder it runs in; a hook gets its event on stdin. */
export const COMMANDS = [
  { name: "index", args: ["index"] },
  { name: "index --review", args: ["index", "--review", "--json"] },
  { name: "links", args: ["links", "TASK-129", "--json"] },
  { name: "next", args: ["next"] },
  { name: "notices", args: ["notices"] },
  { name: "hook session-start", args: ["hook", "session-start"], in: "product", hook: true },
  { name: "hook notices", args: ["hook", "notices"], hook: true },
];
const VIEW = "view";

/**
 * The most each median may take, in ms, on the machine named here and on mains power
 * (knowledge/research/factory-cli-speed.md). Lower one when its command gets faster.
 */
export const TARGET_CPU = "i7-1185G7";
export const TARGETS = {
  "index": 1300, "index --review": 2600, "links": 400, "next": 40, "notices": 25, "hook session-start": 15, "hook notices": 15,
  "view: first screen": 350, "view: first item": 800, "view: move one row": 60, "view: open an item": 300, "view: reload after a change": 800,
};

/** The names in `times` whose median is over its target. */
export const over = (times) => Object.keys(times).filter((n) => median(times[n]) > TARGETS[n]);

/**
 * The version --check compares with, in CI and by hand. It stays put, so that small slowdowns add up
 * against it until one fails. When it may move: docs/benchmarks.md §5.
 */
export const REFERENCE = "6a19183fb28dd793e2ca2238ca5c07d8f9abb7d0";

/**
 * How much slower than REFERENCE a median may be: over both the share and the ms counts as slower. The
 * ms are for the commands that take a few, where noise is a large share
 * (measured: knowledge/research/factory-cli-speed.md).
 */
export const MARGIN = { share: 0.15, ms: 5 };

/** The names whose median in `now` is slower than in `reference` by more than the margin. */
export const slower = (reference, now, margin = MARGIN) => Object.keys(now).filter((n) => {
  const was = median(reference[n]), is = median(now[n]);
  return is > was * (1 + margin.share) && is > was + margin.ms;
});

const USAGE = `usage: node tools/bench/speed/run.mjs [--check] [--ref REF]... [--bin FILE]... [--runs N] [--only TEXT] [--json] [--trace]
  --check      also time the reference version, and fail when the version under test is clearly slower
               than it (instead of when it misses a target); what CI runs
  --ref REF    time the CLI of this tag, branch or commit (built once, then kept in the temp folder)
  --bin FILE   time this factory binary
               neither: the checkout's build (dotnet publish tools/factory/Factory.Cli). Give several to compare them.
  --runs N     timed runs of each command (default 3; --check runs the quick ones 5 times as often)
  --only TEXT  only what has TEXT in its name, such as "index" or "view"
  --json       print every time as JSON
  --trace      list the tools each command starts instead of timing it`;

export function parseArgs(argv) {
  const o = { versions: [], runs: 0, only: "", check: false, json: false, trace: false };
  for (let i = 0; i < argv.length; i++) {
    const value = () => { if (i + 1 >= argv.length) throw new Error(`${argv[i]} needs a value`); return argv[++i]; };
    switch (argv[i]) {
      case "--ref": o.versions.push({ ref: value() }); break;
      case "--bin": o.versions.push({ bin: resolve(value()) }); break;
      case "--runs": o.runs = Number(value()); if (!Number.isInteger(o.runs) || o.runs < 1) throw new Error("--runs must be at least 1"); break;
      case "--only": o.only = value(); break;
      case "--check": o.check = true; break;
      case "--json": o.json = true; break;
      case "--trace": o.trace = true; break;
      default: throw new Error(`unknown option ${argv[i]}`);
    }
  }
  if (o.versions.length === 0) o.versions.push({ bin: join(repo, "tools/factory/.build/factory") });
  if (o.check) o.versions.unshift({ ref: REFERENCE, label: `reference ${REFERENCE.slice(0, 7)}` });
  o.runs ||= 3;
  return o;
}

/** The binary of a version: the file given, or the ref's native build, cached per commit. */
function binary(v) {
  if (v.bin) {
    if (!existsSync(v.bin)) throw new Error(`no binary at ${v.bin}; run: dotnet publish tools/factory/Factory.Cli`);
    return { label: v.bin.startsWith(repo) ? "checkout" : v.bin, bin: v.bin };
  }
  const commit = sh("git", ["-C", repo, "rev-parse", "--verify", `${v.ref}^{commit}`]).trim();
  const cache = join(tmpdir(), `bench-factory-aot-${commit.slice(0, 12)}`);
  if (!existsSync(join(cache, "factory"))) {
    const src = mkdtempSync(join(tmpdir(), "bench-src-"));
    try {
      extractToolkit(commit, src);
      process.stderr.write(`building ${v.ref}...\n`);
      sh("dotnet", ["publish", join(src, "tools/factory/Factory.Cli"), "-v", "q", "-o", cache]);
    } finally { rmSync(src, { recursive: true, force: true }); }
  }
  return { label: v.label ?? v.ref, bin: join(cache, "factory") };
}

/**
 * The fixture under `dir`: ws/, a clone of this repo at FIXTURE with its history (index --review reads it);
 * product/, a repo registered at footprint none in registry/, for the session-start hook; and a throwaway
 * machine list. Returns the environment to run factory in.
 */
export function buildFixture(dir, release) {
  const ws = join(dir, "ws"), product = join(dir, "product"), registry = join(dir, "registry"), config = join(dir, "config");
  // Only that commit and its history: Backlog.md also reads a clone's other branches, where later tasks would show up.
  sh("git", ["init", "-q", "-b", "main", ws]);
  sh("git", ["-C", ws, "fetch", "-q", "--no-tags", repo, FIXTURE]);
  sh("git", ["-C", ws, "reset", "-q", "--hard", "FETCH_HEAD"]);
  sh("git", ["init", "-q", "-b", "main", product]);
  sh("git", ["-C", product, "remote", "add", "origin", "https://example.invalid/bench/widget.git"]);
  mkdirSync(join(registry, "knowledge/repos"), { recursive: true });
  writeFileSync(join(registry, "knowledge/repos/widget.md"), "---\ntype: repo\ntitle: Widget\nresource: https://example.invalid/bench/widget\nfootprint: none\n---\n");
  writeFileSync(join(registry, "CLAUDE.md"), readFileSync(join(ws, "CLAUDE.md")));
  mkdirSync(join(config, "factory"), { recursive: true });
  writeFileSync(join(config, "factory/workspaces"), `${registry}\n`);
  const env = {
    ...process.env, XDG_CONFIG_HOME: config, FACTORY_HOME: dirname(release), FACTORY_TOOLKIT_DIR: ws,
    PATH: join(release, "bin") + delimiter + process.env.PATH,
  };
  return { ws, product, env };
}

/**
 * Lets the processor rest after `ms` of work. A laptop keeps its top speed for a few seconds of full load only,
 * so back to back the later commands would look up to 1.6 times slower than they are on their own.
 */
const rest = (ms) => new Promise((done) => setTimeout(done, ms > 200 ? Math.min(8000, 3 * ms) : 0));

/** One run of a command: how long it took and what it said. */
function time(bin, c, fx) {
  const cwd = fx[c.in ?? "ws"];
  const start = performance.now();
  const p = spawnSync(bin, c.args, { cwd, env: fx.env, encoding: "utf8", maxBuffer: 64 << 20, input: c.hook ? JSON.stringify({ cwd }) : "" });
  const ms = performance.now() - start;
  if (p.error || p.status === null || p.status > 1 || p.stderr.includes("not on PATH")) throw new Error(`factory ${c.args.join(" ")} failed: ${p.error?.message ?? p.stderr}`);
  return { ms, said: `${p.status}\n${p.stdout}\n${p.stderr}` };
}

const DOWN = "\x1b[B", HOME = "\x1b[H", END = "\x1b[F";

/**
 * One session of `factory view` from start to quit, its times by step. Each
 * wait ends on what a person waits for: the row, the item's heading, its
 * links and its text.
 */
export async function viewSession(bin, fx) {
  const tasks = join(fx.ws, "backlog/tasks");
  const file = join(tasks, readdirSync(tasks).find((f) => f.startsWith("task-5 -")));
  const before = readFileSync(file, "utf8");
  const t = open(bin, ["view"], { cwd: fx.ws, env: fx.env });
  const times = { "first screen": [], "first item": [], "move one row": [], "open an item": [], "reload after a change": [] };
  const add = (step, ms) => times[step].push(ms);
  // The right pane's heading, then the text below the links.
  const heading = (id) => (s) => s.includes(`││task ${id} `);
  const whole = (id, links) => (s) => heading(id)(s) && s.includes(`Links (${links})`) && s.includes("││## Description");
  try {
    add("first screen", await t.until("the list", (s) => /││TASK-5 .*To Do/.test(s), t.started));
    add("first item", await t.until("TASK-5's links and text", whole("TASK-5", 2), t.started));
    for (const id of ["TASK-7", "TASK-11", "TASK-29", "TASK-41", "TASK-58", "TASK-74"])
      add("move one row", await t.until(id, heading(id), t.press(DOWN)));
    // The last task names six groma elements and a doc.
    add("open an item", await t.until("TASK-161's links and text", whole("TASK-161", 7), t.press(END)));
    add("open an item", await t.until("TASK-5 again", whole("TASK-5", 2), t.press(HOME)));
    writeFileSync(file, before.replace(/^title: .*$/m, "title: Changed on disk"));
    add("reload after a change", await t.until("the new title", (s) => /TASK-5 .*Changed on disk/.test(s)));
    t.press("q");
  } finally {
    await t.close();
    writeFileSync(file, before);
  }
  return times;
}

/** `name  median  (min to max, n)` of some times in ms. */
export function summary(ms) {
  const f = (n) => (n >= 1000 ? `${(n / 1000).toFixed(2)} s` : `${n < 10 ? n.toFixed(1) : Math.round(n)} ms`);
  return `${f(median(ms)).padStart(8)}  (${f(Math.min(...ms))} to ${f(Math.max(...ms))}, n=${ms.length})`;
}

/** Wraps each tool in a script that logs its run, and prints what a command started. */
function trace(v, commands, fx, dir, release) {
  const shims = join(dir, "shims"), log = join(dir, "trace");
  mkdirSync(shims);
  for (const tool of ["backlog", "openspec", "groma", "git"]) {
    const real = tool === "git" ? sh("sh", ["-c", "command -v git"]).trim() : join(release, "bin", tool);
    if (!existsSync(real)) continue;
    writeFileSync(join(shims, tool), `#!/bin/sh\ns=$(date +%s%N)\n'${real}' "$@"\nc=$?\necho "$(( ($(date +%s%N) - s) / 1000000 )) ${tool} $1 $2" >> '${log}'\nexit $c\n`);
    chmodSync(join(shims, tool), 0o755);
  }
  const env = { ...fx.env, PATH: shims + delimiter + fx.env.PATH };
  for (const c of commands) {
    writeFileSync(log, "");
    const { ms } = time(v.bin, c, { ...fx, env });
    const runs = new Map();
    for (const line of readFileSync(log, "utf8").split("\n").filter(Boolean)) {
      const [took, tool, verb, what = ""] = line.split(" ");
      const key = `${tool} ${verb}${["task", "decision", "list", "config", "plugin"].includes(verb) ? ` ${what}` : ""}`;
      const r = runs.get(key) ?? { n: 0, ms: 0 };
      runs.set(key, { n: r.n + 1, ms: r.ms + Number(took) });
    }
    console.log(`${v.label}: ${c.name}, ${Math.round(ms)} ms with the tracing`);
    for (const [k, r] of [...runs].sort((a, b) => b[1].ms - a[1].ms)) console.log(`  ${String(r.n).padStart(3)} x ${k.padEnd(28)} ${r.ms} ms in all`);
  }
}

/** Whether a laptop runs on its battery, where it slows its processor; false when that cannot be told. */
function onBattery() {
  const dir = "/sys/class/power_supply";
  if (!existsSync(dir)) return false;
  const read = (d, f) => { try { return readFileSync(join(dir, d, f), "utf8").trim(); } catch { return ""; } };
  const mains = readdirSync(dir).filter((d) => read(d, "type") === "Mains");
  return mains.length > 0 && mains.every((d) => read(d, "online") === "0");
}

/** Under this many ms a command is quick: --check runs it more often. */
const QUICK = 100;

/** The versions in the order of this run: every other run the other way round, so none always goes first. */
const turn = (versions, run) => (run % 2 ? [...versions].reverse() : versions);

async function main() {
  let o;
  try { o = parseArgs(process.argv.slice(2)); }
  catch (e) { console.error(`${e.message}\n${USAGE}`); process.exit(2); }
  const release = releaseDir();
  if (!release) throw new Error("no installed release; run: tools/factory/factory install");
  const versions = o.versions.map(binary);
  const commands = COMMANDS.filter((c) => c.name.includes(o.only));
  const view = VIEW.includes(o.only) || o.only.startsWith(VIEW);
  if (commands.length === 0 && !view) throw new Error(`nothing to time is named ${o.only}`);

  const dir = mkdtempSync(join(tmpdir(), "bench-speed-"));
  try {
    const fx = buildFixture(dir, release);
    if (o.trace) { for (const [i, v] of versions.entries()) { mkdirSync(join(dir, `t${i}`)); trace(v, commands, fx, join(dir, `t${i}`), release); } return; }

    const results = versions.map((v) => ({ ...v, times: {}, said: {} }));
    // Not counted: puts the binaries, the tools and the fixture in the disk cache.
    for (const r of results) time(r.bin, COMMANDS.find((c) => c.name === "links"), fx);
    if (!o.check) await rest(2500);
    for (const c of commands) {
      let runs = o.runs;
      for (let run = 0; run < runs; run++) {
        for (const r of turn(results, run)) {
          const { ms, said } = time(r.bin, c, fx);
          r.said[c.name] = said;
          (r.times[c.name] ??= []).push(ms);
          // --check needs no rests: the versions take turns, so a processor that slows down slows both.
          if (!o.check) await rest(ms);
        }
        // A quick command's few ms are mostly noise, and more runs of it cost nothing.
        if (o.check && run === 0 && results.every((r) => r.times[c.name][0] < QUICK)) runs *= 5;
      }
    }
    if (view && process.platform !== "linux") console.error("view: not timed; it needs the script command of util-linux");
    else if (view)
      for (let run = 0; run < o.runs; run++)
        for (const r of turn(results, run))
          for (const [step, ms] of Object.entries(await viewSession(r.bin, fx)))
            (r.times[`view: ${step}`] ??= []).push(...ms);

    const battery = onBattery(), counts = cpus()[0].model.includes(TARGET_CPU) && !battery;
    const machine = `${cpus()[0].model.trim()}, ${cpus().length} threads, ${process.platform} ${kernel()} ${process.arch}; release ${basename(release)}${battery ? "; ON BATTERY: slower than the targets assume" : ""}`;
    // The last version given is the one under test: the ones before it are there to compare with.
    const tested = results.at(-1), missed = over(tested.times);
    const slow = o.check ? slower(results[0].times, tested.times) : [];
    if (o.check ? slow.length > 0 : counts && missed.length > 0) process.exitCode = 1;
    if (o.json) {
      console.log(JSON.stringify({ machine, fixture: FIXTURE, versions: results.map((r) => ({ label: r.label, times: r.times })), ...(o.check && { slower: slow }) }, null, 2));
      return;
    }
    const note = (r, name) => {
      if (!o.check) return over(r.times).includes(name) ? "  OVER TARGET" : "";
      if (r === results[0]) return "";
      const share = Math.round((median(r.times[name]) / median(results[0].times[name]) - 1) * 100);
      return `  ${share < 0 ? "" : "+"}${share}%${r === tested && slow.includes(name) ? "  SLOWER" : ""}`;
    };
    console.log(`${machine}\nfixture ${FIXTURE.slice(0, 7)}; median (fastest to slowest, runs)`);
    for (const name of Object.keys(results[0].times)) {
      console.log(`\n${name}${o.check ? "" : `  (target ${TARGETS[name]} ms)`}`);
      for (const r of results) console.log(`  ${summary(r.times[name])}  ${r.label}${note(r, name)}`);
      if (results.some((r) => r.said[name] !== results[0].said[name])) console.log("  ! the versions' output differs");
    }
    if (o.check) {
      const margin = `${MARGIN.share * 100}% and ${MARGIN.ms} ms`;
      console.log(`\n${tested.label}: ${slow.length === 0 ? `nothing is slower than the reference by more than ${margin}`
        : `slower than the reference by more than ${margin}: ${slow.join(", ")}\nWhat to do: docs/benchmarks.md §5, The check in CI`}`);
      return;
    }
    console.log(`\n${tested.label}: ${missed.length === 0 ? "every target met" : `over target: ${missed.join(", ")}`}`
      + (counts ? "" : `; the targets are for an ${TARGET_CPU} on mains power, so this does not count`));
  } finally { rmSync(dir, { recursive: true, force: true }); }
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) await main();
