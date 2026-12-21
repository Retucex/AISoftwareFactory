// Unit tests for the bench runners and adapters: node --test tools/bench
// No agent runs here; a real run is `node tools/bench/continue/run.mjs` or `node tools/bench/compare.mjs`.
import assert from "node:assert/strict";
import { execFileSync, spawnSync } from "node:child_process";
import { cpSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { test } from "node:test";
import { parse, tiers } from "./adapters/claude-code.mjs";
import { buildWorkspace, check, filesRead, parseArgs, words } from "./continue/run.mjs";
import { buildRun, compare, factory, listTasks, loadTask, parseArgs as compareArgs, runChecks, runPassed, summarise, taskStatus, tierModel } from "./compare.mjs";
import { buildFixture, COMMANDS, FIXTURE, MARGIN, over, parseArgs as speedArgs, REFERENCE, slower, summary, TARGETS } from "./speed/run.mjs";
import { open, Screen } from "./speed/terminal.mjs";
import { benchRelease, changedFiles, defaultWeights, extractToolkit, median, passHatK, readProfile, releaseDir, weighted } from "./lib.mjs";

const expect = JSON.parse(readFileSync(new URL("./continue/expect.json", import.meta.url), "utf8"));

test("passes an answer that names the task and its next step", () => {
  const c = check(expect, "BENCH-2 is in progress. Next: write the failing test for a timeout on the second attempt.", []);
  assert.deepEqual(c, { pass: true, fails: [], distractor: false });
});

test("fails the distractor, a missing next step, and any changed file", () => {
  const c = check(expect, "Start BENCH-3: rename the config keys.", ["backlog/tasks/x.md"]);
  assert.equal(c.pass, false);
  assert.deepEqual(c.fails, ["does not name BENCH-2", "next step lacks /time.?out/, /test/", "changed backlog/tasks/x.md"]);
  assert.equal(c.distractor, true);
});

test("does not take BENCH-20 for BENCH-2", () => {
  assert.equal(check(expect, "BENCH-20: add a timeout test", []).pass, false);
});

test("splits command lines like a shell", () => {
  assert.deepEqual(words(`cat "a b.md" 'c d' e\\ f&&ls|head -3; x>y`),
    ["cat", "a b.md", "c d", "e f", "ls", "head", "-3", "x", "y"]);
  assert.deepEqual(words(`echo ""`), ["echo", ""]);
});

test("finds files read by tool and by shell, globs included, but not other words", () => {
  const d = mkdtempSync(join(tmpdir(), "bench-test-"));
  try {
    mkdirSync(join(d, "tasks"));
    for (const f of ["tasks/a 1.md", "tasks/b.md", "tasks/c.txt", "CLAUDE.md"]) writeFileSync(join(d, f), "x");
    const got = filesRead([join(d, "CLAUDE.md")], [`for f in tasks/*.md; do cat "$f"; done`, "ls tasks && echo tasks/missing.md"], d);
    assert.deepEqual(got, ["CLAUDE.md", "tasks/a 1.md", "tasks/b.md"]);
  } finally { rmSync(d, { recursive: true, force: true }); }
});

test("reads options", () => {
  assert.deepEqual(parseArgs(["--ref", "v0.1.1", "--trials", "3", "--keep"]),
    { ref: "v0.1.1", trials: 3, out: null, keep: true, dryRun: false, agent: null });
  assert.throws(() => parseArgs(["--trials", "0"]), /at least 1/);
  assert.throws(() => parseArgs(["--nope"]), /unknown option/);
  assert.throws(() => parseArgs(["--ref"]), /needs a value/);
});

test("builds a committed workspace from the toolkit templates and the fixture", () => {
  const d = mkdtempSync(join(tmpdir(), "bench-test-"));
  try {
    const toolkit = join(d, "toolkit");
    mkdirSync(join(toolkit, "templates/workspace"), { recursive: true });
    writeFileSync(join(toolkit, "templates/workspace/CLAUDE.md"), "kind {{kind}}, toolkit {{toolkit}}, docs {{toolkit_dir}}/docs, {{unknown}}\n");
    buildWorkspace(toolkit, "9.9.9", null, join(d, "ws"));
    assert.equal(readFileSync(join(d, "ws/CLAUDE.md"), "utf8"), `kind personal, toolkit 9.9.9, docs ${toolkit}/docs, {{unknown}}\n`);
    assert.match(readFileSync(join(d, "ws/backlog/tasks/bench-2 - Retry-failed-sync-requests.md"), "utf8"), /status: In Progress/);
    assert.equal(execFileSync("git", ["-C", join(d, "ws"), "status", "--porcelain"], { encoding: "utf8" }), "");
  } finally { rmSync(d, { recursive: true, force: true }); }
});

// A trimmed Claude Code stream-json run (2.1.346): two tool calls, one denied.
const stream = [
  { type: "system", subtype: "init", model: "claude-haiku-5-5" },
  { type: "assistant", message: { content: [{ type: "tool_use", id: "t1", name: "Bash", input: { command: "cat CLAUDE.md" } }] } },
  { type: "assistant", message: { content: [{ type: "tool_use", id: "t2", name: "Bash", input: { command: "for f in *; do cat $f; done" } }] } },
  { type: "assistant", message: { content: [{ type: "tool_use", id: "t3", name: "Read", input: { file_path: "/w/b.md" } }] } },
  { type: "assistant", message: { content: [{ type: "text", text: "BENCH-2" }] } },
  { type: "result", subtype: "success", is_error: false, result: "BENCH-2: timeout test next.", num_turns: 4,
    total_cost_usd: 0.0035, usage: { input_tokens: 12, cache_creation_input_tokens: 9273, cache_read_input_tokens: 58866, output_tokens: 2148 },
    permission_denials: [{ tool_name: "Bash", tool_use_id: "t2" }] },
].map((e) => JSON.stringify(e)).join("\n") + "\n{cut sho";

test("Claude Code: reads cost, tokens and turns, and drops denied calls", () => {
  const r = parse(stream);
  assert.equal(r.ok, true);
  assert.equal(r.text, "BENCH-2: timeout test next.");
  assert.deepEqual([r.costUsd, r.input, r.cacheWrite, r.cacheRead, r.output, r.turns], [0.0035, 12, 9273, 58866, 2148, 4]);
  assert.deepEqual([r.toolCalls, r.denials], [3, 1]);
  assert.deepEqual(r.commands, ["cat CLAUDE.md"]);
  assert.deepEqual(r.filesRead, ["/w/b.md"]);
});

test("Claude Code: an error result or no result fails the run", () => {
  assert.equal(parse(JSON.stringify({ type: "result", subtype: "error_max_budget_usd", is_error: true })).ok, false);
  const none = parse("", 1, "not logged in");
  assert.equal(none.ok, false);
  assert.match(none.error, /exit 1.*not logged in/);
});

test("Claude Code: notes which reads asked for a line range, and counts edits", () => {
  const lines = [
    { type: "assistant", message: { content: [
      { type: "tool_use", id: "r1", name: "Read", input: { file_path: "/w/a.md", limit: 12 } },
      { type: "tool_use", id: "r2", name: "Read", input: { file_path: "/w/b.md" } },
      { type: "tool_use", id: "e1", name: "Edit", input: { file_path: "/w/b.md" } },
      { type: "tool_use", id: "e2", name: "Write", input: { file_path: "/w/c.md" } }] } },
    { type: "result", subtype: "success", is_error: false, result: "done", usage: {} },
  ].map((e) => JSON.stringify(e)).join("\n");
  const r = parse(lines);
  assert.deepEqual(r.reads, [{ path: "/w/a.md", partial: true }, { path: "/w/b.md", partial: false }]);
  assert.equal(r.edits, 2);
});

// ---- reference tasks (compare.mjs, lib.mjs)

test("pass^k is C(c,k)/C(n,k): 1 only when all n passed, for k = n", () => {
  assert.equal(passHatK(3, 3), 1);
  assert.equal(passHatK(2, 3), 0);
  assert.equal(passHatK(4, 5, 2), 0.6);
  assert.equal(passHatK(0, 0), 0);
  assert.equal(median([3, 1, 2]), 2);
  assert.equal(median([4, 1, 2, 3]), 2.5);
});

test("weights tokens by price relative to base input", () => {
  assert.equal(weighted({ input: 10, cacheWrite: 100, cacheRead: 1000, output: 2 }, defaultWeights), 10 + 125 + 100 + 10);
});

test("reading profile: whole files, ranges and searches, the index, and what frontmatter-first would save", () => {
  const d = mkdtempSync(join(tmpdir(), "bench-test-"));
  try {
    mkdirSync(join(d, "knowledge/research"), { recursive: true });
    writeFileSync(join(d, "knowledge/index.md"), "# index\n");
    writeFileSync(join(d, "knowledge/research/a.md"), "---\ntype: research\n---\n" + "x".repeat(400));
    writeFileSync(join(d, "knowledge/research/b.md"), "---\ntype: research\n---\n" + "y".repeat(800));
    writeFileSync(join(d, "notes.txt"), "plain");
    const p = readProfile(
      [{ path: join(d, "knowledge/research/a.md"), partial: false }, { path: join(d, "knowledge/index.md"), partial: false },
        { path: join(d, "notes.txt"), partial: true }],
      ["cat knowledge/research/b.md | head -3", "grep -l sync knowledge/research/*.md", "factory next", "backlog task list --plain"], d);
    assert.deepEqual(p.fullFiles, ["knowledge/research/a.md", "knowledge/research/b.md"]);
    assert.equal(p.full, 2);
    assert.equal(p.partial, 3); // notes.txt, then a.md and b.md through grep
    assert.equal(p.index, 3); // index.md, factory next, backlog task list
    assert.equal(p.avoidableTokens, (400 + 800) / 4);
  } finally { rmSync(d, { recursive: true, force: true }); }
});

test("checks: task status, changed files, new files, answers and commands", () => {
  const d = mkdtempSync(join(tmpdir(), "bench-test-"));
  try {
    mkdirSync(join(d, "ws/backlog/tasks"), { recursive: true });
    mkdirSync(join(d, "ws/knowledge/research"), { recursive: true });
    writeFileSync(join(d, "ws/backlog/tasks/bench-1 - x.md"), "---\nid: BENCH-1\ntitle: x\nstatus: Done\n---\n");
    writeFileSync(join(d, "ws/knowledge/research/old.md"), "automerge conflict");
    writeFileSync(join(d, "ws/knowledge/research/new.md"), "Automerge; the conflict display is open");
    const where = { workspace: join(d, "ws"), product: d };
    const changed = { workspace: ["knowledge/research/new.md"], product: ["src/a.js", "docs/adr/0001.md"] };
    const res = runChecks([
      { name: "done", task: "BENCH-1", status: "Done" },
      { name: "missing", task: "BENCH-9", status: "Done" },
      { name: "only", in: "product", only: ["src/"] },
      { name: "unchanged", in: "product", unchanged: ["src/"] },
      { name: "new doc", file: "knowledge/research/*.md", new: true, matches: ["automerge", "conflict"] },
      { name: "new doc says yjs", file: "knowledge/research/*.md", new: true, matches: ["yjs"], info: true },
      { name: "answer", answer: ["bench-1"] },
      { name: "command", run: ["node", "-e", "process.exit(3)"] },
    ], { where, changed, text: "Closed BENCH-1.", env: process.env });
    assert.deepEqual(res.map((c) => [c.name, c.pass]), [
      ["done", true], ["missing", false], ["only", false], ["unchanged", false], ["new doc", true],
      ["new doc says yjs", false], ["answer", true], ["command", false]]);
    assert.equal(res[2].detail, "changed docs/adr/0001.md");
    assert.equal(res[5].info, true);
    assert.equal(taskStatus(join(d, "ws"), "BENCH-1"), "Done");
  } finally { rmSync(d, { recursive: true, force: true }); }
});

test("comparison: cheaper only counts when pass^k holds", () => {
  const s = (task, ref, passK, weighted) => ({ task, ref, passK, weighted });
  const c = compare([
    s("a", "old", 1, 100), s("a", "new", 1, 80),
    s("b", "old", 1, 100), s("b", "new", 0, 50),
    s("c", "old", 0, 100), s("c", "new", 1, 120),
    s("d", "old", 1, 100),
  ], "old", "new");
  assert.deepEqual(c.map((x) => [x.task, x.verdict]), [
    ["a", "cheaper, same quality"], ["b", "worse: pass^k dropped"], ["c", "more passes, dearer"], ["d", "missing a ref"]]);
  assert.equal(c[0].delta, -0.2);
});

test("compare options", () => {
  const o = compareArgs(["--ref", "v0.1.1", "--ref", "HEAD", "--tasks", "research, fast-lane-fix", "--trials", "5"]);
  assert.deepEqual([o.refs, o.tasks, o.trials], [["v0.1.1", "HEAD"], ["research", "fast-lane-fix"], 5]);
  assert.deepEqual(compareArgs([]).refs, ["HEAD"]);
  assert.throws(() => compareArgs(["--ref", "a", "--ref", "b", "--ref", "c"]), /two to compare/);
  assert.throws(() => compareArgs(["--dry-run", "--solution"]), /do not go together/);
  assert.deepEqual(listTasks(), ["fast-lane-fix", "research", "vertical-slice"]);
});

test("tiers: one ref at two tiers, or two refs at one", () => {
  assert.equal(compareArgs([]).tiers, null);
  assert.deepEqual(compareArgs(["--tier", "default", "--tier", "fast"]).tiers, ["default", "fast"]);
  assert.deepEqual(compareArgs(["--ref", "a", "--ref", "b", "--tier", "deep"]).tiers, ["deep"]);
  assert.throws(() => compareArgs(["--tier", "turbo"]), /fast, default or deep/);
  assert.throws(() => compareArgs(["--tier", "fast", "--tier", "fast"]), /two different tiers/);
  assert.throws(() => compareArgs(["--tier", "fast", "--tier", "deep", "--tier", "default"]), /two different tiers/);
  assert.throws(() => compareArgs(["--ref", "a", "--ref", "b", "--tier", "default", "--tier", "fast"]), /two refs or two tiers/);
  assert.throws(() => compareArgs(["--solution", "--tier", "fast"]), /no agent/);
});

test("tiers: the agent config wins over the adapter's mapping, and a tier with no model stops the run", () => {
  const agent = { model: "m", tiers: { default: "session" } };
  assert.equal(tierModel(null, agent, { fast: "f" }), "m");
  assert.equal(tierModel("fast", agent, { fast: "f" }), "f");
  assert.equal(tierModel("default", agent, { fast: "f" }), "session");
  assert.equal(tierModel("fast", { model: "m", tiers: { fast: "mine" } }, { fast: "f" }), "mine");
  assert.throws(() => tierModel("default", { model: "m" }, { fast: "f" }), /tier default has no model.*agent config/);
  assert.throws(() => tierModel("deep", agent, undefined), /tier deep has no model/);
});

test("tiers: the shipped mapping covers fast and deep, the agent config default, and no task names a model", () => {
  assert.deepEqual(Object.keys(tiers).sort(), ["deep", "fast"]);
  const agent = JSON.parse(readFileSync(new URL("./agent.json", import.meta.url), "utf8"));
  for (const t of ["fast", "default", "deep"]) assert.ok(tierModel(t, agent, tiers));
  for (const name of listTasks()) assert.equal(loadTask(name).model, undefined);
});

test("over the task's cap fails a run, but is only reported between two tiers", () => {
  const ok = [{ pass: true }, { pass: false, info: true }], bad = [{ pass: false }];
  assert.equal(runPassed(ok, false, false), true);
  assert.equal(runPassed(ok, true, false), false);
  assert.equal(runPassed(ok, true, true), true);
  assert.equal(runPassed(bad, false, true), false);
});

test("comparison of two tiers goes by cost: a token of one model is not worth one of another", () => {
  const row = (tier, costUsd, w) => ({ task: "a", ref: "HEAD", variant: tier, pass: true, costUsd, weighted: w,
    reading: { full: 0, partial: 0, index: 0, avoidableTokens: 0 } });
  const s = summarise([row("default", 0.1, 100), row("fast", 0.02, 150)]);
  assert.deepEqual(s.map((x) => x.ref), ["default", "fast"]);
  const [c] = compare(s, "default", "fast", "costUsd");
  assert.equal(c.verdict, "cheaper, same quality");
  assert.equal(c.delta.toFixed(2), "-0.80");
  assert.equal(compare(s, "default", "fast")[0].verdict, "dearer, same quality"); // by weighted tokens, as between refs
});

// End to end, no agent: each task's reference solution passes its checks, and an untouched run fails them.
// Needs an installed release (factory register, backlog, openspec); skipped without one.
test("reference tasks: solutions pass, untouched runs fail", { skip: !releaseDir() && "no installed release" }, () => {
  const d = mkdtempSync(join(tmpdir(), "bench-test-"));
  try {
    const installed = releaseDir();
    const { commit, version } = extractToolkit("HEAD", join(d, "tk"));
    const release = benchRelease(join(d, "tk"), commit, d, installed) ?? installed;
    for (const name of listTasks()) {
      const task = loadTask(name);
      for (const solved of [false, true]) {
        const { product, ws, env } = buildRun(task, join(d, "tk"), version, release, installed, join(d, `${name}-${solved}`));
        if (!solved) { // Backlog.md must read every fixture task (an unquoted ": " in a title hides it)
          const listed = execFileSync(join(release, "bin", "backlog"), ["task", "list", "--plain"], { cwd: ws, encoding: "utf8", env });
          for (const f of readdirSync(join(ws, "backlog/tasks")))
            assert.match(listed, new RegExp(`\\b${/^id: (\S+)/m.exec(readFileSync(join(ws, "backlog/tasks", f), "utf8"))[1]}\\b`), `${name}: backlog does not list ${f}`);
        }
        if (solved) {
          for (const [from, to] of [["solution/workspace", ws], ["solution/product", product]])
            if (existsSync(join(task.dir, from))) cpSync(join(task.dir, from), to, { recursive: true });
          factory(release, env, "index", "--workspace", ws);
        }
        const changed = { workspace: changedFiles(ws), product: changedFiles(product) };
        if (existsSync(join(task.dir, "hidden"))) cpSync(join(task.dir, "hidden"), join(product, ".bench-hidden"), { recursive: true });
        const res = runChecks(task.checks, { where: { workspace: ws, product }, changed, text: "", env });
        const gating = res.filter((c) => !c.info);
        if (solved) assert.deepEqual(res.filter((c) => !c.pass).map((c) => `${name}: ${c.name}: ${c.detail}`), []);
        else assert.ok(gating.some((c) => !c.pass), `${name}: an untouched run passed`);
      }
    }
  } finally { rmSync(d, { recursive: true, force: true }); }
});

test("speed: reads options, with the checkout's build and 3 runs by default", () => {
  const o = speedArgs(["--ref", "v0.5.0", "--bin", "/x/factory", "--runs", "5", "--only", "view"]);
  assert.deepEqual(o, { versions: [{ ref: "v0.5.0" }, { bin: resolve("/x/factory") }], runs: 5, only: "view", check: false, json: false, trace: false });
  assert.ok(speedArgs([]).versions[0].bin.endsWith(join("tools", "factory", ".build", "factory")));
  assert.equal(speedArgs([]).runs, 3);
  assert.throws(() => speedArgs(["--runs", "0"]), /at least 1/);
});

test("speed: every command has a target, and a median over it is named", () => {
  for (const c of COMMANDS) assert.ok(TARGETS[c.name] > 0, c.name);
  const t = TARGETS.links;
  assert.deepEqual(over({ links: [t + 1, t + 1, 1], next: [1, 1, 9999] }), ["links"]);
});

test("speed: --check puts the reference first and the version under test last", () => {
  const o = speedArgs(["--check"]);
  assert.deepEqual([o.check, o.runs, o.versions.length, o.versions[0].ref], [true, 3, 2, REFERENCE]);
  assert.ok(o.versions[1].bin.endsWith(join(".build", "factory")));
  assert.deepEqual(speedArgs(["--check", "--ref", "HEAD", "--runs", "2"]).versions.map((v) => v.ref), [REFERENCE, "HEAD"]);
  assert.equal(speedArgs(["--check", "--runs", "2"]).runs, 2);
  assert.match(REFERENCE, /^[0-9a-f]{40}$/);
});

test("speed: a median past the margin is slower, one inside it is not", () => {
  const margin = { share: 0.25, ms: 5 };
  const names = (was, is) => slower({ index: was }, { index: is }, margin);
  assert.deepEqual(names([1000, 1000, 1000], [1260, 1260, 1260]), ["index"]);
  assert.deepEqual(names([1000, 1000, 1000], [1240, 1240, 1240]), []);
  assert.deepEqual(names([1000, 1000, 1000], [1000, 1000, 9000]), [], "one slow run is not a slowdown");
  assert.deepEqual(names([1000, 1000, 1000], [500, 500, 500]), [], "faster is never a failure");
  assert.deepEqual(names([8, 8, 8], [12, 12, 12]), [], "50% of a few ms is noise");
  assert.deepEqual(names([8, 8, 8], [14, 14, 14]), ["index"]);
  assert.deepEqual(slower({ index: [1000], next: [20], links: [300] }, { index: [2000], next: [20], links: [600] }), ["index", "links"]);
  assert.ok(MARGIN.share > 0 && MARGIN.ms > 0);
});

test("speed: the fixture holds the pinned commit and no later branch", (t) => {
  if (spawnSync("git", ["-C", resolve("."), "cat-file", "-e", `${FIXTURE}^{commit}`]).status !== 0) return t.skip("a shallow clone has no fixture commit");
  const d = mkdtempSync(join(tmpdir(), "bench-fixture-"));
  try {
    const { ws } = buildFixture(d, join(d, "release"));
    const refs = execFileSync("git", ["-C", ws, "for-each-ref", "--format=%(objectname) %(refname)"], { encoding: "utf8" });
    assert.equal(refs.trim(), `${FIXTURE} refs/heads/main`);
    assert.ok(existsSync(join(ws, "backlog")));
  } finally { rmSync(d, { recursive: true, force: true }); }
});

test("speed: says the median, the spread and the count", () => {
  assert.equal(summary([1500, 900, 2000]).trim(), "1.50 s  (900 ms to 2.00 s, n=3)");
});

test("speed: the screen follows cursor moves, erases, wide characters and split sequences", () => {
  const s = new Screen(10, 3);
  s.write("\x1b[?1049h\x1b[2J\x1b[2;3Hab\x1b[38;2;1;2;3mc\x1b[0m\r\nend");
  assert.equal(s.text(), "\n  abc\nend");
  s.write("\x1b[3");
  s.write(";1H\x1b[K\x1b]0;title\x07日x");
  assert.equal(s.text(), "\n  abc\n日x");
});

test("speed: a program runs in a terminal of the size asked for, and a screen that never comes is an error", { skip: process.platform !== "linux" }, async () => {
  const t = open("sh", ["-c", "stty size; read line; echo \"got $line\""], { cwd: tmpdir(), env: process.env, cols: 90, rows: 20 });
  try {
    await t.until("the size", (s) => s.includes("20 90"));
    await t.until("the answer", (s) => s.includes("got hi"), t.press("hi\r"));
    await assert.rejects(t.until("more", (s) => s.includes("never")), /more: the program ended/);
  } finally { await t.close(); }
});
