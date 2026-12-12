---
type: research
title: Session start folder
description: Getting workspace context in sessions started in the product repo, zero footprint; five leads tried hands-on.
status: stable
stage: research
tags: [claude-code, adapter, sessions, footprint, hooks]
repos: []
stale_after: 2027-03-11
sources:
  - title: Hands-on probes with Claude Code 2.1.346 in print mode, 2026-12-11 (canary lines in throwaway repos, then TeensyPilot and the personal workspace)
    resource: ../../backlog/tasks
  - title: Brownfield slice on TeensyPilot (finding 1, the leak at footprint none)
    resource: brownfield-slice-teensypilot.md
  - title: Distribution, section 5 (adapters and the session context)
    resource: ../../docs/distribution.md
---

## Question

People start sessions in the product repo by habit. Can a session started there get the workspace context and the right skill config, with nothing committed to the product repo? Compared on footprint, setup cost, how reliably the context loads, and whether it carries over to other AI tools (TASK-13).

## Method

Two throwaway git repos, `ws` (a workspace, `CLAUDE.md` with the line `Canary: WS-ROOT-ALPHA`, plus `targets/prod/agents/domain.md` with `Canary: WS-TARGET-BRAVO`) and `prod` (a product repo, `CLAUDE.md` with `Canary: PROD-CHARLIE`). Each probe ran `claude -p --model haiku --tools ""` and asked for every `Canary:` line in its context. The winning setup was then run from TeensyPilot against the personal workspace.

> [!note] Trust gates CLAUDE.md, even in print mode
> In folders whose trust dialog was never accepted, `claude -p` loaded **no** project `CLAUDE.md` at all: every probe answered `NONE`. Trust is per folder in `~/.claude.json` and inherited by subfolders, so the probes were moved under an already trusted folder. Product repos people work in are trusted, so this does not change the result, but any benchmark or scripted check (TASK-28) must run in trusted folders.

## Findings

| # | Setup (start folder, extras) | Context that loaded | Footprint in product repo |
|---|---|---|---|
| A | `prod` | prod only | none |
| B | `ws`, `--add-dir prod` (today's approach) | ws only, **not** prod's `CLAUDE.md` | none |
| C | `prod`, `--add-dir ws` | prod only | none |
| D | C plus env `CLAUDE_CODE_ADDITIONAL_DIRECTORIES_CLAUDE_MD=1` | prod **and ws** | none |
| D2 | D, ws `CLAUDE.md` importing `@targets/prod/agents/domain.md` | prod and ws, **not** the import | none |
| D3 | `prod`, `permissions.additionalDirectories: [ws]` and the env var, both through `--settings` | prod only | none |
| D4 | D3 with the env var set in the shell | prod only | none |
| E | `prod`, `CLAUDE.local.md` (excluded) with a canary and `@/abs/ws/CLAUDE.md` | prod and the local canary, **not** the import | one excluded file |
| F | `prod`, a `SessionStart` hook printing a canary | prod and the hook text | none |
| G | TeensyPilot, the prototype hook below plus `additionalDirectories: [workspace]` | the workspace `CLAUDE.md` and repo doc; the agent named `targets/teensypilot/agents/` and `targets/teensypilot/openspec/changes/`, and read `domain.md` | none, `git status` clean |

Per lead:

1. **`CLAUDE.local.md` importing the workspace (E).** The local file loads, but imports from outside the project are held back until a one-time interactive approval per project (`hasClaudeMdExternalIncludesApproved` in `~/.claude.json`, false here). Print mode never shows that dialog, so the import was not seen loading. One excluded file per repo, per machine, plus a click.
2. **Loading `CLAUDE.md` from added directories (C, D, D3, D4).** It works with the `--add-dir` flag plus `CLAUDE_CODE_ADDITIONAL_DIRECTORIES_CLAUDE_MD=1` (D). It does **not** work for directories added through settings (`permissions.additionalDirectories`), even with the env var (D3, D4), so it cannot be set up once per machine: every session needs the flag. Imports inside the added `CLAUDE.md` did not resolve (D2), probably the same external-import approval as lead 1.
3. **A user-level `SessionStart` hook (F, G).** Its output reaches the session as context. The prototype maps the repo to its workspace by `origin` URL against each repo doc's `resource:` key, which is the same on every machine, and prints the workspace `CLAUDE.md` with a footprint note. Combined with `additionalDirectories` for file access, it gave the right answers from TeensyPilot with no change to TeensyPilot (G). Setup is once per machine; nothing per repo beyond registration, which already writes `resource:`. It also covers subfolders and worktrees, since they share `origin`.
4. **A wrapper command (D).** `factory session <repo>` could run `cd <repo> && CLAUDE_CODE_ADDITIONAL_DIRECTORIES_CLAUDE_MD=1 claude --add-dir <workspace>`. It works, but only when people remember the wrapper: it does not fix the habit of typing `claude` in the repo, which is what caused the leak.
5. **A guard instead.** A `PreToolUse` hook on `Write|Edit` that refuses paths like `openspec/`, `backlog/`, `CONTEXT.md`, `docs/adr/` and `agents/domain.md` stopped a `Write` in a test repo, and the agent reported the block rather than working around it. It does not see Bash redirects, so it is a backstop, not a fix: it stops the leak but gives the session no context.

Prototype hook used in G (POSIX shell; Claude Code adapter only):

```sh
#!/bin/sh
# Maps the session's repo to its factory workspace by origin URL and prints
# the workspace context. Workspaces on this machine: one path per line.
norm() { printf '%s\n' "$1" | sed -E 's#^[a-z+]+://##; s#^[^@/]+@##; s#:#/#; s#\.git$##; s#/$##' | tr 'A-Z' 'a-z'; }
top=$(git rev-parse --show-toplevel 2>/dev/null) || exit 0
url=$(git -C "$top" remote get-url origin 2>/dev/null) || exit 0
want=$(norm "$url")
list=${FACTORY_WORKSPACES_FILE:-${XDG_CONFIG_HOME:-$HOME/.config}/factory/workspaces}
[ -f "$list" ] || exit 0
while IFS= read -r ws; do
  [ -d "$ws/knowledge/repos" ] || continue
  for doc in "$ws"/knowledge/repos/*.md; do
    res=$(sed -n 's/^resource:[[:space:]]*//p' "$doc" | head -1)
    [ -n "$res" ] && [ "$(norm "$res")" = "$want" ] || continue
    fp=$(sed -n 's/^footprint:[[:space:]]*//p' "$doc" | head -1)
    echo "This repo is registered in the factory workspace $ws as $doc (footprint: $fp)."
    [ "$fp" = none ] && echo "At footprint none, write no factory files (specs, tasks, glossary, ADRs, skill config) in this repo: they go in the workspace. Only .git/info/exclude may change."
    echo "The workspace instructions follow; resolve their relative paths against $ws."
    echo; cat "$ws/CLAUDE.md"
    exit 0
  done
done < "$list"
```

Not tested:

> [!question] Guess
> All probes ran in print mode. An interactive session should behave the same, but that is the live check TASK-5 becomes. Claude Code documents `SessionStart` as firing on startup, resume, `/clear` and compaction, so the context should come back after a clear; not verified.

> [!question] Guess
> Other AI tools, from memory and unverified: Codex CLI and Gemini CLI read `AGENTS.md` / `GEMINI.md` up the folder tree from the start folder and from a user-level file, so the per-repo pointer would need either their hook support (if any) or a wrapper (lead 4). Each adapter answers this for its own tool; the mapping by `origin` URL and the machine list of workspaces carry over unchanged.

## Recommendation

Accepted as decision-5 (2026-12-11). Make the **user-level hook** the Claude Code adapter's way in, installed by the TASK-8 adapter step:

1. **`SessionStart` hook** as above: map the repo to its workspace by `origin` URL, print the workspace `CLAUDE.md`, the repo doc path and, at `none`, the no-factory-files rule.
2. **`permissions.additionalDirectories`** in user settings, one entry per workspace, so the session can read the workspace without prompts (it does not load `CLAUDE.md`, so the hook is still needed).
3. **`PreToolUse` guard** on `Write|Edit` for repos at `none`, as the backstop for when the hook is missing or ignored.
4. **A machine list of workspaces** (`~/.config/factory/workspaces`), written by `factory init` (TASK-19) and read by the hook. It holds paths only; repos are matched by URL, so nothing per repo is machine specific. This touches TASK-10.

**Repos nobody has registered, and the default workspace.** The first entry in the machine list is the default workspace (on most machines, the personal one). It is only the suggested place to register a repo, never a place where work lands automatically:

- In a repo nobody has registered, the hook and the guard do nothing, and Claude Code works as normal. A guard there would block a team's own `docs/adr/` or `CONTEXT.md`, which are not factory files in a repo the factory does not manage.
- When a person runs a factory skill in such a repo, `/factory` says the repo is not registered and suggests `factory register` at footprint `none` in the default workspace. The person chooses the workspace, because a team repo may belong in a team workspace.
- Until the repo is registered, factory skills write nothing, either in the product repo or in a workspace.
- `factory init <path>` adds a workspace to the machine list, and does only that when the folder is already a workspace (TASK-19). `factory register` suggests the default (TASK-20).

Starting in the workspace with `--add-dir` keeps working (the hook prints nothing when the start repo is not registered). Drop the wrapper and `CLAUDE.local.md` options: the first does not fix the habit, the second costs a file and an approval per repo.

Compared with today: footprint stays zero, setup moves from every session to once per machine, the context loads wherever the session starts, and the guard closes the leak from finding 1. The cost is a user-level hook that runs one `git` call at the start of every session on the machine.
