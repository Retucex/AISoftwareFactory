---
type: research
title: Factory CLI language
description: Should tools/factory move off POSIX shell, and to what? C# against TypeScript, Go and Python, with a spike.
status: stable
stage: research
tags: [factory-cli, distribution, testing, csharp, typescript]
repos: []
stale_after: 2027-06-11
sources:
  - title: tools/factory (factory, index.awk, test.sh, test-index.sh) and its git history, 2026-12-11
    resource: ../../tools/factory
  - title: Native AOT deployment overview (Microsoft Learn)
    resource: https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/
  - title: Cross-compilation with native AOT (Microsoft Learn)
    resource: https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/cross-compile
  - title: File-based apps (Microsoft Learn)
    resource: https://learn.microsoft.com/en-us/dotnet/core/sdk/file-based-apps
  - title: Node.js TypeScript modules (type stripping)
    resource: https://nodejs.org/api/typescript.html
  - title: Node.js single executable applications
    resource: https://nodejs.org/api/single-executable-applications.html
---

## Question

`tools/factory` is about 910 lines today: the `factory` script (591), `index.awk` (144) and two shell tests (176). `register`, `footprint`, `upgrade` and the adapter install steps are still to come. Should it move off shell before it grows, and to what? The owner favors C#, so C# is the lead candidate, tested fairly against Go, Python and TypeScript on Node. This is TASK-33.

> [!note] It is POSIX `sh`, not bash
> The script starts with `#!/bin/sh` and avoids bashisms on purpose (see [distribution.md](../../docs/distribution.md)). The task says "bash"; everything below applies to it either way.

## Findings

### 1. Where shell costs us today

These problems come from the current code. The first three are live bugs that the spike or a quick check turned up.

| # | Problem | Where | Effect |
|---|---|---|---|
| 1 | **An empty doc is skipped without a word.** awk never sees `FNR == 1` for an empty file, so `finish()` never runs for it. | `index.awk` | `factory index --check` passes with an empty `.md` in `knowledge/`. Both ports report `no frontmatter`. |
| 2 | **The 120-character limit depends on the locale.** awk's `length()` counts bytes under `LC_ALL=C` and in mawk, and characters in gawk under UTF-8. | `index.awk` | A 70-character description with accents fails under `LC_ALL=C` and passes under `C.UTF-8` (checked). |
| 3 | **Template values go into `sed` unescaped.** | `render`, `cmd_init` | `factory init --name 'R&D'` writes `R{{name}}D`, and a name with `\|` makes `sed` fail (checked). The default name comes from the folder name, so a folder called `R&D` hits it too. |
| 4 | Two YAML-subset parsers written in awk, plus a third for frontmatter. | `yml_get`, `yml_items`, `index.awk` | The lockfile's own header limits its shape "because tools/factory reads it". Every new field means editing awk. |
| 5 | Reading JSON is handed to inline `node -e` scripts. | `installed_version`, `doctor_stores` | Already depends on Node, but through strings of JavaScript inside shell quoting. |
| 6 | Records travel as tab-separated lines through heredocs and `IFS=$tab read`, with `-` for a missing field. | install, doctor | A value with a tab, or one that is `-`, is misread. Hard to extend. |
| 7 | `usage` prints the script's own comment by line number (`sed -n '3,14s…'`). | `usage` | The numbers changed three times in history (3,10 → 3,12 → 3,14) as commands were added. |
| 8 | Error handling is `\|\| die` on every line, and `set -e` is not used. | everywhere | A missed `\|\|` keeps going after a failure. Review has to check every line. |
| 9 | No unit tests. Both test files grep CLI output, and `test.sh` needs the network. | tests | Parser rules can only be tested through whole workspaces. |
| 10 | No native Windows. | everywhere | Needs Git Bash or WSL. macOS awk and sed differ from GNU in ways CI on Linux does not catch. |

> [!question] Guess
> macOS's stock awk (BWK awk) is assumed to count bytes like mawk does, which would make problem 2 hit every Mac user. Not checked on a Mac.

### 2. The spike: `factory index` ported twice

`index` was ported to C# (.NET 11) and to TypeScript run by Node 26. It is the command with the most logic: a frontmatter parser, rule checks, sorting and rendering. Each port is one file of about 200 lines, against 144 lines of awk plus 70 lines of shell. Both ports pass all 31 checks of the unchanged `test-index.sh` (driven through a two-line wrapper), and they agree with the shell version on this repo. They differ on purpose only on problems 1 and 2, which they fix. Each took one try; the only snag was .NET treating dot-files as hidden and skipping them by default (`EnumerationOptions.AttributesToSkip`), found by reading, not by a failing test.

Measured on this machine (Linux x86-64, CachyOS), as the mean of 50 runs of `index --check` on this repo (8 docs), two rounds that agreed within 0.3 ms:

| Implementation | Per call | Ships as | Size | Prerequisite on the user's machine |
|---|---|---|---|---|
| Shell + awk (today) | 11.8 ms | the script | 30 KB | sh, awk, sed, find (plus Node, npm, git for the rest) |
| **C# native AOT** | **1.8 ms** | one native binary per OS and CPU | 2.1 MB | none |
| C# framework-dependent | 22 ms | dll + small launcher | 70 KB | .NET 11 runtime (new) |
| C# self-contained single file, trimmed | 114 ms | one binary per OS and CPU | 13.9 MB | none |
| C# file-based app (`dotnet run index.cs`) | 41 ms (first run 780 ms) | the `.cs` file | 10 KB | .NET SDK (new; 541 MB here) |
| **TypeScript on Node**, compile cache on | **20 ms** | the `.ts` file | 10 KB | Node (already required) |
| TypeScript on Node, no compile cache | 44 ms | the `.ts` file | 10 KB | Node |
| Same code stripped to `.mjs` | 20 ms | the `.mjs` file | 10 KB | Node |
| (bare `node -e 0`, for reference) | 17 ms | | | |

Install steps for each, as the spike ran them:

- **C# AOT:** `dotnet publish -c Release -r linux-x64 -p:PublishAot=true` (3 s here, warm cache, clang already installed). Native AOT "does not support cross-OS compilation", so each OS needs its own build machine: CI runners for Linux, macOS and Windows, times x64 and arm64. A Linux build "is only going to work on same or newer Linux version", so it has to be built on an old distro. The binaries then need hosting (for example GitHub release assets) and a sha256 per platform in the lockfile. `factory install` has to download the right one before anything else can run.
- **TypeScript on Node:** none. A `factory` sh shim (and a `factory.cmd` on Windows) checks the Node version, then runs `node --enable-source-maps …/factory.ts "$@"`. `NODE_COMPILE_CACHE` under the release folder removes the type-stripping cost. Type stripping is on by default from Node 22.18 and stable from 24.12. The lockfile's minimum is 22.20, so it is covered, though not yet marked stable on 22.x. It works only outside `node_modules`, and the release copy lives in `<release>/toolkit/`, which is fine.

> [!note] What the numbers mean
> An agent calls `factory` a handful of times per task, not hundreds. The difference between 2 ms and 20 ms is lost next to one model turn. 114 ms (single file) and 780 ms (first file-based run) would be noticeable in hooks.

The spike's code is outside the repo, in the session scratchpad. It is a reference for the port, not something to keep.

### 3. Candidates

| | C# (native AOT) | TypeScript on Node | Go | Python |
|---|---|---|---|---|
| New user prerequisite | none | none (Node already required for Backlog.md and OpenSpec) | none | Python 3 (not on stock Windows; macOS asks to install developer tools) |
| Per call | ~2 ms | ~20 ms | ~2 ms (prior knowledge, not measured: Go is not installed here) | ~20–30 ms (prior knowledge) |
| Build for release | per OS in CI, needs a C toolchain on each | none | one machine cross-compiles to every OS | none |
| Release artifacts | 6 binaries of ~2 MB, hosted, hashed in the lockfile | text files in the checkout | 6 binaries of ~2–5 MB, hosted | text files |
| Runs from a fresh checkout | no, needs a download or the SDK first | yes | no, needs a download or the toolchain | yes, if Python is there |
| JSON and YAML | built in (`System.Text.Json`); YAML needs a package or the flat parser | JSON built in; YAML needs a package or the flat parser | JSON built in; YAML needs a package | JSON built in; YAML needs PyYAML |
| Tests | xUnit, plus a helper that runs the CLI as a process | `node --test` (built in, no dependencies) | `go test` (built in) | `unittest` (built in) |
| Contributor tooling | .NET SDK (~0.5 GB), `dotnet build` 1–2 s | Node; `tsc --noEmit` for type checks (a dev dependency) | Go toolchain (~0.25 GB) | none |
| Owner preference | yes | | | |

Python is out: it is the only one that adds a prerequisite for every user. Go has C#'s strengths without its cross-compile cost, but nobody here prefers it, and it brings the same need to host binaries. The real choice is between **C# AOT** and **TypeScript on Node**.

### 4. Install cost, release folder, lockfile and doctor

- **TypeScript:** nothing new to install or hash. The `.ts` files are in the toolkit copy that `install` already makes in `<release>/toolkit/`. `doctor` already checks Node's version. The lockfile is unchanged, and its parser can become a real YAML parse, with or without a pinned package.
- **C# AOT:** the lockfile gains a `factory:` entry with a version and a sha256 for each platform. `install` becomes two stages: a shell or PowerShell bootstrap downloads and checks the binary, and then the binary does the rest. `doctor` checks the binary's hash. The toolkit can no longer be used straight from a checkout without the SDK, which changes the "install from a checkout" story in [user-guide.md](../../docs/user-guide.md).

### 5. Stack agnosticism

The factory's own language is internal to the toolkit. Neither choice reaches a product repo or a teammate who has not opted in: the CLI lives in the per-user release folder, and nothing it writes into a workspace names its language. C# framework-dependent and file-based builds would break this in spirit, because they add the .NET runtime or SDK to every user's machine. That is why only AOT is a fair C# option. TypeScript adds nothing that Backlog.md and OpenSpec do not already need. If both ever drop Node, the factory would keep Node as a prerequisite on its own. That is a real but distant risk.

### 6. Tests

- **Unit tests** for the parsers and rules: the 18 bad-doc cases of `test-index.sh` become table-driven tests that pass text in and check the errors, with no files written. C#: xUnit `[Theory]`. TypeScript: `node --test` with a loop over cases.
- **End-to-end tests** keep driving the real CLI. Each test makes a temporary `HOME` and workspace, runs the built entry point as a child process, and checks exit code, output and files, exactly as `test.sh` does now. The network-bound install test stays separate and opt-in, as today.
- Until each command is ported, the existing shell tests keep running against the `factory` entry point, so they check the port too. The spike shows they can run unchanged.

### 7. Agent ergonomics

Agents read and write both C# and TypeScript well. The differences are in the loop:

- **TypeScript:** edit and run, no build. Type errors show up only from `tsc --noEmit`, so it belongs in the test command. Mistakes like a missing `await` or an untyped `JSON.parse` get through without strict settings.
- **C#:** the compiler catches more, and its errors are precise. Each change costs a `dotnet build` (1–2 s incremental), or a 3 s or longer AOT publish to test the real artifact. AOT also brings trimming warnings, which agents tend to handle poorly (reflection-based JSON needs source generators).
- **Shell today:** the hardest for agents to get right. Quoting, `IFS`, sed escaping and awk dialects are where problems 1 to 8 came from, and review cannot see them without running every path.

### 8. Migration

Port one command at a time behind the same `factory` entry point. Do not switch everything at once.

1. Turn `tools/factory/factory` into a thin dispatcher. A ported command goes to the new code, and an unported one still runs in shell. The two-line wrapper in the spike is already this.
2. Port `index` first (the spike is the reference), then `doctor`, `install`, `init` and `env`. New commands (`register`, `footprint`, `upgrade`) are written in the new language from the start.
3. When the last command is ported, delete the shell bodies and `index.awk`, and keep only the shim.

What stays shell: the entry shim itself, and the `eval "$(factory env)"` pattern in the user's shell. `env` can be written in the new language. It only prints lines, and it gains `--shell pwsh` for Windows. With C# AOT, the bootstrap that downloads the binary also stays shell (plus PowerShell for Windows).

## Recommendation

**Move off shell, command by command, to TypeScript on Node.** C# AOT is a close second, and the better pick if per-call speed or a strict compiler outweighs release machinery.

Why TypeScript wins here:

- It adds nothing to install. Node is already a prerequisite, and the factory already shells out to Node for JSON.
- No build step and no per-OS binaries. The toolkit still runs from a checkout, and the release folder and lockfile stay as they are.
- It runs on Windows natively, behind a `.cmd` shim.
- 20 ms per call is within 10 ms of today's shell and does not matter at agent call rates.

What C# AOT would cost to win: a CI pipeline on three operating systems, hosted binaries with hashes in the lockfile, a two-stage install, and a .NET SDK for anyone working on the toolkit. In return it gives 2 ms calls, a stricter compiler, and independence from Node if Backlog.md and OpenSpec ever drop it. If the owner still prefers C#, do it AOT only. The framework-dependent, single-file and file-based forms each add a runtime or are slow, as measured above.

Staying on shell is the wrong call. Three live bugs in 910 lines, all in parsing and escaping, is the pattern that gets worse as `register`, `footprint` and `upgrade` land.

> [!note] Decided
> The owner chose C# native AOT, command by command: [decision-6](../../backlog/decisions/decision-6%20-%20The-factory-CLI-moves-from-shell-to-C-native-AOT-command-by-command.md). The build tasks are TASK-35 to TASK-40.
