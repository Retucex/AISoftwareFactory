# footprint-move Specification

## Purpose

Move a registered repo's factory files (specs, glossary, skills' config, playbook, map and board) between the footprints `none`, `specs` and `full`, in either direction.

## Requirements

### Requirement: Move to another footprint
`factory footprint <repo> <none|specs|full>` SHALL move the repo's specs, open changes and archive, glossary, skills' config, playbook and map to where the footprint given keeps them, and to or from `full` its open tasks and its decisions. Afterwards the repo doc, the workspace's stores and this machine's store list SHALL say the same, and `factory doctor` and `factory index --check` SHALL pass.

#### Scenario: Full to none
- **WHEN** a person moves `pilot` from `full` to `none` and merges the pull request
- **THEN** the default branch of `pilot` holds no `openspec/`, `backlog/`, `groma/`, `GLOSSARY.md` or `docs/agents/`, and the workspace holds their content in `targets/pilot/` and on its board

#### Scenario: Specs to full
- **WHEN** a person moves `api` from `specs` to `full`
- **THEN** the repo gains a board with its open tasks and decisions, and its `openspec/` stays as it was

#### Scenario: Unknown repo
- **WHEN** no repo has the name given
- **THEN** the command fails and names the registered repos

### Requirement: Refused before anything changes
The command SHALL refuse, changing nothing and saying why, when the repo or the workspace has uncommitted changes, when a task of the repo is In Progress, in another worktree or branch included, when the repo has no checkout on this machine, or when the workspace is on another toolkit version, naming `factory refresh`.

#### Scenario: Work in another worktree
- **WHEN** a task of `pilot` is In Progress in another worktree and To Do in the checkout
- **THEN** the command refuses and names the task and the worktree

#### Scenario: Open change nobody works on
- **WHEN** `pilot` has an open change and none of its tasks is In Progress
- **THEN** the move goes on, and the change moves with the specs

### Requirement: Start from the latest default branch
The command SHALL fetch the repo's remote and work from its default branch, and SHALL stop when the fetch fails. With no remote it SHALL work from the local default branch.

#### Scenario: Local branch behind
- **WHEN** a merged pull request changed a spec and the local default branch does not have it yet
- **THEN** the move carries the changed spec

### Requirement: Branch for review
In the product repo the command SHALL put its edits on a new branch, uncommitted, and SHALL NOT commit, push or rewrite history. It SHALL leave its edits in the workspace uncommitted too, and SHALL end by naming the branch and what the person does next.

#### Scenario: Branch prepared
- **WHEN** a move ends
- **THEN** the repo is on the new branch with the edits in its working tree, and every existing branch and the remote are as before

### Requirement: Files leaving the repo
When the move takes files out of the repo, the new footprint SHALL hold as soon as the command ends, whether or not the branch is merged.

#### Scenario: Before the merge
- **WHEN** `pilot` was moved to `none` and its pull request is still open
- **THEN** `factory next` in `pilot` lists the workspace's tasks labelled `pilot`, and the guard refuses new factory files

### Requirement: Files entering the repo
When the move takes files into the repo, the footprint and the workspace's copies SHALL stay as they are until the same command is run after the merge. That run SHALL check that the default branch holds the files, set the footprint and remove the workspace's copies, archiving the tasks and decisions that moved. Given the repo's present footprint, the command SHALL drop a move that was not finished.

#### Scenario: Not merged yet
- **WHEN** the person runs the command again before the merge
- **THEN** it says the files are not on the default branch, and changes nothing

#### Scenario: Merged
- **WHEN** the person runs it after the merge
- **THEN** the repo doc has the new footprint, `targets/<repo>/` is gone, and the tasks that moved are in the archive of the workspace's board

#### Scenario: Given up
- **WHEN** a move of `api` from `none` to `full` was prepared and a person runs `factory footprint api none`
- **THEN** the prepared move is forgotten, and the output names the branch the person can delete

### Requirement: Changes made before the finish
When the workspace's copies, or the repo's open tasks or decisions there, changed after a move into the repo was prepared, the finishing run SHALL show the differences and stop, unless the person confirms, or passes `--yes`, that they are carried over.

#### Scenario: Spec edited meanwhile
- **WHEN** a spec in `targets/api/` was edited after the branch was prepared, and the run has no terminal and no `--yes`
- **THEN** it shows the edit, exits non-zero, and the workspace keeps its copies

### Requirement: Open tasks recreated
When tasks change boards, each task that is not Done SHALL be recreated on the new board through Backlog.md with its text, criteria, labels, priority, notes, comments and dependencies on tasks that move, and with documentation paths and `groma:` references that resolve there. Finished tasks SHALL NOT move. A task that also has another registered repo's label SHALL stay and be named. After a move out of `full`, the repo doc SHALL name the last commit that holds the old board.

#### Scenario: Open and finished
- **WHEN** `pilot`, at `full`, has an open TASK-14 and 13 finished tasks, and moves to `none`
- **THEN** the workspace's board gains one task, labelled `pilot`, and the repo doc names the commit that holds the 13

#### Scenario: Criteria checked
- **WHEN** an open task has one of three acceptance criteria checked
- **THEN** the new task has the same one checked

#### Scenario: Task of two repos
- **WHEN** a task is labelled `api` and `shop` and `api` moves to `full`
- **THEN** the task stays on the workspace's board, and the output names it

### Requirement: Decisions recreated
When a board changes, all the repo's decisions SHALL be recreated on the new board through Backlog.md with their text and status, and with links between them that hold there. On the workspace's board each title SHALL start with the repo's name and a colon; on the repo's own board it SHALL NOT.

#### Scenario: To the workspace
- **WHEN** `pilot`'s decision "The arming gate lives in the core" moves to the workspace
- **THEN** its title there is "pilot: The arming gate lives in the core", with the same status

### Requirement: Old numbers updated
The command SHALL print each moved task and decision with its old and new number, and SHALL update the old numbers in the specs, open changes, glossary, tasks and decisions that move and in the workspace's own docs. It SHALL NOT change archived changes, other files of the repo or commit messages, and SHALL list the mentions it finds in the repo's other files. A finished task's number SHALL stay.

#### Scenario: Mention in a comment
- **WHEN** a source file of `pilot` mentions `decision-1`, which became `decision-7`
- **THEN** the file is unchanged, and the output names the file and line

#### Scenario: Same number on both boards
- **WHEN** `pilot`'s TASK-2 became `WS-9`, and a workspace doc mentions the workspace's own `WS-2`
- **THEN** that mention is unchanged

### Requirement: Numbers in the workspace's docs after a move to full
In the workspace's docs, a number on the repo's own board SHALL be written after the repo's name; where only an ID can stand (frontmatter, a retrospective's follow-up) the archived original's number SHALL stay, and the output SHALL list it.

#### Scenario: Workspace doc after a move to full
- **WHEN** a workspace doc mentions `WS-5`, which became `pilot`'s TASK-2
- **THEN** the doc says "pilot's TASK-2"

#### Scenario: Frontmatter
- **WHEN** an idea doc has `tasks: [WS-5]`
- **THEN** the key is unchanged, and the output names the file and line

### Requirement: Skills' config written again
The command SHALL write the skills' config for the new footprint. When a file differs from what the toolkit writes for the old one, it SHALL show the difference and ask before dropping it; without a terminal it SHALL list the files and stop before anything changes. A `playbook.md` SHALL move unchanged.

#### Scenario: Edited standards doc
- **WHEN** the team edited `docs/agents/standards.md` and the command runs without a terminal
- **THEN** it exits non-zero, names the file, and neither the repo nor the workspace has changed

### Requirement: Map follows the footprint
The map SHALL move with the specs, unless a move to `none` is given `--no-map`, which leaves the repo with no map as `factory register --no-map` does. When it enters the repo, groma's block SHALL be added to `AGENTS.md` or `CLAUDE.md` as registering does; when it leaves, that block alone SHALL be removed.

#### Scenario: Block among a team's own rules
- **WHEN** `CLAUDE.md` holds the team's rules and groma's block, and the repo moves to `none`
- **THEN** on the branch `CLAUDE.md` holds the team's rules, unchanged, and no block

#### Scenario: No map wanted
- **WHEN** a repo moves to `none` with `--no-map`
- **THEN** no `.groma` link and no exclude line is added, and the repo doc says `map: none`

### Requirement: Team's tracker kept
A repo whose doc names a `tracker:` other than Backlog.md SHALL NOT move to `full`: the command SHALL refuse and name `specs`. Between `none` and `specs` it SHALL keep its tracker and project.

#### Scenario: GitHub Issues
- **WHEN** a repo with `tracker: github` is given `full`
- **THEN** the command refuses and names `specs`
