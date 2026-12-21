## Why

`factory next` reads only the workspace's own board and stores. A repo at footprint `full` keeps its board in the repo, so its tasks never show, and neither do the changes of repos at `specs` and `full`. Run inside a registered repo it fails (`no factory.yml here or above`), although the workspace instructions loaded there say to resume with it. New products are created at `full`, so each one widens the gap ([the idea](../../../knowledge/ideas/start-anywhere.md), settled with the owner on 2026-12-21).

## What Changes

Decisions: none.

- **One list in the workspace.** `next` merges the workspace's board with the board of each registered repo at `full`: work in progress first, then ready tasks by priority. Priorities set in different repos are ranked against each other; that cost is accepted, since one list gives one answer.
- **Repo names beside IDs.** Task IDs can collide between boards, so an item from a repo's own board or store carries the repo's name. Dependencies and change labels are matched within the board they are on.
- **Changes from the repos.** Changes to archive and changes with no slices also come from the checkouts of repos at `specs` and `full`. At `specs` their slices are on the workspace's board, at `full` on the repo's. The commands printed for a finished change work for the store it is in.
- **One limit, with counts.** `--limit` caps the ready tasks in total, and a ready count per repo shows what is hidden.
- **Folders at the end.** When a repo's board is shown, `next` ends with one line per board, giving its folder, in place of a full command on each task.
- **Skipped repos are named.** A repo with no checkout recorded, or a board that cannot be read, is reported and leaves the exit code at 0, as in `factory index`.
- **Works in a registered repo.** With no `factory.yml` at or above the folder, `next` finds the workspace by the repo's `origin` URL, as the session hook does, and shows that repo's work only. `--workspace` still gives the whole workspace.
- **Works outside any repo.** It uses the default workspace and says so. This only reads, so decision-5 holds: work never lands there automatically.
- **Docs and skill.** The `/factory` skill stops sending agents to `backlog task list` at `full`; conventions §5.2 names the repos' boards and stores among the files `next` reads; the user guide says what `next` shows in each place.

## Capabilities

### New Capabilities

### Modified Capabilities

- `next`: covers every registered repo from the workspace, one repo from inside it, and the default workspace from outside any repo.

## Impact

- Code: `groma:nextcommand`, `groma:board`, and the repo and checkout lookup `factory index` and the hooks already use.
- Docs: `docs/user-guide.md`, `docs/conventions.md` §5.2, `skills/factory/SKILL.md`, and the resume rule in `templates/workspace/CLAUDE.md` if its wording no longer fits.
- Compatibility: in a workspace with no repo at `specs` or `full`, the output stays as it is.
- Speed: `next` took about 24 ms on a board of 189 tasks (2026-12-21); each further board adds a read of that kind, and each checkout a git call. The `speed` workflow keeps timing it.
- Testing: end to end through the command, in `NextTests`, on a workspace with real git checkouts at `none`, `specs` and `full`, as `IndexFullRepoTests` does.
- Out of scope: merging several workspaces into one list; tasks on other branches and worktrees, which `factory view` shows; the pointer at session start, which is [an idea of its own](../../../knowledge/ideas/session-pointer.md).
