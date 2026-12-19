// Shared parts of the bench runners (docs/benchmarks.md): the toolkit at a
// ref, the release the agent runs, workspace rendering, what an agent read,
// and the statistics the reports print. Tool neutral: nothing here knows the
// AI tool, which lives in adapters/<tool>.mjs.
import { spawnSync } from "node:child_process";
import { chmodSync, cpSync, existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, symlinkSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, dirname, join, relative, resolve } from "node:path";
import { fileURLToPath } from "node:url";

export const bench = dirname(fileURLToPath(import.meta.url));
export const repo = resolve(bench, "../..");

export function sh(cmd, args, opts = {}) {
  const p = spawnSync(cmd, args, { encoding: "utf8", ...opts });
  if (p.status !== 0) throw new Error(`${cmd} ${args.join(" ")} failed: ${(p.stderr || p.error?.message || "").trim()}`);
  return p.stdout;
}

/** The toolkit at `ref`, extracted to `dir`. Returns its commit and version. */
export function extractToolkit(ref, dir) {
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
export function releaseDir() {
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
export function benchRelease(toolkitDir, commit, out, installed) {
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

/** The environment and exact extra commands an agent gets for `release` (null: none). */
export function agentEnv(release) {
  const env = { ...process.env };
  const sep = process.platform === "win32" ? ";" : ":";
  if (release) env.PATH = `${join(release, "bin")}${sep}${env.PATH}`;
  // The workspace CLAUDE.md says to run this in each shell; allow exactly it, not eval in general.
  const allow = release ? [`eval "$(${join(release, "bin")}/factory env)"`, `${join(release, "bin")}/factory env`, 'eval "$(factory env)"', "factory env"] : [];
  return { env, allow };
}

/** Renders the workspace templates as `factory init` does into `dir`, then copies each of `fixtures` over it. */
export function renderWorkspace(toolkitDir, version, release, dir, fixtures) {
  mkdirSync(dir, { recursive: true });
  const vars = { name: "bench", kind: "personal", toolkit: version, toolkit_dir: toolkitDir, release: release ?? join(toolkitDir, ".no-release") };
  for (const f of ["CLAUDE.md", "factory.yml", "GLOSSARY.md"]) {
    const src = join(toolkitDir, "templates/workspace", f);
    if (!existsSync(src)) continue;
    writeFileSync(join(dir, f), readFileSync(src, "utf8").replace(/\{\{(\w+)\}\}/g, (m, k) => vars[k] ?? m));
  }
  for (const d of ["knowledge/ideas", "knowledge/research", "knowledge/questions", "knowledge/repos", "targets"]) {
    mkdirSync(join(dir, d), { recursive: true });
    if (readdirSync(join(dir, d)).length === 0) writeFileSync(join(dir, d, ".gitkeep"), "");
  }
  for (const f of fixtures) if (existsSync(f)) cpSync(f, dir, { recursive: true });
}

/** Makes `dir` a git repo with everything in it committed, so a run's changes show in git status. */
export function commitAll(dir, message) {
  if (!existsSync(join(dir, ".git"))) sh("git", ["init", "-q", "-b", "main", dir]);
  const git = ["-C", dir, "-c", "user.name=bench", "-c", "user.email=bench@example.invalid", "-c", "commit.gpgsign=false"];
  sh("git", [...git, "add", "-A"]);
  sh("git", [...git, "commit", "-q", "--allow-empty", "-m", message]);
}

/** Files changed, added or removed in the git repo at `dir` since its last commit. */
export function changedFiles(dir) {
  return sh("git", ["-C", dir, "status", "--porcelain", "--untracked-files=all"])
    .split("\n").filter(Boolean).map((l) => l.slice(3).replace(/^"|"$/g, ""));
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

const isFile = (p) => { try { return statSync(p).isFile(); } catch { return false; } };

/** Paths a command word names, relative to `dir`: the file itself, or one level of glob in its last part. */
function namedFiles(w, dir) {
  if (!w || w.startsWith("-")) return [];
  const full = resolve(dir, w);
  if (!w.includes("*")) return isFile(full) ? [full] : [];
  const d = dirname(full), re = new RegExp("^" + basename(full).replace(/[.+^${}()|[\]\\]/g, "\\$&").replace(/\*/g, ".*") + "$");
  return !d.includes("*") && existsSync(d) ? readdirSync(d).filter((f) => re.test(f)).map((f) => join(d, f)).filter(isFile) : [];
}

const rel = (dir, p) => relative(dir, p).replace(/\\/g, "/");

/** Files an agent read: its read-tool paths, plus words of its shell commands that name a file, globs included. */
export function filesRead(paths, commands, dir) {
  const found = new Set();
  for (const p of paths) found.add(rel(dir, resolve(dir, p)));
  for (const w of commands.flatMap(words)) for (const f of namedFiles(w, dir)) found.add(rel(dir, f));
  return [...found].sort();
}

// Commands that print part of a file, and the ones that list the board or the knowledge base.
const partialCommands = new Set(["head", "tail", "sed", "grep", "rg", "awk"]);
const indexCommands = [/^factory next\b/, /^backlog task list\b/, /^backlog search\b/, /^openspec list\b/];

/** Bytes of `text` after its frontmatter; 0 when it has none. */
export function bodyBytes(text) {
  const m = /^---\r?\n[\s\S]*?\r?\n---\r?\n?/.exec(text);
  return m ? Buffer.byteLength(text.slice(m[0].length)) : 0;
}

/**
 * How an agent read (TASK-28 AC 4, CLAUDE.md rule 5: frontmatter or index
 * before whole files). `reads` are read-tool calls `{path, partial}` (partial:
 * it asked for a line range); `commands` the shell commands that ran.
 * - full: whole-file reads (read tool without a range, `cat`)
 * - partial: line ranges and searches (`head`, `sed -n`, `grep`...)
 * - index: reads of knowledge/index.md and listings (`factory next`, `backlog task list`...)
 * - avoidableTokens: estimated tokens of the bodies of markdown files with
 *   frontmatter that were read whole: what reading only their frontmatter
 *   would have saved (4 bytes a token, the files as they are after the run).
 */
export function readProfile(reads, commands, dir) {
  const full = new Set(), partial = new Set();
  let index = 0;
  const isIndex = (p) => p.endsWith("knowledge/index.md");
  for (const r of reads) {
    const p = rel(dir, resolve(dir, r.path));
    if (isIndex(p)) index++;
    else (r.partial ? partial : full).add(p);
  }
  for (const c of commands) {
    for (const seg of c.split(/&&|\|\||[;|]/)) {
      const w = words(seg.trim());
      if (!w.length) continue;
      if (indexCommands.some((re) => re.test(w.join(" ")))) { index++; continue; }
      const kind = w[0] === "cat" ? full : partialCommands.has(w[0]) ? partial : null;
      if (!kind) continue;
      for (const f of w.slice(1).flatMap((x) => namedFiles(x, dir))) {
        const p = rel(dir, f);
        if (isIndex(p)) index++; else kind.add(p);
      }
    }
  }
  let avoidable = 0;
  for (const p of full) {
    const f = resolve(dir, p);
    if (p.endsWith(".md") && isFile(f)) avoidable += bodyBytes(readFileSync(f, "utf8"));
  }
  return { full: full.size, partial: partial.size, index, avoidableTokens: Math.round(avoidable / 4), fullFiles: [...full].sort() };
}

/** Tokens weighted by price relative to base input (agent.json `weights`), so a total survives price changes. */
export function weighted(r, w) {
  return r.input * w.input + r.cacheWrite * w.cache_write + r.cacheRead * w.cache_read + r.output * w.output;
}

export const defaultWeights = { input: 1, cache_write: 1.25, cache_read: 0.1, output: 5 };

export function median(xs) {
  if (!xs.length) return 0;
  const s = [...xs].sort((a, b) => a - b), m = Math.floor(s.length / 2);
  return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2;
}

/** n choose k. */
function choose(n, k) {
  if (k < 0 || k > n) return 0;
  let r = 1;
  for (let i = 1; i <= k; i++) r = (r * (n - k + i)) / i;
  return r;
}

/**
 * pass^k: the chance that k trials in a row all pass, estimated from c passes
 * in n trials as C(c,k)/C(n,k). With k = n it is 1 only when every trial passed.
 */
export function passHatK(c, n, k = n) {
  return n === 0 || k > n ? 0 : choose(c, k) / choose(n, k);
}

/** 12345 → 12.3k. */
export function kilo(n) {
  return n >= 1e6 ? `${(n / 1e6).toFixed(2)}M` : n >= 1e3 ? `${(n / 1e3).toFixed(1)}k` : `${Math.round(n)}`;
}

export const usd = (v) => `$${v.toFixed(4)}`;
