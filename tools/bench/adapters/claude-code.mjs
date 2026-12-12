// STACK SPECIFIC: the Claude Code adapter for the bench runners.
// Runs one headless session and returns the tool-neutral run result the
// runners check (docs/benchmarks.md §3). Read from Claude Code 2.1.34x.
import { spawnSync } from "node:child_process";
import { readdirSync, rmdirSync } from "node:fs";
import { homedir } from "node:os";
import { join, resolve } from "node:path";

// Tools the agent may use. Read, Glob and Grep never write. Bash is limited to
// read-only commands below; --permission-mode dontAsk denies everything else
// without asking, so the session cannot write even if the model tries.
const tools = ["Read", "Glob", "Grep", "Bash"];
const allowedBash = [
  "factory next",
  "backlog task list", "backlog task view", "backlog board view", "backlog search",
  "openspec list", "openspec show",
  "git status", "git log", "git show", "git diff",
  "ls", "cat", "head", "grep", "find",
].map((c) => `Bash(${c}:*)`);

/**
 * @param {{dir: string, readDirs: string[], allow: string[], prompt: string, model: string, budgetUsd: number, timeoutS: number, env: object}} o
 * @returns {{ok: boolean, error?: string, text: string, costUsd: number, input: number, cacheWrite: number,
 *   cacheRead: number, output: number, turns: number, filesRead: string[], commands: string[], toolCalls: number,
 *   denials: number,
 *   raw: string}}
 */
export function run(o) {
  const args = [
    "-p", o.prompt,
    "--model", o.model,
    "--output-format", "stream-json", "--verbose",
    "--permission-mode", "dontAsk",
    "--tools", tools.join(","),
    "--allowed-tools", ...allowedBash, ...(o.allow ?? []).map((c) => `Bash(${c})`), // exact commands
    "--max-budget-usd", String(o.budgetUsd),
    ...(o.readDirs ?? []).flatMap((d) => ["--add-dir", d]), // readable; dontAsk still denies writes
    // Keep the person's own setup out of the measurement: no user settings,
    // plugins, MCP servers or skills; nothing saved to their session list.
    "--setting-sources", "project,local",
    "--strict-mcp-config",
    "--disable-slash-commands",
    "--no-session-persistence",
  ];
  const p = spawnSync("claude", args, {
    cwd: o.dir, env: o.env, encoding: "utf8", timeout: o.timeoutS * 1000, maxBuffer: 64 * 1024 * 1024,
    stdio: ["ignore", "pipe", "pipe"],
  });
  const raw = p.stdout ?? "";
  removeEmptyProjectDir(o.dir, o.env);
  if (p.error) return fail(`claude did not run: ${p.error.message}`, raw);
  return parse(raw, p.status, p.stderr ?? "");
}

/** Turns Claude Code's stream-json lines into a run result. Exported for tests. */
export function parse(raw, status = 0, stderr = "") {
  const reads = [], shell = []; // [tool_use id, path or command]
  let toolCalls = 0, result = null;
  for (const line of raw.split("\n")) {
    if (!line.trim()) continue;
    let e;
    try { e = JSON.parse(line); } catch { continue; }
    if (e.type === "assistant") {
      for (const b of e.message?.content ?? []) {
        if (b.type !== "tool_use") continue;
        toolCalls++;
        // Files the Read tool opened; shell commands go to the runner, which finds the files in them.
        if (b.name === "Read" && b.input?.file_path) reads.push([b.id, b.input.file_path]);
        if (b.name === "Bash" && b.input?.command) shell.push([b.id, b.input.command]);
      }
    }
    if (e.type === "result") result = e;
  }
  if (!result) return fail(`no result from claude (exit ${status}): ${stderr.trim().slice(0, 300)}`, raw);
  const u = result.usage ?? {};
  const denied = new Set((result.permission_denials ?? []).map((d) => d.tool_use_id)); // these never ran
  const ran = (list) => [...new Set(list.filter(([id]) => !denied.has(id)).map(([, v]) => v))];
  return {
    ok: !result.is_error,
    error: result.is_error ? `claude ended with ${result.subtype}` : undefined,
    text: typeof result.result === "string" ? result.result : "",
    costUsd: result.total_cost_usd ?? 0,
    input: u.input_tokens ?? 0,
    cacheWrite: u.cache_creation_input_tokens ?? 0,
    cacheRead: u.cache_read_input_tokens ?? 0,
    output: u.output_tokens ?? 0,
    turns: result.num_turns ?? 0,
    filesRead: ran(reads),
    commands: ran(shell),
    toolCalls,
    denials: denied.size,
    raw,
  };
}

/**
 * Claude Code makes ~/.claude/projects/<escaped cwd>/memory/ even with
 * --no-session-persistence. Remove it when nothing was written there, so bench
 * runs leave no trace in the person's setup.
 */
function removeEmptyProjectDir(cwd, env) {
  const config = env?.CLAUDE_CONFIG_DIR || join(homedir(), ".claude");
  const dir = join(config, "projects", resolve(cwd).replace(/[^A-Za-z0-9]/g, "-"));
  const prune = (d) => {
    let entries;
    try { entries = readdirSync(d, { withFileTypes: true }); } catch { return false; }
    if (!entries.every((e) => e.isDirectory() && prune(join(d, e.name)))) return false;
    try { rmdirSync(d); return true; } catch { return false; }
  };
  prune(dir);
}

function fail(error, raw) {
  return { ok: false, error, text: "", costUsd: 0, input: 0, cacheWrite: 0, cacheRead: 0, output: 0, turns: 0,
    filesRead: [], commands: [], toolCalls: 0, denials: 0, raw };
}
