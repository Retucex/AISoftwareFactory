# factory-skills Specification

## Purpose

The factory's own skills: where the toolkit keeps them, how the Claude Code adapter installs them, and how the upstream originals they fork are left out.

## Requirements

### Requirement: Skills folder
The toolkit SHALL hold its factory skills in `skills/` at its root, as a Claude Code marketplace with one plugin named `factory`. Each factory skill SHALL be a `factory-<verb>/SKILL.md` whose frontmatter `name` is `factory-<verb>`, except the front door, `factory/SKILL.md` named `factory`; each SHALL have an `agents/openai.yaml`. The marketplace and plugin manifests SHALL be marked as Claude Code specific.

#### Scenario: Manifest valid
- **WHEN** `claude plugin validate skills` runs on the toolkit's folder
- **THEN** it reports the marketplace and the `factory` plugin as valid

### Requirement: Installed through the Claude Code adapter
`factory adapter claude-code` SHALL register the release's `toolkit/skills/` as a `directory` marketplace and enable its `factory` plugin, and `--remove` SHALL take both out, keeping the person's other settings.

#### Scenario: Fixture skill installed
- **WHEN** the release holds a fixture skill `factory-hello` and a person runs `factory adapter claude-code`
- **THEN** the settings register the factory marketplace and enable the `factory` plugin

#### Scenario: Removed
- **WHEN** the person runs `factory adapter claude-code --remove`
- **THEN** the factory marketplace and plugin are gone from the settings, and nothing else changed

### Requirement: Forked originals left out
The lockfile SHALL list, under each skills repo, the upstream skills the factory has forked (`forks:`). For each, the adapter SHALL write a permission deny rule `Skill(<plugin>:<skill>)`, and `--remove` SHALL take those rules out.

#### Scenario: One fork listed
- **WHEN** the lockfile lists `grill-with-docs` under `mattpocock-skills` and a person runs `factory adapter claude-code`
- **THEN** the settings deny `Skill(mattpocock-skills:grill-with-docs)`

### Requirement: Front door
The `factory` skill SHALL report where the person is in the factory and name the next command to type, with its arguments filled in. It SHALL be user-only and SHALL change nothing.

#### Scenario: Task in progress
- **WHEN** a person types `/factory` in a workspace with a task in progress
- **THEN** the answer names that task as the work to continue

#### Scenario: Unregistered repo
- **WHEN** a person types `/factory` in a git repo no workspace registers
- **THEN** the answer names `/factory-register`

### Requirement: Global change promoted and sliced
`/factory-promote` SHALL write a global change in the workspace's own `openspec/`, creating it first when the workspace has none. In a workspace with a registered repo, `/factory-slice` SHALL label the slices of a global change `global`.

#### Scenario: First global change of a personal workspace
- **WHEN** a person promotes an idea with empty `repos` in a personal workspace with no `openspec/`
- **THEN** the workspace has an `openspec/` with the change in it, and `factory index` validates that store

#### Scenario: Slices
- **WHEN** a person slices that change and approves the slices
- **THEN** each task has the change's name and `global` as labels

### Requirement: Footprint moved with the team's agreement
The skill `/factory-footprint` SHALL ask who else works in the repo and SHALL run `factory footprint` only after a clear yes from someone who can speak for them, whether files enter or leave. It SHALL be user-only, and SHALL tell the person what to review and which command finishes the move.

#### Scenario: Team not asked
- **WHEN** a person types `/factory-footprint api full` and says that others work in the repo and have not been asked
- **THEN** the skill runs no move and says whose agreement is missing

#### Scenario: Solo repo
- **WHEN** nobody else works in the repo and the person agrees to the move
- **THEN** the skill runs `factory footprint`, and names the branch to review
