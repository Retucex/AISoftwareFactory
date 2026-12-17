## ADDED Requirements

### Requirement: Retrospective docs
A retrospective SHALL be an OKF doc in the workspace's `knowledge/retros/`, named `<date>-<topic>.md`, with `type: retrospective` and `status` `open` or `closed`. Its body SHALL have a one-line scope under the title, a Findings table with the columns `#`, step, gap, evidence and workaround, and a Follow-ups list with one bullet per finding: `- F<n>: ` then a task ID, a decision ID, or `no action: <why>`.

#### Scenario: Written from the template
- **WHEN** a retrospective is written from `templates/retrospective.md` with one finding and its follow-up
- **THEN** `factory index` accepts it and lists it under Retrospectives in `knowledge/index.md`

### Requirement: Retrospectives on request
`/factory-retro` SHALL run only when the person asks for a look back, and MAY be loaded by the model from such a request in plain words. It SHALL review the session it runs in, from the transcript first, using commits and board changes as the record of what was done.

#### Scenario: Asked in plain words
- **WHEN** the person asks "what could be improved in this session?"
- **THEN** the agent loads `/factory-retro` and reviews the current session

### Requirement: Findings kept
The skill SHALL keep a finding only when it would recur or the owner was not told at the time, and only when the workspace the retrospective is written in can act on it. Outside the toolkit's own workspace, a finding about the toolkit SHALL be left out of the doc and at most named in one line in chat.

#### Scenario: Toolkit gap in a product workspace
- **WHEN** a retrospective in a product's workspace finds that a toolkit template is missing a rule
- **THEN** the finding is not in the doc

### Requirement: Follow-ups confirmed
The skill SHALL propose a follow-up for each finding and create it only after the owner agrees: a task through `backlog task create` referencing the retrospective's path, a decision through `backlog decision create`, or `no action: <why>`. It SHALL end by running `factory index` and fixing what it reports.

#### Scenario: Owner declines a task
- **WHEN** the owner declines the task proposed for finding F2
- **THEN** no task is created, and F2's follow-up records `no action` with the owner's reason
