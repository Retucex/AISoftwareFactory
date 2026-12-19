## ADDED Requirements

### Requirement: Hooks outlive an upgrade
When the launcher is on the machine, an adapter SHALL write hooks that run it, so they name no release. For a hook the launcher SHALL run the newest installed release, whatever the folder's `factory.yml` names, and SHALL exit 0 with no output when no release is installed.

#### Scenario: New release installed
- **WHEN** a person installs a newer release after the adapter was set up
- **THEN** the same hook commands run the newer release

#### Scenario: Workspace on an older version
- **WHEN** a session starts in a workspace whose `factory.yml` names an older release
- **THEN** the hook runs the newest installed release
