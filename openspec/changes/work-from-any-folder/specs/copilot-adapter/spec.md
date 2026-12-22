## MODIFIED Requirements

### Requirement: Session hooks and guard
The adapter SHALL write three `SessionStart` hooks, for the workspace context, the repo list and the notices, and a `PreToolUse` guard on file edits, all running `factory hook`. When the guard's program is not on the machine, the edit SHALL go through.

#### Scenario: Session in a registered repo
- **WHEN** a Copilot CLI session starts in a registered repo
- **THEN** the model's context holds the workspace's path, the repo doc, the footprint and the workspace's `CLAUDE.md`

#### Scenario: Factory uninstalled
- **WHEN** the launcher is deleted and the hooks are still in the settings
- **THEN** Copilot can still edit files

#### Scenario: Session in a folder of repos
- **WHEN** a Copilot CLI session starts in a folder outside any repo that holds registered repos
- **THEN** the model's context holds the workspace's instructions, the repo list and the active notices
