## Why

In a workspace with many repos, every task has the same prefix whatever its repo, so an ID such as `PF-12` says nothing about what it belongs to. The owner wants `<SHORT>-<n>` when the repo is known, with a short of 5 letters or fewer, and `TASK-<n>` when it is not (2026-12-23).

## What Changes

Decisions: decision-24.

- **Each registered repo has its own board at every footprint.** Backlog.md allows one prefix per board, so a prefix per repo needs a board per repo. At `none` and `specs` it is `targets/<repo>/backlog/`; at `full` it stays `backlog/` in the repo.
- **`factory register` picks the short:** the initials of a name with several words (`TeensyPilot` gives `TP`), else its first 5 letters (`firmware` gives `FIRMW`). It prints the short, and `--prefix` sets another. The board's own `task_prefix` is the only record of it.
- **The workspace's board is `TASK-`** in a new workspace. It holds tasks of unknown origin, of several repos, and global ones. **BREAKING:** `factory init --prefix` goes away.
- **Commands read every repo's board,** as they do today for a repo at `full`: `next`, `work`, `view`, `index`, `links`, `tasks-md` and `relink`.
- **A footprint move carries the board whole,** finished tasks and decisions included, and no number changes. The code that recreates and renumbers items goes away. What an older workspace still has on its shared board stays there, and the command names it.
- **Existing workspaces keep working.** `factory refresh` makes the missing boards. Tasks already on the shared board stay there with their IDs, and still belong to the repo they are labelled with.

> [!question] Guess
> A repo's decisions go on its own board with its tasks, so a board moves whole. The cost is that `decision-1` can exist on several boards of a workspace. The alternative keeps all decisions of repos at `none` and `specs` on the workspace's board, with unique numbers, and renumbers them on a move to or from `full`.

## Capabilities

### New Capabilities

- `task-ids`: what a task's ID says, and how a repo's short is chosen.

### Modified Capabilities

- `init`: the workspace's board uses `TASK-`.
- `register`: makes the repo's board at every footprint.
- `item-ownership`: a repo's board at any footprint says whose an item is.
- `next`, `work`, `view`, `index`, `links`: read the board of each registered repo, not only of those at `full`.
- `footprint-move`: the board moves whole and keeps its numbers.
- `refresh`: makes the boards an older workspace lacks.

## Impact

- Code: `groma:initcommand`, `groma:registercommand`, `groma:refreshcommand`, `groma:itemowners`, `groma:repos`, the readers behind `next`, `work`, `view`, `index` and `links`, and the footprint move (`groma:boardin` and its neighbours).
- Templates: the workspace `CLAUDE.md`, `task.md`, and the tracker and domain docs under `templates/agents/`.
- Docs: `docs/conventions.md` §2 and §5, `docs/workflow.md` §4, `docs/user-guide.md` §2, §3 and its chapters on `next`, `work` and `view`, and `GLOSSARY.md`.
- Testing: end to end through the commands, with a workspace of two repos at `none`, one at `specs` and one at `full`, and an older workspace with a shared board.
- First use: `personal-factory`. Its board is empty, so its prefix can become `task`, and TeensyPilot gets its own board.
- Speed: `next` and `index` start `backlog` once per board, so a workspace of many repos may get slower. Measure with 10 repos before release.
- Out of scope: renaming this toolkit's tasks (decision-24); a command that moves a task from the workspace's board to a repo's.
