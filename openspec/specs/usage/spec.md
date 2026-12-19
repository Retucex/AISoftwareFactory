# usage Specification

## Purpose

Report what agent sessions cost in tokens and how they start, from rows an adapter writes, so a change to the toolkit can be measured before and after.

Code: `groma:usagecommand`, `groma:usagereport`, `groma:startsreport`, `groma:usagerow`, `groma:startrow`, `groma:shelldocreads`.

## Requirements

### Requirement: Session report
`factory usage [SESSION]` SHALL report one agent session's tokens by agent and model and by task, with a cost-weighted total, peak and mean context and cache misses, for the newest session started in the current folder when no session is named.

#### Scenario: Newest session
- **WHEN** a person runs `factory usage` with no argument
- **THEN** it reports the newest session started in the current folder

### Requirement: Rows through adapters
Usage SHALL read each AI tool's logs through an adapter that writes usage rows in a format naming no tool, and SHALL report on rows only; `--rows` SHALL print the rows and `--from-rows` SHALL report on rows any adapter wrote.

#### Scenario: Rows from another tool
- **WHEN** a person runs `factory usage --from-rows rows.tsv`
- **THEN** it reports on those rows without reading any tool's logs

### Requirement: How sessions start
`factory usage --starts` SHALL report, for each of the last 20 sessions started in the current folder (or `--sessions N`, or those since `--since DATE`), its start context (the input tokens of its first model call), the docs it read with whether each read was whole or by section, and its first tool calls, followed by the number of sessions that read each doc.

#### Scenario: Default window
- **WHEN** a person runs `factory usage --starts` in a folder with 63 sessions
- **THEN** it reports the newest 20

#### Scenario: Section read
- **WHEN** a session read `docs/conventions.md` only with an offset and limit
- **THEN** the report counts that doc as read by section

#### Scenario: Since a date
- **WHEN** a person runs `factory usage --starts --since 2026-12-19`
- **THEN** it reports every session started on that day (UTC) or later, however many there are

### Requirement: What counts as a session start
`factory usage --starts` SHALL pass over sessions with no model call, and SHALL leave out doc reads whose result says the file is missing.

#### Scenario: Read in the wrong folder
- **WHEN** a session ran `cat docs/workflow.md` where that file does not exist, and the result says so
- **THEN** the report does not count `docs/workflow.md` as read

### Requirement: Start rows
`--rows` and `--from-rows` SHALL work with `--starts` on start rows, in a format that names no tool.

#### Scenario: Start rows from another tool
- **WHEN** a person runs `factory usage --starts --from-rows starts.tsv`
- **THEN** it reports on those rows without reading any tool's logs
