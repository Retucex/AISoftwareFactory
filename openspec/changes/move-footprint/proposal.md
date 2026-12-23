## Why

A repo's footprint is chosen when it is registered, and changing it is about fifteen hand steps that need knowledge of how `factory register` is built ([the hand move of TeensyPilot](../../../knowledge/research/onboarding-slice-teensypilot.md)). A team that opts in later has no supported way up, and a person who wants the factory's files out of a repo has no way down. The owner wants product repos free of factory files ([the idea](../../../knowledge/ideas/move-footprint.md), settled with the owner on 2026-12-22).

## What Changes

Decisions: none.

- **`factory footprint <repo> <none|specs|full>`** moves a registered repo between any two footprints. A command does it because the steps are exact. Each move only takes files into the repo or only takes them out. The move to `none` is built first.
- **The product repo gets a branch, not a commit.** The command fetches, starts a branch from the remote's default branch in the recorded checkout, and leaves the edits there for a person to review, commit and open as a pull request. History is never rewritten.
- **Files leaving take effect at once,** so the pull request only removes leftovers. **Files entering take effect after the merge:** the workspace stays in charge until the command is run again. What was moved, and the old and new numbers, are kept in the workspace's `.factory/` in between.
- **Only open tasks move,** recreated with `backlog task create` under the new board's own prefix, with references and documentation paths that hold in the new place. Copying task files was ruled out: conventions §5.2 allows no write to a tool's files. Recreating finished tasks was too: their dates would be lost. Accepted cost: after a move out of `full`, finished tasks show only in git history.
- **All decisions move.** The originals on a workspace's board, tasks and decisions, are archived through Backlog.md, which keeps their numbers reserved. A repo's own board goes as a whole.
- **Numbers are updated in what moves and in the workspace's docs,** and nowhere else.
- **The skills' config is rendered again** with the code `register` and `refresh` use, from the templates of the toolkit version the workspace is on. So the command refuses a workspace on another version, as `refresh` does.
- **`/factory-footprint`** asks for the team's agreement, in both directions, then runs the command.

Agreed with the owner when the change was sliced (2026-12-22):

- The command leaves its edits in the workspace uncommitted, to review like the branch.
- A task that also has another repo's label stays on the workspace's board, and is named.
- When the workspace's copies changed before a move into the repo is finished, the person carries the changes over, then confirms (or passes `--yes`) to finish.
- Giving the repo's present footprint drops a move that was prepared and not finished.

## Capabilities

### New Capabilities

- `footprint-move`: moving a registered repo's factory files between footprints.

### Modified Capabilities

- `factory-skills`: the skill `/factory-footprint`.
- `index`: the decision checks read an archived change's old decision numbers by what they are now, and skip `change:` and `spec:` entries of decisions of a repo at `specs`. An archived decision still counts as one, and tasks left on the workspace's board of a repo at `full` are skipped by the label check, as at `specs`. Without this, `factory index --check` fails after a move out of or to `full`.

## Impact

- Code: a new command, reusing `groma:registercommand`, `groma:refreshcommand`, `groma:gromamap`, `groma:elsewhere` (tasks in progress elsewhere), `groma:repos` and `groma:machine`.
- Docs: `docs/conventions.md` §2.3 and §5.2 (what the command reads), `docs/workflow.md` §8 and §9, `docs/user-guide.md` §3 and its table of planned steps, `README.md`, and a new `skills/factory-footprint/`.
- Order: needs `--no-map` and the key `map: none` from [easier-registration](../archive/2026-12-23-easier-registration/proposal.md) (TASK-199).
- TASK-81, which asked for a skill only, becomes the slice for `/factory-footprint`.
- Testing: end to end through the command, with real git repos that have a remote, a second worktree, open and finished tasks, decisions and an open change. Each move is followed by `factory doctor` and `factory index --check`.
- First use: TeensyPilot moves from `full` to `none` as soon as that direction works, before the moves into a repo are built. `personal-factory` runs `factory refresh` first, and the owner reviews and merges the pull request.
- Out of scope: moving a repo to another workspace; writing specs for existing code when a repo moves up ([brownfield-spec-backfill](../../../knowledge/ideas/brownfield-spec-backfill.md)); a map folder outside the repo (TASK-7).
