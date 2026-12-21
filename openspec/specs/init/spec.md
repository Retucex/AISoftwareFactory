# init Specification

## Purpose

Create a workspace from the templates and list it on this machine (docs/user-guide.md §2).

Code: `groma:initcommand`.

## Requirements

### Requirement: New workspace
`factory init <folder>` SHALL create, in an empty or missing folder, a git repo with Backlog.md, `factory.yml`, `GLOSSARY.md`, `CLAUDE.md`, `knowledge/` and `targets/`, and SHALL record the rendered templates in `.factory/rendered`.

#### Scenario: Personal workspace
- **WHEN** a person runs `factory init ~/my-factory`
- **THEN** the folder is a workspace of kind `personal`, its Backlog.md project is named `my-factory` and its task prefix is the name's initials (`MF`)

#### Scenario: Team workspace
- **WHEN** a person runs `factory init --kind team <folder>`
- **THEN** the workspace also holds an OpenSpec store listed in `factory.yml` with `path: .` and an `architecture/` folder

### Requirement: Existing workspace only listed
Init SHALL NOT change a folder that already has `factory.yml`; it SHALL only add it to the machine list (`~/.config/factory/workspaces`), whose first entry is the default workspace.

#### Scenario: Second machine
- **WHEN** a person runs `factory init` on a cloned workspace
- **THEN** no file in it changes and the folder is listed on this machine

### Requirement: Never turns a repo into a workspace
Init SHALL refuse a folder that has files but no `factory.yml`.

#### Scenario: Product repo
- **WHEN** a person runs `factory init` on a product repo
- **THEN** init refuses and writes nothing

### Requirement: Fast-lane test in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent, before building a task, to apply the fast-lane test: a task that changes a requirement and carries no OpenSpec change-name label SHALL NOT be built until a change exists or the person answers a `Q:` comment on it.

#### Scenario: Requirement change with no change
- **WHEN** an agent is asked to build a task that adds a command option and the task has no change-name label
- **THEN** the agent comments a `Q:` on the task, adds `needs-info`, and does not build it

#### Scenario: Fast lane
- **WHEN** the task fixes behaviour the spec already describes
- **THEN** the agent builds it with no change

### Requirement: Decision and change links in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent to open a proposal's What Changes section with a `Decisions:` line naming the decisions the change builds (or `none`), and to add `change:<name>` to the Related list of each decision a change builds.

#### Scenario: Promoting an idea that a decision shaped
- **WHEN** an agent writes the proposal for a change that builds decision-14
- **THEN** the proposal's What Changes opens with `Decisions: decision-14`, and decision-14's Related list names the change

### Requirement: Maps in the workspace instructions
The workspace `CLAUDE.md` SHALL tell agents to query a registered repo's architecture with `groma view <id> --plain` before reading its code wholesale, to name the elements a task touches as `groma:` references, to link the elements an OpenSpec `design.md` changes, and to run `factory map <repo>` after a slice that changes the repo's structure merges.

#### Scenario: Agent plans a slice
- **WHEN** an agent plans a slice in a repo that has a map
- **THEN** it reads the map through `groma view --plain` and names the elements in the task's references

### Requirement: Link review in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent, when asked to review links, to run `factory index --review --json` and, for each candidate, to read the items involved and then add the missing link, record a `no change:` bullet, settle the guess, or leave it and say why.

#### Scenario: Asked to review links
- **WHEN** a person asks the agent to review links
- **THEN** the agent runs `factory index --review --json`, works through each candidate, and reports what it changed and what it left

### Requirement: Task template in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent that every task it creates has a description that gives the need and at least one acceptance criterion a reviewer can check, and SHALL point to the toolkit's `templates/task.md` for how to write them.

#### Scenario: Fast-lane task in a workspace
- **WHEN** a person asks an agent in the workspace to add a task
- **THEN** the task it creates has a description and at least one acceptance criterion, written as the template says

### Requirement: Changed files recorded on the task
The workspace `CLAUDE.md` SHALL tell agents, while working a task in a repo whose map lists the `backlog` work source, to record each file they change on the task with `backlog task edit <id> --modified-file <path>`, keeping the entries already there, so the task appears on the map beside the components it touches.

#### Scenario: Agent changes a file
- **WHEN** an agent working TASK-12 in the workspace's own map changes `src/cli/Program.cs`
- **THEN** TASK-12's modified files list `src/cli/Program.cs`, and the map pins TASK-12 to the component that owns it

### Requirement: Start points
The workspace `CLAUDE.md` that init writes SHALL tell the agent where to start for what it is given: nothing or `continue` (`factory next`), a task (`backlog task view`), a change (`factory links change:<name>`), a decision or knowledge doc (`factory links`), a topic with no item (`knowledge/index.md`, `backlog search`), and a registered repo's code (`groma view <id> --plain`).

#### Scenario: Given a change
- **WHEN** the person says "finish the search change"
- **THEN** the agent's first call is `factory links change:search`, not a listing of `openspec/changes/`

### Requirement: Lasting rules kept in files
The workspace `CLAUDE.md` that init writes SHALL tell the agent that a rule or preference the person gives that later sessions need goes in a file the workspace carries (its `CLAUDE.md`, a repo doc, a decision), not only in chat or in the agent's own memory. It MAY let the agent keep personal or machine-local facts in memory.

#### Scenario: Feedback given in a session
- **WHEN** the person tells the agent "always update the user guide when usage changes"
- **THEN** the agent writes the rule into the workspace's `CLAUDE.md` or the relevant doc, not only into its memory

### Requirement: Workspace instructions name no release
The workspace `CLAUDE.md` that init writes SHALL name the toolkit's docs and templates through `factory path`, and SHALL hold neither a release's folder nor the toolkit version.

#### Scenario: Upgrade
- **WHEN** a workspace moves to a newer toolkit whose `CLAUDE.md` template is the same
- **THEN** `factory refresh` reports its `CLAUDE.md` as current

#### Scenario: Agent needs a toolkit doc
- **WHEN** an agent is about to move work between stages
- **THEN** it runs `factory path docs/workflow.md` and reads the file it prints

### Requirement: Playbook in the workspace instructions
The workspace `CLAUDE.md` that init writes SHALL tell the agent to read the repo's playbook and the workspace's, where they exist, before testing, releasing or taking up production work, and where each lives at each footprint. It SHALL say that an action the playbook does not mention keeps the ask-first rule, and that what the person says about these stages is written to the playbook in the same session.

#### Scenario: Asked to release
- **WHEN** the person says "release this" in a repo whose playbook describes its release
- **THEN** the agent reads the playbook before its first release step

#### Scenario: Preference given in a session
- **WHEN** the person says "from now on, deploy to staging after each merge"
- **THEN** the agent adds it to the repo's playbook in that session, not only to its memory
