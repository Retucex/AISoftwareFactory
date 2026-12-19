## ADDED Requirements

### Requirement: A list per doc type
`factory view` SHALL list each type of knowledge doc as a list of its own, at the same level as tasks, decisions, changes, specs and notices, with no list of all docs. The top bar SHALL name the lists of tasks, decisions, changes and specs, and those of the doc types that have docs. Each list SHALL keep its own filters and sort. Following a link to a doc SHALL show it in its type's list.

#### Scenario: Only research
- **WHEN** a person opens the research list
- **THEN** it holds only docs of type `research`

#### Scenario: Follow a link to an idea
- **WHEN** a person follows a task's link to an idea
- **THEN** the view shows the ideas list with that idea selected

### Requirement: Keys for the lists
`1` to `9` SHALL open tasks, decisions, changes, specs, ideas, questions, research, retrospectives and notices, whatever docs the workspace has, and `0` SHALL list everything. `t` and `T` SHALL step to the next and previous list named in the top bar, so a list with no number can be reached.

#### Scenario: No questions yet
- **WHEN** a workspace has no questions and a person presses `7`
- **THEN** the research list opens

#### Scenario: A type with no number
- **WHEN** a workspace has repo docs and a person presses `t` on the last numbered list
- **THEN** the repos list opens

### Requirement: Bars fit the terminal
When the terminal is too narrow for the top bar or the key legend, `factory view` SHALL wrap it onto more rows rather than cut it off, keeping each key on the same row as what it does.

#### Scenario: 80 columns
- **WHEN** the view runs in a terminal 80 columns wide
- **THEN** every list, filter and key of both bars can be read

### Requirement: Columns per doc type
In a doc type's list, each row SHALL show the doc's name without its folder, its status, and its type's columns: priority and stage for `idea`, priority for `question`, `stale_after` for `research`, the number of findings and of findings without a follow-up for `retrospective`, `footprint` for `repo`, and `kind` and `version` for `interface`. A column no listed doc has a value for SHALL be left out.

#### Scenario: Ideas
- **WHEN** the ideas list is open and `knowledge/ideas/offline.md` has `priority: high` and `stage: requirements`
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
