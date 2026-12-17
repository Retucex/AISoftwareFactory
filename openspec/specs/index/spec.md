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

### Requirement: Decisions line read
For each active and archived change in each store it reads, `factory index` SHALL take the decisions a change builds from the `Decisions:` line that opens the What Changes section of its `proposal.md`. A decision mentioned elsewhere in the proposal SHALL NOT be taken as built by it, and a proposal with no `Decisions:` line SHALL NOT be reported.

#### Scenario: Background mention
- **WHEN** a proposal mentions decision-8 in its Impact section and its `Decisions:` line does not name it
- **THEN** index says nothing about decision-8

### Requirement: Decisions and changes name each other
Index SHALL report a decision on a change's `Decisions:` line whose Related list does not name `change:<name>`, a decision whose Related list names `change:<name>` when that change's `Decisions:` line does not name it, and a decision on a `Decisions:` line that does not exist. These SHALL be warnings, and failures under `--check`.

#### Scenario: Decision side missing
- **WHEN** change `referenced-stores` has `Decisions: decision-14` and decision-14's Related list does not name `change:referenced-stores`
- **THEN** index warns naming the decision and the change, and `--check` exits non-zero

#### Scenario: Proposal side missing
- **WHEN** decision-14's Related list names `change:referenced-stores` and that proposal's `Decisions:` line is `none`
- **THEN** index warns naming the decision and the change

#### Scenario: No such decision
- **WHEN** a `Decisions:` line names decision-99 and no decision-99 exists
- **THEN** index warns that the change names a decision that does not exist

### Requirement: Related entries resolve
Index SHALL report a bullet in a decision's Related list whose item has the form of a task ID, a decision ID, `change:<name>`, `spec:<id>` or a `knowledge/` path and names nothing in the workspace. Other entries (free text, URLs, repo names, `groma:` references) SHALL NOT be checked. These SHALL be warnings, and failures under `--check`.

#### Scenario: Typo in a change name
- **WHEN** decision-14's Related list has `change:refrenced-stores` and no such change exists in any store
- **THEN** index warns naming the decision and the entry

#### Scenario: Free text
- **WHEN** a Related bullet is `- the 2026 design review`
- **THEN** index says nothing about it

### Requirement: Map health reported
For each registered repo whose map it can read, index SHALL warn when the repo has no map and when the map lists a scanner at a version other than the lockfile's. These SHALL be warnings only, even with `--check`, and each SHALL name `factory map <repo>` as the fix.

#### Scenario: No map
- **WHEN** a repo is registered and has no map
- **THEN** index warns and names `factory map <repo>`

#### Scenario: Scanner off the pin
- **WHEN** a repo's map lists `@groma/scanner-csharp` at a version other than the lockfile's
- **THEN** index warns, names `factory map <repo>`, and `factory index --check` still passes

#### Scenario: Workspace's own map
- **WHEN** the workspace has a map at its root that lists a scanner off the lockfile's version
- **THEN** index warns and names `factory map .`; a workspace with no map of its own gets no warning
