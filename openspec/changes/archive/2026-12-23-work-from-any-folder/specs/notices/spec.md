## MODIFIED Requirements

### Requirement: Session start loads notices
A `SessionStart` hook SHALL print the `factory notices` output in a session started in a registered repo, inside a listed workspace, or in a folder outside any repo that holds registered repos (`workspace-lookup`). Anywhere else it SHALL print nothing, and on any error it SHALL let the session go on.

The hook SHALL be separate from the one that prints the workspace context, so that a context over the output limit for one hook never hides a notice.

#### Scenario: Session in the workspace
- **WHEN** a session starts inside a workspace listed on the machine, and one notice is active
- **THEN** the hook prints the header and that notice

#### Scenario: Unregistered repo
- **WHEN** a session starts in a repo no workspace registers
- **THEN** the hook prints nothing

#### Scenario: Folder of repos
- **WHEN** a session starts in `~/src`, which holds registered repos, and one active notice has `repos: [shop]`
- **THEN** the hook prints that notice, labelled `shop`

#### Scenario: Home folder
- **WHEN** a session starts in `~` and a notice is active
- **THEN** the hook prints nothing
