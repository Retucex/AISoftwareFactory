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
