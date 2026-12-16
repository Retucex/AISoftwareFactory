## ADDED Requirements

### Requirement: Archived change opens at its proposal
For an archived change, `open` SHALL be the workspace-relative path of its `proposal.md` in its archive folder, in both the text and `--json` output.

#### Scenario: Workspace store
- **WHEN** a person runs `factory links openspec-checks` and the change is archived as `2026-12-16-openspec-checks`
- **THEN** its `open` is `openspec/changes/archive/2026-12-16-openspec-checks/proposal.md`

#### Scenario: Target store
- **WHEN** the archived change lives in `targets/app/`
- **THEN** its `open` starts with `targets/app/openspec/changes/archive/`
