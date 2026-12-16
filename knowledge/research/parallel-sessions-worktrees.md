---
type: research
title: Parallel sessions in git worktrees
description: Running parallel agent sessions on one repo in git worktrees, and keeping the board consistent; sources and a try.
status: stable
stage: research
tags: [git, worktrees, sessions, backlog-md, claude-code, parallel]
repos: []
stale_after: 2027-03-14
sources:
  - title: git-worktree manual (git 2.56.1)
    resource: https://git-scm.com/docs/git-worktree
  - title: Claude Code docs, worktrees (claude --worktree, .worktreeinclude, subagent isolation, what worktrees share)
    resource: https://code.claude.com/docs/en/worktrees
  - title: Claude Code docs, hooks (WorktreeCreate, WorktreeRemove)
    resource: https://code.claude.com/docs/en/hooks
  - title: Claude Code docs, memory (auto memory per repository)
    resource: https://code.claude.com/docs/en/memory
  - title: Backlog.md CLI instructions, branch visibility and concurrent edits
    resource: https://github.com/MrLesk/Backlog.md/blob/main/CLI-INSTRUCTIONS.md#branch-visibility-and-concurrent-edits
  - title: Backlog.md advanced config (checkActiveBranches, remoteOperations, autoCommit)
    resource: https://github.com/MrLesk/Backlog.md/blob/main/ADVANCED-CONFIG.md
  - title: Session start folder (the SessionStart hook that maps a repo to its workspace)
    resource: session-start-folder.md
  - title: Hands-on try, 2026-12-14, Backlog.md 1.57.4, Claude Code 2.1.347, git 2.56.1 (TASK-31)
    resource: ../../backlog/tasks
---

## Question

Should git worktrees be how the factory runs several agent sessions in parallel on one repo, one task per worktree, without the sessions clobbering each other's files? If so, how do board updates stay consistent? (TASK-31)

## Method

- **Sources:** the git, Claude Code and Backlog.md docs listed above.
- **Board test:** a throwaway repo with a bare `origin`, a Backlog.md board in its default config (`check_active_branches: true`, `remote_operations: true`, `auto_commit: false`) and two worktrees, `wa` and `wb`, each on its own branch. Tasks were created and their status changed in each worktree, with and without commits, and the result was read from every checkout.
- **Two parallel sessions:** two `claude -p --model haiku` sessions ran at once. Session A ran in the `wa` worktree; session B made its own with `claude -w sessb`. Each wrote a file, marked a task Done and committed.
- **Context loading:** two detached worktrees of this repo, one inside it (`.claude/worktrees/`) and one beside it, were asked to quote rule 9 of `CLAUDE.md`. Both were removed afterwards.

## Findings

### Isolation: what is shared and what collides

Per the git-worktree manual, every worktree of a repo shares one object store, all branches and tags, `refs/stash`, the repo config (unless `extensions.worktreeConfig` is on) and the hooks. Each worktree has its own working files, index and `HEAD`, plus `refs/bisect` and `refs/worktree`. Git refuses to check out one branch in two worktrees, so one-task-one-branch is enforced for free.

The two sessions ran side by side (9 s together) with no clobbering: each edited and committed only in its own tree.

These things still collide, because worktrees only separate the files:

| Shared resource | Collision seen or expected |
|---|---|
| Ports | `backlog browser` (default 6420), dev servers and test databases. Two worktrees running the same service on the same port clash. |
| Build outputs | These are per worktree, so there is no clash, but each worktree builds from scratch. Here that is 12 MB for `.build`, plus 245 MB of `bin`/`obj` for the factory CLI. |
| User-level caches | NuGet, npm and others are shared and safe for reads. Parallel installs can contend for locks. |
| `git` itself | Commits from two worktrees at once are safe (each worktree has its own index). Claude Code's docs note that `git commit` from a subfolder of a worktree can hit an `index.lock` error under its sandbox. |
| A dirty tree | Session A's `git add -A` swept in leftover edits from earlier steps in that worktree. A worktree reused for a second task carries its debris along. |

### Shared state: the board

This is the real problem. Backlog.md has cross-branch support, but it is only partial:

- **IDs stay unique.** Tasks created in `wa` and `wb` got distinct IDs, including two creates started at the same instant while uncommitted. `backlog doctor` found no duplicates.
- **`backlog board` merges committed state from all worktrees.** It showed tasks created in other worktrees and the latest status of a task changed in another worktree.
- **`task list`, `task list --json` and `task view` read only the local checkout.** In `main`, a task marked Done and committed in `wb` still read To Do, and tasks created in `wa` were missing. `factory next`, `factory links` and `factory view` read the JSON commands, so in a worktree they see a different board from `backlog board`.
- **Uncommitted edits in another worktree were not seen,** not even by `backlog board`. The Backlog.md docs say they are ("including uncommitted and new files"); version 1.57.4 did not show them.
- **Status edits on task branches conflict when merged.** `wa` set TASK-1 In Progress and `wb` set it Done. Merging both into `main` gave a content conflict in the task file. Every session moves its own task through In Progress and Done, so with one branch per task the board conflicts would be routine.
- **A fresh `claude -w` worktree starts from `origin`'s default branch** (`worktree.baseRef: fresh`). Session B could not find TASK-4, which existed only on a local branch. Board changes that are not yet pushed are invisible to a new worktree.

**What works:** `BACKLOG_CWD`. Run from inside `wa` with `BACKLOG_CWD` set to the main checkout, `backlog task edit` and `backlog task create` wrote to the main checkout's files and left `wa` clean. The new ID was still unique, and `task list` showed the one true board. `git worktree list --porcelain` gives the main checkout's path on its first line, so a tool can set this without asking.

**Workspace mode.** There the board lives in the workspace repo, so worktrees of a product repo never hold it. Sessions in several product worktrees all edit the one workspace checkout. That is the same "one owner" model, and it already holds. Edits to different task files do not conflict; two sessions committing in the workspace at the same moment can still race on its index lock.

> [!question] Guess
> OpenSpec changes are part of the work, so it is right for them to travel on the task branch and be archived after the merge. Two parallel changes touching the same spec would conflict at archive time, as any two branches editing one file would. This was not tested.

### Session start, instructions and memory

- **The workspace hook still maps.** In a worktree, `git rev-parse --show-toplevel` gives the worktree's path and `git remote get-url origin` gives the shared URL. The [session-start-folder](session-start-folder.md) hook matches on `origin`, so it finds the workspace from any worktree, unchanged.
- **`CLAUDE.md` loads in a worktree** both inside the repo and beside it (rule 9 was quoted in both). In print mode the worktree beside the repo loaded it even though that folder was never trusted. That contradicts the trust gate seen with 2.1.346 in [session-start-folder](session-start-folder.md). Claude Code's docs now say `-p` skips the trust check.
- **Settings:** the tracked `.claude/settings.json` comes from the worktree's own branch. "Don't ask again" approvals are saved in the main checkout's `settings.local.json` and apply to every worktree. Untracked skills, agents and commands load from the main checkout when the worktree has none (Claude Code docs).
- **Memory:** auto memory is per repository and shared by all of its worktrees (Claude Code docs). Transcripts are per path: each worktree got its own `~/.claude/projects/` folder. A gitignored `CLAUDE.local.md` exists only in the worktree that has it.

> [!question] Guess
> In the scratch repo, neither session reported the canary in its `CLAUDE.md`, while the same check on this repo worked. Most likely the model missed it: the scratch file was one bare line, and it was the smallest model. This was not chased further.

### Tooling

Claude Code (adapter-specific):

- `claude -w <name>` creates `<repo>/.claude/worktrees/<name>` on a new branch `worktree-<name>`, by default based on `origin`'s default branch (`worktree.baseRef: head` bases it on local `HEAD`). The worktree is locked while in use.
- On exit, an unchanged worktree is removed. A named worktree, or one with changes, gets a prompt first. Print-mode runs never clean up, so `git worktree remove` is manual.
- Gitignored files such as `.env` are copied only if they are listed in `.worktreeinclude`.
- Subagents can declare `isolation: worktree`. `WorktreeCreate` and `WorktreeRemove` hooks replace the git logic, for other version-control tools or for custom setup such as installing dependencies.
- `.claude/worktrees/` is not ignored by default. In this repo it showed up as `?? .claude/`.

Other tools:

> [!question] Guess
> From memory, unverified: Codex and Cursor have their own parallel or background agents, which use worktrees or cloud sandboxes. Plain `git worktree add` works with any tool, so the factory should rely only on git and treat each tool's worktree flag as an adapter convenience.

### Cost

- **Creating a worktree:** 12 ms and 1.4 MB for this repo's checkout. The object store is shared.
- **Environment setup:** this is the real cost, paid in every new worktree. Dependencies are reinstalled; here, the factory CLI is rebuilt (`dotnet publish`, then about 260 MB of build outputs). The installed release that `factory env` points to is per user, so `backlog` and `openspec` work in a worktree with no setup.
- **Tokens:** each session has its own context, so the cost grows with the number of sessions.

> [!question] Guess
> Parallel sessions on one repo start with the same prompt prefix (system prompt, `CLAUDE.md`), so they may share prompt-cache hits within the cache window. Each session's own history is still its own cost. This was not measured; the reference-task bench ([benchmarks.md](../../docs/benchmarks.md)) could, by running trials side by side.

### Lifecycle

1. **Create:** for example one worktree per task, named after the task ID (`claude -w task-31`, or `git worktree add ../<repo>-task-31 -b task-31`). Base it on fresh `main`.
2. **Set up:** install dependencies; copy gitignored config through `.worktreeinclude` (Claude Code) or a setup step.
3. **Work:** commit on the task branch. Board edits made there travel with the branch and can conflict at merge, unless they are sent to one checkout (`BACKLOG_CWD`, see the recommendation).
4. **Merge back:** in product repos, through a PR as [workflow.md](../../docs/workflow.md) §7 says (the branch-per-task habit already fits). In this repo, rule 9 means committing to `main`, so a worktree branch is rebased onto `main` and fast-forwarded, then pushed.
5. **Clean up:** `git worktree remove` and delete the branch once it is merged. `git worktree prune` clears worktrees deleted by hand.

### Alternatives

| Option | Isolation | Board | Cost | Fits |
|---|---|---|---|---|
| Worktrees | Files, index, `HEAD` | Per branch; one board if `BACKLOG_CWD` is set | Low disk; per-worktree setup | Parallel tasks on one machine |
| Separate clones | Everything in git | Syncs only after a push and a fetch; ID collisions are possible (Backlog.md docs) | Full clone each | Different machines or people |
| Containers or cloud sessions | Files, ports, dependencies | As clones | Heaviest | Services that must not share ports |
| One session with subagents | None for files, unless `isolation: worktree` | One board, one owner | Lowest; the context grows | Narrow, short side tasks |

## Recommendation

**Support worktrees, do not prescribe them.** Worktrees isolate files cheaply, and every tool can use them through plain git. But how a team splits parallel work (worktrees, branches, clones, or none) is its own choice, and the factory adapts to it rather than imposing one (README principle 7). So the factory works correctly when someone uses worktrees, branches or clones, and asks nothing of anyone who does not.

1. **Observe, at any footprint.** `factory view` shows tasks from the main checkout, from each worktree (uncommitted edits included) and from each local or already-fetched branch, wherever the board lives: the product repo at `full`, the workspace repo at `none` and `specs`. A task's state elsewhere shows as a badge next to its state on main; a task that exists only on a branch is listed and marked. A branch or worktree whose name holds a task ID is shown against that task, but nothing depends on a naming rule. The view reloads on its own. It never fetches by itself.
2. **Leave `continue` alone.** `factory next` keeps reading only the local board. It stays cheap and does not change behaviour because worktrees exist.
3. **Document, not enforce.** A short section in [workflow.md](../../docs/workflow.md) names what collides (ports, dependency installs, `backlog browser` on 6420, board edits on branches conflicting at merge), offers `BACKLOG_CWD` as an opt-in way to send a worktree's board edits to one checkout, and names `claude -w` as one Claude Code way to make a worktree (ignore `.claude/worktrees/`).
4. **In this repo,** the dispatcher falls back to the installed release's binary when a worktree has no build, so ported commands work in a fresh worktree.

Not adopted: a worktree-per-task rule, a naming convention, routing board edits by default, and `factory next` treating a task's worktree as a claim on it. These were considered with the owner on 2026-12-14 and dropped because they impose a way of working.

> [!question] Guess
> Reading task files from other branches and worktrees means parsing Backlog.md's file format directly (as `factory next` already does in `Backlog/Board.cs`), not only its JSON commands. A format change upstream would then break the view's cross-branch part first.
