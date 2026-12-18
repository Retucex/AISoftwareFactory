# view Specification

## Purpose

Browse the workspace's items and their links in the terminal, and update them through their owning tools (decision-11, decision-12).

Code: `groma:viewcommand`, `groma:viewapp`, `groma:viewmodel`, `groma:boardwatch`, `groma:elsewhere`, `groma:itemcontent`, `groma:gromahandoff`, `groma:spanviews`, `groma:palette`, `groma:updates`, `groma:workgraph`, `groma:workloader`.

## Requirements

### Requirement: Same join as links
`factory view` SHALL list the workspace's tasks, decisions, changes, specs and knowledge docs, and SHALL show the selected item's links from the same join as `factory links`, with its text from the owning tool.

#### Scenario: Select a change
- **WHEN** a person selects an active change
- **THEN** the view shows its links and the text `openspec show` gives

### Requirement: Updates through the tools
Each update SHALL run the owning tool's command and SHALL NOT edit a tool's files; archiving a change SHALL be shown, not run, because `factory tasks-md` comes first.

#### Scenario: Set status
- **WHEN** a person sets a task's status from the view
- **THEN** the view runs `backlog task edit <id> -s <status>` and reads the list again

#### Scenario: Validate a change
- **WHEN** a person picks Validate on an active change
- **THEN** the view runs `openspec validate <name> --type change` in the change's store

### Requirement: Live and parallel work
The view SHALL read the workspace again when its watched files change, and SHALL show a task's status in other worktrees and unmerged branches of the board's repo as badges, never fetching.

#### Scenario: Edit in another worktree
- **WHEN** a task is Done in another worktree but To Do here
- **THEN** the view shows a badge with the worktree's name and `Done`

### Requirement: Archived change text
For an archived change, the view's text pane SHALL show, read-only from the change's archive folder, its `proposal.md`, then its `design.md` if there is one, then each delta spec under a heading naming the spec, since `openspec show` does not find archived changes (conventions §5.2).

#### Scenario: Archived change selected
- **WHEN** a person selects an archived change with a proposal and two delta specs
- **THEN** the text pane shows the proposal, then the two deltas, each under its spec's name

#### Scenario: Nothing to show
- **WHEN** the archive folder has no proposal, design or delta spec
- **THEN** the text pane shows a short note naming the folder

### Requirement: Hand-off to groma's map
In `factory view`, `g` SHALL suspend the view and run `groma view` full screen, with no target, in the folder of a map: the map of the selected groma element link or item, else of the selected item's repo, else the workspace's own map. When groma exits, the view SHALL come back with its selection and read the workspace again. When there is no map or groma is not installed, `g` SHALL say so in the status line and change nothing.

#### Scenario: Open an element's map
- **WHEN** the links of a task show `groma:teensypilot/imu-driver` selected and a person presses `g`
- **THEN** `groma view` runs in `targets/teensypilot/` and, after the person quits it, the view shows the same task and link

#### Scenario: No map
- **WHEN** the selected item's repo has no map and a person presses `g`
- **THEN** the status line says there is no map and names `factory map <repo>`

### Requirement: Notices in the view
`factory view` SHALL list notices with their effective status and, when inactive, the reason. It SHALL activate and deactivate a notice by running `factory notices activate|deactivate <id>`, and SHALL show the refusal when `activate` refuses.

#### Scenario: Deactivate from the view
- **WHEN** a person deactivates an active notice in the view
- **THEN** the view runs `factory notices deactivate <id>` and shows the notice as inactive, switched off
