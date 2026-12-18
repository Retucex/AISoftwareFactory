## MODIFIED Requirements

### Requirement: Skills folder
The toolkit SHALL hold its factory skills in `skills/` at its root, as a Claude Code marketplace with one plugin named `factory`. Each factory skill SHALL be a `factory-<verb>/SKILL.md` whose frontmatter `name` is `factory-<verb>`, except the front door, `factory/SKILL.md` named `factory`; each SHALL have an `agents/openai.yaml`. The marketplace and plugin manifests SHALL be marked as Claude Code specific.

#### Scenario: Manifest valid
- **WHEN** `claude plugin validate skills` runs on the toolkit's folder
- **THEN** it reports the marketplace and the `factory` plugin as valid

## ADDED Requirements

### Requirement: Front door
The `factory` skill SHALL report where the person is in the factory and name the next command to type, with its arguments filled in. It SHALL be user-only and SHALL change nothing.

#### Scenario: Task in progress
- **WHEN** a person types `/factory` in a workspace with a task in progress
- **THEN** the answer names that task as the work to continue

#### Scenario: Unregistered repo
- **WHEN** a person types `/factory` in a git repo no workspace registers
- **THEN** the answer names `/factory-register`
