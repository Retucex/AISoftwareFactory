# index Specification

## Purpose

Check a workspace's content: its knowledge docs, the index built from them, research status, and the links between tasks and OpenSpec changes (docs/conventions.md §4, docs/workflow.md §4).

## Requirements

### Requirement: Knowledge docs checked and indexed
`factory index` SHALL check every `.md` doc under `knowledge/` and `architecture/` against the conventions registry and, only when all pass, SHALL rebuild `knowledge/index.md` from their frontmatter.

#### Scenario: Invalid doc
- **WHEN** a doc has a frontmatter key its type does not allow
- **THEN** index prints the doc and the problem, leaves `knowledge/index.md` unchanged and exits non-zero

#### Scenario: Index out of date under check
- **WHEN** `factory index --check` runs and the index would change
- **THEN** it writes nothing and exits non-zero

### Requirement: Research status warnings
Index SHALL warn when a research note's status looks wrong given the decisions and tasks that cite it, and these warnings SHALL NOT fail it.

#### Scenario: Looks stable
- **WHEN** every decision citing a draft note is accepted
- **THEN** index warns that the note looks stable and still exits zero

### Requirement: Labels and changes agree
Index SHALL read the board and each OpenSpec store (the workspace's own and each `targets/<repo>/`) through their JSON commands and report a task label that names no change, repo or known label, suggesting the nearest change name, and an archived change whose slice tasks are not all Done. These SHALL be warnings, and failures under `--check`. Tasks of a repo at footprint `specs` SHALL be skipped.

#### Scenario: Typo in a change label
- **WHEN** a task is labelled `pilot2-flight-cor` and the change `pilot2-flight-core` exists
- **THEN** index warns that the label names no change and suggests `pilot2-flight-core`

#### Scenario: Archived too early
- **WHEN** a change is archived while a task labelled with it is To Do
- **THEN** index reports it, and `--check` exits non-zero

### Requirement: Stores validated
`factory index` SHALL run `openspec validate --all` in each store it reads and SHALL report each invalid spec or change with its store and first error. These SHALL be warnings, and failures under `--check`.

#### Scenario: Invalid spec
- **WHEN** a spec in `targets/app/openspec/` has a requirement with no scenario
- **THEN** index warns naming the store, the spec and the error

#### Scenario: Invalid change under check
- **WHEN** `factory index --check` runs and an active change does not validate
- **THEN** it reports the change and exits non-zero

### Requirement: Finished changes reported
Index SHALL report an active change that has at least one slice task and whose slice tasks are all Done, naming `factory tasks-md <change>` and `openspec archive <change>`. This SHALL be a warning and SHALL NOT fail index, even under `--check`.

#### Scenario: All slices done
- **WHEN** both tasks labelled `login` are Done and change `login` is active
- **THEN** index warns that `login` is ready to archive and names the two commands, and `--check` still passes

#### Scenario: Slice still open
- **WHEN** one task labelled `login` is In Progress
- **THEN** index says nothing about archiving `login`
