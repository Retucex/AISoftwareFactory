# next Specification

## Purpose

Say what to work on at the start of a session, from the board alone (docs/workflow.md §1).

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
