## ADDED Requirements

### Requirement: Choice of repo
`factory view` SHALL show the items of All, Global or one registered repo, by the repos an item belongs to (`item-ownership`), and the top bar SHALL always name the choice. Every list and count SHALL follow it. All SHALL also hold unassigned tasks, which no other choice shows.

#### Scenario: One repo
- **WHEN** `api` is chosen
- **THEN** the tasks, decisions, changes, specs and docs listed are those that belong to `api`

#### Scenario: Task of two repos
- **WHEN** a task is labelled `api` and `shop`
- **THEN** it is listed with either chosen

#### Scenario: Unassigned task
- **WHEN** Global is chosen and a task has no repo label and no `global`
- **THEN** it is not listed

### Requirement: Notices of the chosen repo
With a repo chosen, the notices list SHALL hold the notices that name it and those that apply everywhere. No other global item SHALL be listed.

#### Scenario: Notice for all repos
- **WHEN** `api` is chosen and a notice has no `repos`
- **THEN** the notices list holds it, and the ideas list holds no global idea

### Requirement: Keys for the choice
`R` SHALL open a popup listing All, Global and each registered repo with its number of open tasks; `Enter` SHALL apply the selected one and `Esc` SHALL leave the choice as it was. `[` and `]` SHALL step to the previous and next choice, from either end to the other. Status, label and sort choices SHALL stay, and so SHALL the selected item when it is still listed.

#### Scenario: Pick a repo
- **WHEN** a person presses `R`, moves to `shop` and presses `Enter`
- **THEN** the top bar names `shop` and the lists hold its items, sorted as before

#### Scenario: Step
- **WHEN** All is chosen and a person presses `]`
- **THEN** Global is chosen

### Requirement: Choice at the start
The view SHALL open on the registered repo it is run in, else on All. `--repo <name>` SHALL open it on that repo, and SHALL fail and name the registered repos when none has that name. In a registered repo it SHALL show the workspace that registers it; in an unregistered one it SHALL fail and name `factory register`.

#### Scenario: In a repo
- **WHEN** a person runs `factory view` in the checkout of `shop`
- **THEN** it opens on the workspace that registers `shop`, with `shop` chosen

#### Scenario: Unknown repo
- **WHEN** a person runs `factory view --repo shp`
- **THEN** it exits non-zero and lists the registered repos

### Requirement: Boards and stores of the repos
The view SHALL also list the tasks and decisions on the board of each registered repo at `full`, and the changes and specs of each at `specs` and `full`, from the checkout it runs in when that is the repo's, else the recorded one. Such an item SHALL be marked with its repo, and an ID SHALL be looked up on the item's own board.

#### Scenario: Same ID on two boards
- **WHEN** the workspace and `pilot`, at `full`, both have a TASK-1, and All is chosen
- **THEN** both are listed, `pilot`'s marked with its name, each with its own links and text

#### Scenario: No checkout
- **WHEN** `pilot` has no checkout recorded on this machine and is chosen
- **THEN** the status line says so and names the command that records one, and the other repos' items still show under All

### Requirement: Links to a hidden repo
Following a link to an item the choice does not show SHALL choose the item's repo, or Global for a global item and All for an unassigned task, and select the item. `Backspace` SHALL bring back the earlier choice and item.

#### Scenario: Link to another repo's task
- **WHEN** `api` is chosen and a person follows a link to a task of `shop` only
- **THEN** `shop` is chosen with that task selected, and `Backspace` goes back to `api` and the item before

## MODIFIED Requirements

### Requirement: Updates through the tools
Each update SHALL run the owning tool's command in the folder of the board or store that holds the item, and SHALL NOT edit a tool's files; archiving a change SHALL be shown, not run, because `factory tasks-md` comes first.

#### Scenario: Set status
- **WHEN** a person sets a task's status from the view
- **THEN** the view runs `backlog task edit <id> -s <status>` and reads the list again

#### Scenario: Validate a change
- **WHEN** a person picks Validate on an active change
- **THEN** the view runs `openspec validate <name> --type change` in the change's store

#### Scenario: Task on a repo's board
- **WHEN** a person sets the status of a task on the board of `pilot`, at `full`
- **THEN** `backlog task edit` runs in `pilot`'s checkout, and a task with the same ID on the workspace's board is unchanged

### Requirement: Live and parallel work
The view SHALL read the workspace again when its watched files change, and SHALL show a task's status in other worktrees and unmerged branches of its board's repo as badges, never fetching.

#### Scenario: Edit in another worktree
- **WHEN** a task is Done in another worktree but To Do here
- **THEN** the view shows a badge with the worktree's name and `Done`

#### Scenario: Edit in a repo's checkout
- **WHEN** a task on the board of `pilot`, at `full`, is edited in its recorded checkout
- **THEN** the view shows the change without `r`

### Requirement: Hand-off to groma's map
In `factory view`, `g` SHALL suspend the view and run `groma view` full screen, with no target, in the folder of a map: the map of the selected groma element link or item, else of the selected item's repo, else of the chosen repo, else the workspace's own map. When groma exits, the view SHALL come back with its selection and read the workspace again. When there is no map or groma is not installed, `g` SHALL say so in the status line and change nothing.

#### Scenario: Open an element's map
- **WHEN** the links of a task show `groma:teensypilot/imu-driver` selected and a person presses `g`
- **THEN** `groma view` runs in `targets/teensypilot/` and, after the person quits it, the view shows the same task and link

#### Scenario: No map
- **WHEN** the selected item's repo has no map and a person presses `g`
- **THEN** the status line says there is no map and names `factory map <repo>`

#### Scenario: Chosen repo
- **WHEN** `shop` is chosen, the selected item belongs to no repo, and a person presses `g`
- **THEN** `shop`'s map opens
