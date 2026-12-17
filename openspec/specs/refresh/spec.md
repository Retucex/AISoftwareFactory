# refresh Specification

## Purpose

Bring a workspace's rendered files up to the current templates without losing local edits (docs/user-guide.md §8).

Code: `groma:refreshcommand`, `groma:rendered`.

## Requirements

### Requirement: Three-way merge
`factory refresh` SHALL compare each rendered file (the workspace `CLAUDE.md` and, per repo at footprint `none`, the docs in `targets/<repo>/agents/`) with the current template, show a diff, and ask; local edits SHALL be merged against the last render recorded in `.factory/rendered`.

#### Scenario: Clean merge
- **WHEN** a person added a rule to `CLAUDE.md` and the template changed other lines
- **THEN** refresh keeps the rule and applies the template's change

#### Scenario: Conflict
- **WHEN** the edit and the template change the same lines and the person applies
- **THEN** refresh writes conflict markers for the person to resolve

### Requirement: Uncommitted files untouched
Refresh SHALL NOT touch a file with uncommitted changes, and SHALL NOT refresh glossaries, `factory.yml` or factory files in a product repo.

#### Scenario: Dirty file
- **WHEN** `CLAUDE.md` has uncommitted changes
- **THEN** refresh skips it and says why

### Requirement: Modes
`--yes` SHALL apply only new files, files with no local edits and clean merges; `--check` SHALL change nothing; both SHALL exit non-zero while a file stays behind.

#### Scenario: CI check
- **WHEN** refresh runs with `--check` and a file is behind its template
- **THEN** it lists the file and exits non-zero
