# retrospectives Specification

## Purpose

Look back on a session: the retrospective doc, its findings and their follow-ups, and the `/factory-retro` skill that writes it (docs/conventions.md §4.2).

Code: `groma:retrospective`.

## Requirements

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

### Requirement: Memories reviewed
The skill SHALL ask whether the session saved anything to the agent's own memory (a harness feature that stays on one machine) that later sessions on other machines need, and SHALL propose moving each such memory into a file the workspace carries, such as its `CLAUDE.md`, a repo doc or a decision. It SHALL move a memory only after the owner agrees, and then remove it from memory.

#### Scenario: Feedback saved as memory
- **WHEN** the session saved the owner's rule "update the user guide with usage changes" as a memory
- **THEN** the skill proposes moving it into the workspace's `CLAUDE.md`, and after the owner's yes writes it there and deletes the memory
