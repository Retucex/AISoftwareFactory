## ADDED Requirements

### Requirement: Issue tracker chosen
`factory register --tracker <tool>` SHALL set which tool owns the status of the repo's work: `backlog` (the default) or any tool the toolkit has a tracker template for. For a tool other than `backlog` it SHALL write that tool's tracker doc, at `none` in `targets/<name>/agents/` and at `specs` in the repo's `docs/agents/`, and SHALL record the tool as `tracker:` in the repo doc. It SHALL refuse a tool it has no template for, naming those it has, and any tool but `backlog` at `full`.

#### Scenario: GitHub Issues at footprint none
- **WHEN** a person registers a repo with `--tracker github`
- **THEN** `targets/<name>/agents/issue-tracker.md` is the GitHub doc, the repo doc has `tracker: github`, and `git status` in the repo shows no change

#### Scenario: Unknown tool
- **WHEN** a person registers a repo with `--tracker trello`
- **THEN** register refuses, names the tools it knows, and writes nothing

#### Scenario: Footprint full
- **WHEN** a person registers a repo with `--tracker github --footprint full`
- **THEN** register refuses, since at `full` the repo's own board owns status

### Requirement: Tracker project
For a tool other than `backlog`, register SHALL record the project that holds the issues as `tracker_project:` in the repo doc, use it in the tracker doc's commands, and print it. It SHALL be the host and path of `origin`, or the value of `--tracker-project`, and register SHALL refuse a value that could not stand unquoted in a command.

#### Scenario: From origin
- **WHEN** `origin` is `git@github.com:acme/api.git` and a person registers with `--tracker github`
- **THEN** the repo doc has `tracker_project: github.com/acme/api` and the tracker doc's commands name it

#### Scenario: Fork
- **WHEN** a person registers a fork with `--tracker-project github.com/upstream/api`
- **THEN** the tracker doc's commands name `github.com/upstream/api`

#### Scenario: No origin
- **WHEN** the repo has no `origin` and no `--tracker-project` is given
- **THEN** register refuses and asks for `--tracker-project`

### Requirement: GitHub tracker doc
The GitHub tracker doc SHALL give the `gh` command to create, list, read, label, comment on and close an issue, SHALL have each task on the workspace's board link its issue as a reference and carry no triage label but `ready-for-agent` and `ready-for-human`, and SHALL have the pull request name its issue with a closing keyword, so that merging closes the issue.

#### Scenario: Issue picked up
- **WHEN** an agent starts work on an issue
- **THEN** the doc has it create a task on the workspace's board with the issue's URL in its references, or use the one that is there

#### Scenario: Work merged
- **WHEN** the pull request of a finished issue merges
- **THEN** the doc has the agent read the issue's state with `factory issue` before it closes the task, and close the issue by hand only when no pull request delivers it

### Requirement: Fast-lane test for a team's issue
The tracker doc of a tool other than `backlog` SHALL tell the agent, where it fetches a ticket to build, to apply the fast-lane test and to ask its question on the working copy, not on the team's issue.

#### Scenario: Issue that changes a requirement
- **WHEN** `/implement` fetches an issue that changes a requirement and whose task has no change-name label
- **THEN** the doc has it ask with a `Q:` comment on the task and take `ready-for-agent` off, and leave it unbuilt
