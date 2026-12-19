## ADDED Requirements

### Requirement: Repos at footprint full checked
For each registered repo at footprint `full` whose checkout this machine has recorded, index SHALL run on the repo's own board and OpenSpec store the checks of labels and changes, store validation, finished changes, acceptance criteria and task documentation, with the same outcome under `--check` as for the workspace, naming the repo in each line. It SHALL warn that it skipped a repo whose checkout it cannot find, and this SHALL NOT fail `--check`.

#### Scenario: Broken link in the repo
- **WHEN** repo `pilot` is at `full` and a task on its board is labelled `add-imv`, where its store holds change `add-imu`
- **THEN** index in the workspace reports the label naming `pilot`, and `--check` exits non-zero

#### Scenario: Good links
- **WHEN** the repo's labels and changes agree and its store validates
- **THEN** index says so naming `pilot`, and `--check` passes

#### Scenario: No checkout
- **WHEN** this machine has no checkout of `pilot`
- **THEN** index warns that it skipped `pilot` and names `factory map <path>`, and `--check` still passes

### Requirement: Index from a registered repo
With no `factory.yml` in the folder or above it and no `--workspace`, index run in a registered repo SHALL check the workspace that registered the repo, and SHALL use that folder as the repo's checkout when none is recorded.

#### Scenario: Repo at full
- **WHEN** an agent closes a task in a repo at `full` and runs `factory index` at the repo's root
- **THEN** index checks the workspace and the repo's board

#### Scenario: Unregistered repo
- **WHEN** a person runs `factory index` in a repo no workspace registers
- **THEN** it fails, saying there is no `factory.yml` here or above

### Requirement: A doc's change exists
Index SHALL report a knowledge doc whose `change:` names no active or archived change in the workspace's stores or in the checkout of a repo at `specs` or `full`. It SHALL be a warning, and a failure under `--check`. When a repo the doc could mean (one of its `repos:`, or any when it lists none) keeps its changes in a checkout this machine does not have, index SHALL NOT report the doc.

#### Scenario: Change in a repo at full
- **WHEN** an idea has `change: clamp-pulses` and the checkout of repo `pilot` at `full` holds that change
- **THEN** index says nothing about the idea

#### Scenario: Wrong name
- **WHEN** an idea has `change: clamp-pulse`, no store holds it, and every repo's checkout is on this machine
- **THEN** index reports the idea and the name, and `--check` exits non-zero
