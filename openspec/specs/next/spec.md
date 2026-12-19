# next Specification

## Purpose

Say what to work on at the start of a session, from the board and the active changes' folder names (docs/workflow.md §1).

Code: `groma:nextcommand`, `groma:board`.

## Requirements

### Requirement: In-progress work first
`factory next` SHALL list the tasks In Progress first, each with its latest note and what still blocks it, then the To Do tasks whose dependencies are all Done, by priority.

#### Scenario: Resume
- **WHEN** one task is In Progress with a note
- **THEN** next lists it first with that note

### Requirement: Filters
`--label` SHALL limit the list to tasks with that label and `--limit` SHALL cap the ready tasks shown.

#### Scenario: Label filter
- **WHEN** a person runs `factory next --label cli`
- **THEN** only tasks labelled `cli` are listed

### Requirement: Research warnings counted
Next SHALL end with a count of research status warnings when there are any.

#### Scenario: Stale research
- **WHEN** three research notes have status warnings
- **THEN** next ends with `Research notes: 3 status warning(s); factory index lists them.`

### Requirement: Changes ready to archive
Next SHALL list each active change that has at least one slice task and whose slice tasks are all Done, using the same rule as index's finished-change report, and SHALL name `openspec archive <change>`.

#### Scenario: All slices done
- **WHEN** both tasks labelled `login` are Done and change `login` is active
- **THEN** next lists `login` as ready to archive

#### Scenario: Slice open
- **WHEN** one task labelled `login` is In Progress
- **THEN** next does not list `login` as ready to archive

### Requirement: Changes with no slices
Next SHALL list each active change that no task is labelled with.

#### Scenario: Just promoted
- **WHEN** change `search` is active and no task carries the label `search`
- **THEN** next lists `search` as having no slices yet

### Requirement: Label filter on changes
With `--label`, next SHALL list only the changes the label names, those with a slice task carrying the label, and those in the store of the repo the label names.

#### Scenario: Repo label
- **WHEN** change `cart` in `targets/shop/` has no slices and a person runs `factory next --label shop`
- **THEN** next lists `cart` as having no slices yet, and no change of another repo
