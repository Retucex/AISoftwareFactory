# tasks-md Specification

## Purpose

Keep an OpenSpec change's `tasks.md` true to the Backlog.md slices, which are the one record of its tasks (decision-8).

Code: `groma:tasksmdcommand`.

## Requirements

### Requirement: Generated from the board
`factory tasks-md <change>` SHALL rewrite the change's `tasks.md` whole, with one checkbox per task labelled with the change name, in ordinal order, ticked when the task is Done.

#### Scenario: Slice closes
- **WHEN** one of three slices becomes Done and tasks-md runs
- **THEN** `tasks.md` has three boxes, one ticked

#### Scenario: Idempotent
- **WHEN** tasks-md runs twice with no board change
- **THEN** the second run changes nothing

### Requirement: Store chosen
Tasks-md SHALL find the change in the workspace's stores and SHALL ask for `--repo <name>` when two stores hold a change of that name.

#### Scenario: Ambiguous name
- **WHEN** the workspace store and `targets/app/` both hold change `login`
- **THEN** tasks-md refuses and asks for `--repo`
