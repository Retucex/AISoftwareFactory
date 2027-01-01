# task-ids Specification

## Purpose

Say what a task's ID tells about the repo it belongs to, and how a repo's short is chosen, so an ID read on its own names its board.

Code: `groma:shorts`.

## Requirements

### Requirement: An ID names its repo
A task created for one registered repo SHALL have the ID `<SHORT>-<n>`, where SHORT is the prefix of that repo's board. A task of unknown origin, of several repos or global SHALL be on the workspace's board, whose prefix in a new workspace is `TASK`.

#### Scenario: Two repos at none
- **WHEN** `teensypilot` (short `TP`) and `api` (short `API`) are at `none` and each gets its first task
- **THEN** the tasks are `TP-1` and `API-1`

#### Scenario: Origin unknown
- **WHEN** a person reports a problem and nobody knows which repo it belongs to
- **THEN** its task is `TASK-<n>` on the workspace's board

### Requirement: Form of a short
A short the factory sets SHALL be 1 to 5 ASCII letters, SHALL differ in any case from every other board's prefix in the workspace, and SHALL NOT be `task`, `draft`, `doc` or `decision`. A board that exists already SHALL keep its prefix, whatever its length.

#### Scenario: Too long
- **WHEN** a person passes `--prefix TEENSY`
- **THEN** the command writes nothing and says that a short has at most 5 letters

#### Scenario: Team's own board
- **WHEN** a repo registered at `full` has a board with the prefix `PLATFORM`
- **THEN** the board keeps it

### Requirement: Default short
With no `--prefix`, the short SHALL be the initials, at most 5, of a name with several words, where a new word starts after a character that is not a letter or at a capital after a small letter. For a name of one word it SHALL be the first 5 letters. When that short is not allowed or is taken, the command SHALL write nothing and name `--prefix`.

#### Scenario: Several words
- **WHEN** the folder is `TeensyPilot`
- **THEN** the short is `TP`

#### Scenario: One word
- **WHEN** the folder is `firmware`
- **THEN** the short is `FIRMW`

#### Scenario: Taken
- **WHEN** `TeensyPilot` has `TP` and a person registers `test-platform`
- **THEN** register writes nothing, says that `teensypilot` has `TP`, and names `--prefix`
