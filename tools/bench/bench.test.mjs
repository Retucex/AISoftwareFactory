// Unit tests for the bench runners and adapters: node --test tools/bench
// No agent runs here; a real run is `node tools/bench/continue/run.mjs`.
import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { test } from "node:test";
import { parse } from "./adapters/claude-code.mjs";
import { buildWorkspace, check, filesRead, parseArgs, words } from "./continue/run.mjs";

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
