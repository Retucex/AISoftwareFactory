## ADDED Requirements

### Requirement: Doc type filter
In the docs list, `factory view` SHALL let a person step through the doc types present and back to any, listing only docs of the chosen type. Notices, listed as a kind of their own, SHALL NOT be among the types. Clearing the filters SHALL clear it. Following a link to a doc the filter hides SHALL clear it.

#### Scenario: Only research
- **WHEN** a person lists docs and steps the type filter to `research`
- **THEN** the list holds only docs of type `research`

#### Scenario: Not the docs list
- **WHEN** a person presses `t` while tasks are listed
- **THEN** the status line says only docs have types, and the list does not change

### Requirement: Columns per doc type
When one doc type is listed, each row SHALL show the doc's name without its folder, its status, and its type's columns: priority and stage for `idea`, priority for `question`, `stale_after` for `research`, the number of findings and of findings without a follow-up for `retrospective`, `footprint` for `repo`, and `kind` and `version` for `interface`. A column no listed doc has a value for SHALL be left out.

#### Scenario: Ideas
- **WHEN** the type filter is `idea` and `knowledge/ideas/offline.md` has `priority: high` and `stage: requirements`
- **THEN** its row shows `offline`, its status, `high` and `requirements`

### Requirement: Heading per doc type
A selected doc's heading SHALL show its `description` and the facts of its type that have a value: priority, stage and change for `idea`; priority, stage and answer for `question`; `stale_after` and `superseded_by` for `research`; the finding counts and stage for `retrospective`; footprint, store, resource and AI disclosure for `repo`; resource, team and domain for `system`; owner, consumers, kind, version and resource for `interface`. Any other type SHALL show its stage.

#### Scenario: Answered question
- **WHEN** a person selects a question whose `answer` is `Yes, from v2`
- **THEN** the heading shows `Yes, from v2`

#### Scenario: Retrospective with a finding left
- **WHEN** a person selects a retrospective with four findings, one of them with no follow-up
- **THEN** the heading shows 4 findings and 1 without a follow-up

#### Scenario: Type with no view of its own
- **WHEN** a person selects a doc whose type has no facts listed here
- **THEN** the heading shows its description and stage

### Requirement: Stale research marked
A `draft` or `stable` research note past its `stale_after` SHALL be marked as past it, in its column and in its heading.

#### Scenario: Stale research
- **WHEN** a person selects a `stable` research note whose `stale_after` was yesterday
- **THEN** the heading shows the date and says it is past
