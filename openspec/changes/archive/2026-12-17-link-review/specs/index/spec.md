## ADDED Requirements

### Requirement: Review mode lists candidates
`factory index --review` SHALL run the usual checks and then list candidates: items that may be missing a link or be out of date. Candidates SHALL NOT change the exit code, and `factory index --check` SHALL NOT list them. Each candidate SHALL give its kind, the items involved, the reason, and a `factory links` command for each item.

#### Scenario: Candidates do not fail
- **WHEN** `factory index --review` finds candidates and no check fails
- **THEN** it lists them and exits zero

#### Scenario: Check stays quiet
- **WHEN** `factory index --check` runs on the same workspace
- **THEN** it lists no candidates

### Requirement: Review as JSON
`factory index --review --json` SHALL print the candidates as one JSON document, each with `kind`, `items`, `reason` and `look` (the commands to run).

#### Scenario: Agent reads the review
- **WHEN** an agent runs `factory index --review --json`
- **THEN** it gets a JSON array of candidates it can work through one by one

### Requirement: Decisions with no change
Review SHALL list an accepted decision whose Related list names no `change:` and has no `no change:` bullet.

#### Scenario: Process decision recorded
- **WHEN** decision-10's Related list has `- no change: sets how agent text is written`
- **THEN** review does not list decision-10

#### Scenario: Unlinked decision
- **WHEN** an accepted decision's Related list names only tasks
- **THEN** review lists it as a decision with no change

### Requirement: Decision tasks with no decision
Review SHALL list a Done task labelled `decision` that no decision's Related list names.

#### Scenario: Decision never recorded
- **WHEN** TASK-10 is Done, labelled `decision`, and no decision's Related list names TASK-10
- **THEN** review lists TASK-10

### Requirement: Proposals with no Decisions line
Review SHALL list an active or archived change whose proposal has no `Decisions:` line.

#### Scenario: Older proposal
- **WHEN** an archived change's proposal has no `Decisions:` line
- **THEN** review lists the change

### Requirement: Settled guesses
Review SHALL list a `> [!question] Guess` callout, in any `.md` file of the workspace outside `backlog/`, whose text names a task that is now Done.

#### Scenario: Guess outlived its task
- **WHEN** a Guess callout in `docs/distribution.md` names TASK-10 and TASK-10 is Done
- **THEN** review lists the callout with its file and line

### Requirement: Uncited knowledge docs
Review SHALL list a knowledge doc that no task, decision, change proposal or other knowledge doc cites by path.

#### Scenario: Orphaned research
- **WHEN** `knowledge/research/old-note.md` is cited nowhere
- **THEN** review lists it

### Requirement: Possible requirement changes without a change
Review SHALL list a Done task with no change label whose commits (found by `TASK-<n>` in their messages) touch code that belongs to a capability with a living spec, made after that spec was added. A living spec SHALL name its code as `groma:` elements on a `Code:` line of its Purpose; review SHALL resolve each element, and its children, to files through `groma view`, and SHALL skip a spec with no such line.

#### Scenario: Behaviour changed in the fast lane
- **WHEN** TASK-50 has no change label and its commit edits a file of element `doctorcommand`, which spec `doctor`'s `Code:` line names
- **THEN** review lists TASK-50 with `spec:doctor`

#### Scenario: Commit before the spec
- **WHEN** TASK-8's commit edits the code of `register` before `openspec/specs/register/spec.md` was added
- **THEN** review does not list TASK-8

### Requirement: Possibly related decisions and changes
Review SHALL list a decision and a change that do not name each other and whose texts overlap strongly, ranked by score, highest first.

#### Scenario: Same topic, no link
- **WHEN** a decision and a change both centre on referenced stores and neither names the other
- **THEN** review lists the pair with its score
