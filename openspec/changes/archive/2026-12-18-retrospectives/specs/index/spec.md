## ADDED Requirements

### Requirement: Retrospective follow-ups checked
Index SHALL fail on a retrospective whose Findings table has a finding with no `F<n>` follow-up bullet, and on a follow-up whose task or decision ID names nothing in the workspace.

#### Scenario: Missing follow-up
- **WHEN** a retrospective has findings 1 to 3 and follow-ups only for F1 and F2
- **THEN** index names the retrospective and F3, and exits non-zero

#### Scenario: Broken ID
- **WHEN** a follow-up reads `F1: TASK-999` and no TASK-999 exists
- **THEN** index names the retrospective and TASK-999, and exits non-zero

### Requirement: Settled retrospectives reported
Index SHALL warn, without failing even under `--check`, when an `open` retrospective is settled: every finding has a follow-up that exists. Whether the follow-up tasks are Done SHALL NOT matter.

#### Scenario: All follow-ups exist
- **WHEN** an `open` retrospective's follow-ups are a To Do task, a decision and a `no action`
- **THEN** index warns that it looks closed, and `--check` still passes
