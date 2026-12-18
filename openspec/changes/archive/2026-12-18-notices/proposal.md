## Why

Some instructions hold for a while and then stop: "build for Linux only until TASK-41", "the v2 API is frozen until the migration lands". Today they live in chat, so each new session has to be told again, or in `CLAUDE.md`, where nothing marks them as temporary and they outlive the reason for them. The Linux-only rule is an example: it sits inside the factory CLI's Release bullet in this repo's `CLAUDE.md`, and nothing will take it out when TASK-41 closes. Decisions last and are not loaded at session start; agent memory is one person's and one agent's.

Idea and grilling: [knowledge/ideas/notices.md](../../../../knowledge/ideas/notices.md).

## What Changes

Decisions: none.

- **Notices.** A notice is a short, temporary instruction loaded into every session until it is switched off or its end condition is met. Each one is an OKF doc in `knowledge/notices/` with `type: notice`. Its body is the instruction. `status` is `active` or `inactive`. Optional keys: `until:` (a task ID, ended when the task is Done; or `change:<name>`, ended when the change is archived), `expires:` (a date), `repos:` (only sessions in these repos; empty means all). A notice whose end condition is met is inactive, whatever its file says. Inactive is the only other status; the reason (switched off, task done, change archived, expired) is shown beside it.
- **`factory notices`** prints the active notices for the current session, under a header saying they take precedence over workspace and repo instructions while active, and that an agent hearing the owner repeat a temporary rule proposes a notice and writes it only after a yes. `list --all` shows every notice with its status and reason. `add`, `activate`, `deactivate` and `rm` manage them; `activate` refuses a notice whose end condition is met. Hand edits stay valid.
- **Sessions load them.** A Claude Code `SessionStart` hook of its own (Claude Code cuts each hook's output at 10,000 characters, and the workspace context takes most of that) prints the active notices in sessions in a registered repo and, newly, in sessions started inside a listed workspace. It never prints inactive notices. `factory next` does not print them. No skill: the header line and `factory notices add --help` are enough.
- **Index checks them.** `factory index` fails on an `until:` that names no task or change, and the notice stays active meanwhile. It warns, without failing, on a notice body over 300 characters, on more than 10 active notices, and on inactive notices (safe to delete). It never deletes one. Notices are left out of the uncited-docs review: nothing is meant to cite them.
- **Links and view.** `factory links` treats `until:` as a link between the notice and its task or change. `factory view` shows notices with their status and reason, and activates or deactivates them through `factory notices`.
- **Docs.** `GLOSSARY.md` (*Notice*, added at grilling), `docs/conventions.md` (registry: the `notice` type, `until`, `expires`, notice statuses; `repos` allowed on notices; §5.1 links), `docs/user-guide.md`, `docs/distribution.md` §5 (the hook's output).

The thresholds (300 characters, 10 active) hold up: ten full notices and the header are about 3,600 characters, roughly 900 tokens (at 4 characters a token), under 4% of the 25,100 tokens a session in this workspace starts with (Claude Code 2.1.352, 2026-12-18), and well inside the 10,000 characters one hook may print.

A session started in the workspace prints every active notice, including those narrowed with `repos:`, each labelled with its repos, because workspace sessions work on any of the workspace's repos (owner, 2026-12-18).

## Capabilities

### New Capabilities

- `notices`: the notice doc, its effective status, the `factory notices` command, and the session-start hook's output.

### Modified Capabilities

- `index`: validates notices (broken `until:` fails) and warns on long, too many, and inactive notices; leaves notices out of the uncited-docs review.
- `links`: `until:` is a link.
- `view`: shows notices with status and reason, and activates or deactivates them through `factory notices`.

## Impact

- Code: a new `NoticesCommand.cs` (and a `Notices` reader shared by the command, the hook, index and the work graph) in `Factory.Cli`, added to `Program.cs` and its `Usage`; `HookCommand.cs` (`SessionStart` also runs in a listed workspace, and prints notices); the registry and doc check (`groma:registry`, `groma:doccheck`); `groma:indexcommand` and `groma:linkreview` (uncited exemption); `groma:workgraph` and `groma:workloader` (the `until:` link); the view (`groma:viewmodel`, `groma:updates`). Run `tools/factory/factory map .` after adding files.
- Templates and docs: the docs listed above. This repo's `CLAUDE.md` loses the Linux-only clause once the first notice replaces it, which needs a release that holds this change, since the hook runs from the installed release.
- Testing: end-to-end tests on fixture workspaces. Effective status for each end condition (task Done, change archived, date passed, none); the hook's output in a registered repo, in the workspace, and in an unregistered repo (nothing), with `repos:` narrowing; `activate` refusing; index failing on a broken `until:` and warning at the thresholds; `links` showing the `until:` link both ways.
- Out of scope: filtering notices by kind of work; agents writing notices without the owner's yes; deleting inactive notices automatically; adapters for other agents (they can call `factory notices`).
