## MODIFIED Requirements

### Requirement: Session start prints the workspace context
In a session started in a registered repo, `factory hook session-start` SHALL print the workspace's path, the repo doc, the repo's footprint and, when the workspace has a `CLAUDE.md`, its text (when it fits the output limit), saying that its relative paths resolve against the workspace. The repo SHALL be found as `repo-lookup` says.

#### Scenario: Registered repo
- **WHEN** a session starts in a clone whose `origin` is `git@github.com:acme/app.git`, and a listed workspace's repo doc has `resource: https://github.com/acme/app`
- **THEN** the hook prints the workspace's path, that repo doc, its footprint and the workspace's `CLAUDE.md`

#### Scenario: Workspace without instructions
- **WHEN** the workspace that registers the repo has no `CLAUDE.md`
- **THEN** the hook still prints the workspace, the repo doc and the footprint

### Requirement: Hooks never stop unrelated work
In a repo nobody registered, on a machine with no workspace listed, and on any error in reading the event, the repo or the workspace, every hook SHALL print nothing and exit 0. A hook name that does not exist SHALL be an error.

#### Scenario: Unregistered repo
- **WHEN** a session starts, or writes `openspec/config.yaml`, in a repo no listed workspace registers
- **THEN** the hook prints nothing and exits 0

#### Scenario: Unreadable event
- **WHEN** the event on stdin is not valid JSON
- **THEN** the hook exits 0
