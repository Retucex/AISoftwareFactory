# links Specification

## Purpose

Show one item and everything linked to it, each with the command that opens it in its own tool (docs/user-guide.md §6, docs/conventions.md §5).

Code: `groma:linkscommand`, `groma:workgraph`, `groma:workloader`.

## Requirements

### Requirement: Any item kind
`factory links <id>` SHALL accept a task or decision ID, a change name, a spec id, a knowledge doc path, a repo name or a groma reference, and SHALL ask for a kind prefix (`spec:`) or `--repo` when a name matches more than one item.

#### Scenario: Change
- **WHEN** a person runs `factory links <change>`
- **THEN** it lists the change's tasks, specs, idea doc and repo

### Requirement: Read-only, through the tools
Links SHALL change nothing and SHALL read Backlog.md and OpenSpec through their JSON commands and groma through `groma view`, except the reads listed in conventions §5.2.

#### Scenario: Archived change
- **WHEN** the item is an archived change
- **THEN** links reads the folder names under its `specs/` and shows a spec that no longer exists as `not found`

### Requirement: Versioned JSON
`--json` SHALL print the shape in docs/user-guide.md §6 with `schemaVersion`, which SHALL change when a field is renamed or removed.

#### Scenario: Agent reads links
- **WHEN** an agent runs `factory links TASK-1 --json`
- **THEN** it gets `schemaVersion`, `kind: links`, the item and its links, each with `relation`, `kind`, `id`, `status` and `open`

### Requirement: Archived change opens at its proposal
For an archived change, `open` SHALL be the workspace-relative path of its `proposal.md` in its archive folder, in both the text and `--json` output.

#### Scenario: Workspace store
- **WHEN** a person runs `factory links openspec-checks` and the change is archived as `2026-12-16-openspec-checks`
- **THEN** its `open` is `openspec/changes/archive/2026-12-16-openspec-checks/proposal.md`

#### Scenario: Target store
- **WHEN** the archived change lives in `targets/app/`
- **THEN** its `open` starts with `targets/app/openspec/changes/archive/`

### Requirement: A notice's end condition is a link
`factory links` SHALL link a notice to the task or change its `until:` names, both ways.

#### Scenario: Task with a notice
- **WHEN** a person runs `factory links TASK-41` and a notice has `until: TASK-41`
- **THEN** the notice is among its links, with its effective status

#### Scenario: Notice
- **WHEN** a person runs `factory links notices/linux-only`
- **THEN** TASK-41 is among its links

### Requirement: Sources as cites links
`factory links` SHALL show, for a knowledge doc, each `sources:` entry whose `resource` resolves to a task, decision, change, spec or knowledge doc in the workspace as a **cites** link, and SHALL show the same link on the cited item as **cited by**. An entry that is a URL or resolves to nothing in the workspace SHALL NOT be shown as a link.

#### Scenario: Doc citing a task
- **WHEN** `knowledge/research/a.md` has a source whose resource is the file of TASK-7
- **THEN** `factory links knowledge/research/a.md` lists TASK-7 under cites, and `factory links TASK-7` lists the doc under cited by

#### Scenario: URL source
- **WHEN** a doc's only source is an `https://` URL
- **THEN** links shows no cites link for it

### Requirement: A spec's tasks through its changes
For a spec, `factory links` SHALL list each task labelled with a change, active or archived, whose deltas touch the spec, under relation `task`, naming that change: `via <change>` in text and a `via` field in `--json`. A link found any other way SHALL have no `via`. The links SHALL be worked out on each read from the tasks' labels and the changes' deltas, and stored in no file.

#### Scenario: Tasks of two changes
- **WHEN** active change `add-imu` and archived change `old-one` both touch spec `motor`, TASK-1 is labelled `add-imu` and TASK-2 `old-one`
- **THEN** `factory links spec:motor` lists both changes, TASK-1 via `add-imu` and TASK-2 via `old-one`

#### Scenario: Task relabelled
- **WHEN** the label `add-imu` is taken off TASK-1 and a person runs `factory links spec:motor` again
- **THEN** TASK-1 is no longer listed

### Requirement: Links in a registered repo
In a registered repo, with no workspace folder at or above it and no `--workspace`, `factory links` SHALL act on the workspace that registers the repo and SHALL name its folder, against which the paths it prints resolve. `--json` SHALL keep its shape. In a repo no listed workspace registers it SHALL fail and name `factory register`.

#### Scenario: Repo at none
- **WHEN** a person runs `factory links SHOP-2` in the checkout of `shop`, at `none`, and SHOP-2 is on its board in the workspace
- **THEN** links names the workspace's folder and lists the task's links

#### Scenario: Unregistered repo
- **WHEN** a person runs `factory links WS-2` in a repo no listed workspace registers
- **THEN** it exits non-zero and names `factory register`

### Requirement: Items a repo keeps itself
In a registered repo at `full` with no `--workspace`, links SHALL refuse a task or decision ID, say that it does not read the repo's own board, and name the `backlog` command that shows the item. In a repo at `specs` or `full`, when no change or spec has the name given, the message SHALL say that the repo's own `openspec/` is not read.

#### Scenario: Same ID on two boards
- **WHEN** `pilot`, at `full`, and the workspace both have a TASK-1, and a person runs `factory links TASK-1` in the checkout of `pilot`
- **THEN** links exits non-zero, does not show the workspace's TASK-1, and names `backlog task view TASK-1`

#### Scenario: Change in the repo
- **WHEN** change `paging` is in the `openspec/` of `api`, at `specs`, and a person runs `factory links paging` there
- **THEN** links exits non-zero and says that the repo's own `openspec/` is not read

### Requirement: Open command of a proposed spec
The open command of a proposed spec SHALL be the one that shows the change that adds it, since OpenSpec shows no spec that is not living yet.

#### Scenario: Link from the change
- **WHEN** `factory links change:stream-deck` lists the proposed spec `deck-audio`
- **THEN** its open command is `openspec show stream-deck --type change`, with the store when there is one
