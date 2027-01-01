# view Specification

## Purpose

Browse the workspace's items and their links in the terminal, and update them through their owning tools (decision-11, decision-12).

Code: `groma:viewcommand`, `groma:viewapp`, `groma:viewmodel`, `groma:boardwatch`, `groma:elsewhere`, `groma:itemcontent`, `groma:gromahandoff`, `groma:spanviews`, `groma:palette`, `groma:updates`, `groma:workgraph`, `groma:workloader`, `groma:workreader`.

## Requirements

### Requirement: Same join as links
`factory view` SHALL list the workspace's tasks, decisions, changes, specs and knowledge docs, and SHALL show the selected item's links from the same join as `factory links`, with its text from the owning tool.

#### Scenario: Select a change
- **WHEN** a person selects an active change
- **THEN** the view shows its links and the text `openspec show` gives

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

### Requirement: Archived change text
For an archived change, the view's text pane SHALL show, read-only from the change's archive folder, its `proposal.md`, then its `design.md` if there is one, then each delta spec under a heading naming the spec, since `openspec show` does not find archived changes (conventions §5.2).

#### Scenario: Archived change selected
- **WHEN** a person selects an archived change with a proposal and two delta specs
- **THEN** the text pane shows the proposal, then the two deltas, each under its spec's name

#### Scenario: Nothing to show
- **WHEN** the archive folder has no proposal, design or delta spec
- **THEN** the text pane shows a short note naming the folder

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

### Requirement: Notices in the view
`factory view` SHALL list notices with their effective status and, when inactive, the reason. It SHALL activate and deactivate a notice by running `factory notices activate|deactivate <id>`, and SHALL show the refusal when `activate` refuses.

#### Scenario: Deactivate from the view
- **WHEN** a person deactivates an active notice in the view
- **THEN** the view runs `factory notices deactivate <id>` and shows the notice as inactive, switched off

### Requirement: A list per doc type
`factory view` SHALL list each type of knowledge doc as a list of its own, at the same level as tasks, decisions, changes, specs and notices, with no list of all docs. The top bar SHALL always name the lists that have a number key, with or without docs, and SHALL name the list of any other doc type when it has docs. Each list SHALL keep its own filters and sort. Following a link to a doc SHALL show it in its type's list.

#### Scenario: Only research
- **WHEN** a person opens the research list
- **THEN** it holds only docs of type `research`

#### Scenario: Follow a link to an idea
- **WHEN** a person follows a task's link to an idea
- **THEN** the view shows the ideas list with that idea selected

#### Scenario: A numbered list with no docs
- **WHEN** a workspace has no questions and a person opens the view
- **THEN** the top bar shows `6 questions`

### Requirement: Keys for the lists
`1` to `9` SHALL open tasks, decisions, changes, specs, ideas, questions, research, retrospectives and notices, whatever docs the workspace has, and `0` SHALL list everything. `t` and `T` SHALL step to the next and previous list named in the top bar, so a list with no number can be reached.

#### Scenario: No questions yet
- **WHEN** a workspace has no questions and a person presses `7`
- **THEN** the research list opens

#### Scenario: A type with no number
- **WHEN** a workspace has repo docs and a person presses `t` on the last numbered list
- **THEN** the repos list opens

### Requirement: Bars fit the terminal
When the terminal is too narrow for the top bar or the key legend, `factory view` SHALL wrap it onto more rows rather than cut it off, keeping each key on the same row as what it does.

#### Scenario: 80 columns
- **WHEN** the view runs in a terminal 80 columns wide
- **THEN** every list, filter and key of both bars can be read

### Requirement: Columns per doc type
In a doc type's list, each row SHALL show the doc's name without its folder, its status, and its type's columns: priority and stage for `idea`, priority for `question`, `stale_after` for `research`, the number of findings and of findings without a follow-up for `retrospective`, `footprint` for `repo`, and `kind` and `version` for `interface`. A column no listed doc has a value for SHALL be left out.

#### Scenario: Ideas
- **WHEN** the ideas list is open and `knowledge/ideas/offline.md` has `priority: high` and `stage: requirements`
- **THEN** its row shows `offline`, its status, `high` and `requirements`

### Requirement: Heading per doc type
A selected doc's heading SHALL show its `description` and the facts of its type that have a value: priority, stage and change for `idea`; priority, stage and answer for `question`; `stale_after` and `superseded_by` for `research`; the finding counts and stage for `retrospective`; footprint, store, resource and AI disclosure for `repo`; resource, team and domain for `system`; owner, consumers, kind, version and resource for `interface`. Any other type SHALL show its stage.

#### Scenario: Answered question
- **WHEN** a person selects a question whose `answer` is `Yes, from v2`
- **THEN** the heading shows `Yes, from v2`

#### Scenario: Retrospective with a finding left
- **WHEN** a person selects a retrospective with four findings, one of them with no follow-up
- **THEN** the heading shows 4 findings and 1 without a follow-up

#### Scenario: Type with no view of its own
- **WHEN** a person selects a doc whose type has no facts listed here
- **THEN** the heading shows its description and stage

### Requirement: Stale research marked
A `draft` or `stable` research note past its `stale_after` SHALL be marked as past it, in its column and in its heading.

#### Scenario: Stale research
- **WHEN** a person selects a `stable` research note whose `stale_after` was yesterday
- **THEN** the heading shows the date and says it is past

### Requirement: Two view modes
`factory view` SHALL have a two-pane mode (the list, and the selected item's heading, links and text beside it) and a list-only mode (the list at full width). It SHALL start in two-pane mode, or in list-only mode with `--list`. `v` SHALL switch between them and keep the selection.

#### Scenario: Switch to list only
- **WHEN** a person presses `v` in two-pane mode with TASK-7 selected
- **THEN** the list takes the full width and TASK-7 is still selected

#### Scenario: Start in list only
- **WHEN** a person runs `factory view --list`
- **THEN** the view opens with the list at full width

### Requirement: Item popup
In list-only mode, `Enter` on an item SHALL open a popup over most of the screen with the item's heading, links and text. `Esc` SHALL close it without asking to quit, leaving the item it last showed selected in the list. Following a link in the popup SHALL show the linked item in the popup, and `Backspace` SHALL go back to the item before.

#### Scenario: Open and close
- **WHEN** a person presses `Enter` on TASK-7 and then `Esc`
- **THEN** the popup shows TASK-7, then closes, and the list has TASK-7 selected

#### Scenario: Follow a link
- **WHEN** the popup shows TASK-7 and a person follows its link to TASK-9
- **THEN** the popup shows TASK-9, and `Backspace` shows TASK-7 again

#### Scenario: Change the list from the popup
- **WHEN** the popup is open and a person presses a key that lists another kind, filters or sorts
- **THEN** the popup closes and the list changes

#### Scenario: Item gone
- **WHEN** the popup is open and the workspace is read again without the item it shows
- **THEN** the popup closes

### Requirement: Cites links shown
`factory view` SHALL show cites and cited-by links as `factory links` does.

#### Scenario: Doc in view
- **WHEN** a person selects a research doc whose sources cite TASK-7
- **THEN** its links pane lists TASK-7 under cites

### Requirement: Done tasks hidden at the start
The task list of `factory view` SHALL start without the tasks whose status is the last of the board's statuses. Every other list, and the list of everything, SHALL start with every status shown. The top bar SHALL say which statuses are shown or hidden. `c` SHALL bring back the statuses the list starts with. `S` SHALL show every status, and when every status is shown SHALL hide those the list starts without.

#### Scenario: Open the view
- **WHEN** a person opens the view on a board with statuses `To Do`, `In Progress` and `Done`
- **THEN** the list holds the tasks in `To Do` and `In Progress`, and the top bar shows `status not Done`

#### Scenario: Show every status
- **WHEN** a person presses `S` in the task list as it starts
- **THEN** done tasks are listed too, and `S` again hides them

#### Scenario: Task set to Done
- **WHEN** the selected task gets the status `Done` while done tasks are hidden
- **THEN** it leaves the list and the task that takes its place is selected

### Requirement: Status popup
`s` SHALL open a popup with a checkbox per status of the list shown, in the board's order for tasks, checked for the statuses shown now. When some items have a status and others none, it SHALL have a checkbox for `no status`. `Space` SHALL check or uncheck, `Enter` SHALL apply the choice, and `Esc` SHALL close the popup and leave the list as it was. The list SHALL show only items with a checked status, keep the selected item when it is still shown, and keep its own choice until the view quits.

#### Scenario: Two of three statuses
- **WHEN** a person checks `To Do` and `Done`, unchecks `In Progress` and presses `Enter`
- **THEN** the list holds the tasks in `To Do` and `Done` only

#### Scenario: Leave it
- **WHEN** a person unchecks a status and presses `Esc`
- **THEN** the list and its selection are as before

#### Scenario: No statuses
- **WHEN** a person presses `s` in the specs list
- **THEN** no popup opens and the status line says nothing listed has a status

### Requirement: Hidden statuses give way
A `status:` term in the filter SHALL decide the statuses shown in place of the checked ones; an excluding `-status:` term SHALL only narrow them. Following a link to an item whose status is hidden SHALL show that status and select the item, and going back SHALL hide it again.

#### Scenario: Typed status
- **WHEN** done tasks are hidden and a person types the filter `status:done`
- **THEN** the list holds the done tasks

#### Scenario: Link to a done task
- **WHEN** done tasks are hidden and a person follows a link to a done task
- **THEN** that task is listed and selected, and `Backspace` hides done tasks again

### Requirement: A spec's tasks in its links
In `factory view`, a spec's links SHALL include the tasks `factory links` lists for it, each line naming the change it came through.

#### Scenario: Spec selected
- **WHEN** a person selects spec `motor`, and TASK-1 is labelled with a change that touches it, `add-imu`
- **THEN** the links pane lists TASK-1 with `via add-imu`, and following the link selects TASK-1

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
The view SHALL also list the tasks and decisions on the board of each registered repo, and the changes and specs of each at `specs` and `full`. What is in the repo SHALL be read from the checkout it runs in when that is the repo's, else the recorded one. Such an item SHALL be marked with its repo, and an ID SHALL be looked up on the item's own board.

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

### Requirement: Label popup
In the task list, `l` SHALL open a popup with a checkbox per label of the chosen repo's tasks, by name, checked for the labels filtered on now. `Space` SHALL check or uncheck, `c` SHALL uncheck all, `Enter` SHALL apply the choice, and `Esc` SHALL close the popup and leave the list as it was. With no label to choose, no popup SHALL open and the status line SHALL say why.

#### Scenario: Leave it
- **WHEN** a person checks a label and presses `Esc`
- **THEN** the list and its selection are as before

#### Scenario: Clear the selection
- **WHEN** the list is filtered on `cli` and a person presses `l`, `c` and `Enter`
- **THEN** the list holds tasks with any label or none

#### Scenario: Not the task list
- **WHEN** a person presses `l` in the specs list
- **THEN** no popup opens and the status line says only tasks have labels

### Requirement: Label filter
With labels chosen, the task list SHALL show only tasks that have at least one of them and that the other filters let through; with none chosen, labels SHALL hide nothing. The top bar SHALL name the chosen labels, or `any`. The selected item SHALL stay selected when it is still shown, and the choice SHALL last until the view quits. `L` SHALL remove the label filter.

#### Scenario: Two labels
- **WHEN** a person checks `cli` and `docs` and presses `Enter`
- **THEN** the list holds the tasks labelled `cli`, `docs` or both, and the top bar names both labels

#### Scenario: Remove the filter
- **WHEN** the list is filtered on `cli` and a person presses `L`
- **THEN** the top bar shows label `any` and tasks without `cli` are listed again

### Requirement: Columns follow the content and the window
Each column of a list SHALL be as wide as its longest value while the rows fit the list. When they do not fit, the widest columns SHALL give way first, sharing the space left evenly, and a cut value SHALL end in `…`. The title, last in the row, SHALL run to the edge of the list. Kind, status and priority SHALL never be cut.

#### Scenario: Room for the names
- **WHEN** the specs list holds `attitude-control (teensypilot)` in a list 100 columns wide
- **THEN** the row shows the whole name

#### Scenario: A narrow list
- **WHEN** a doc's name of 40 characters and its title of 60 share a list with room for 50
- **THEN** both are cut, and shorter columns such as the status stay whole

### Requirement: Room for IDs
A task's ID SHALL take at most 24 columns: 7 for the prefix, 1 for the hyphen and 16 for the number. An ID or name SHALL NOT be cut below 24 columns to make room for others. Kind, status and priority SHALL never be cut.

#### Scenario: Long titles
- **WHEN** a narrow list holds `TP-12 (teensypilot)` with a title of 90 characters
- **THEN** the ID is whole

#### Scenario: Long name in a narrow list
- **WHEN** a doc's name of 40 characters shares a narrow list with a long title
- **THEN** at least 24 columns show the name

### Requirement: Columns follow a resize
When the list's width changes, `factory view` SHALL work out the columns again and keep the selected item.

#### Scenario: Terminal made wider
- **WHEN** a name is cut in a narrow terminal and a person widens it enough
- **THEN** the whole name shows without a key press, and the same item is selected

### Requirement: Proposed specs in the view
The specs list SHALL hold each spec that an active change adds and that is not a living spec yet, once, with the status `proposed`. Following a link to one SHALL show it.

#### Scenario: First specs of a repo
- **WHEN** an active change adds `deck-audio` and a person opens the specs list
- **THEN** the list holds `deck-audio` with the status `proposed`

#### Scenario: Follow the change's link
- **WHEN** a person follows the change's link to `deck-audio`
- **THEN** the view shows `deck-audio`, and `Backspace` returns to the change

#### Scenario: A living spec being changed
- **WHEN** an active change modifies the living spec `view`
- **THEN** the list holds `view` once, with no status

### Requirement: Text of a proposed spec
The text of a proposed spec SHALL be the delta spec of each active change that adds it, each after a line that names the change.

#### Scenario: Read before approval
- **WHEN** a person selects the proposed spec `deck-audio`
- **THEN** the text names the change and shows the requirements it adds
