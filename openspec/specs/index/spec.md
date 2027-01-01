# index Specification

## Purpose

Check a workspace's content: its knowledge docs, the index built from them, research status, and the links between tasks and OpenSpec changes (docs/conventions.md §4, docs/workflow.md §4).

Code: `groma:indexcommand`, `groma:doccheck`, `groma:indexrender`, `groma:researchstatus`, `groma:registry`, `groma:frontmatter`, `groma:linkcheck`, `groma:decisionlinks`, `groma:linkreview`, `groma:speccode`, `groma:taskdocs`, `groma:repoboards`, `groma:retrospective`.

## Requirements

### Requirement: Knowledge docs checked and indexed
`factory index` SHALL check every `.md` doc under `knowledge/` and `architecture/` against the conventions registry and, only when all pass, SHALL rebuild `knowledge/index.md` from their frontmatter.

#### Scenario: Invalid doc
- **WHEN** a doc has a frontmatter key its type does not allow
- **THEN** index prints the doc and the problem, leaves `knowledge/index.md` unchanged and exits non-zero

#### Scenario: Index out of date under check
- **WHEN** `factory index --check` runs and the index would change
- **THEN** it writes nothing and exits non-zero

### Requirement: Research status warnings
Index SHALL warn when a research note's status looks wrong given the decisions and tasks that cite it, and these warnings SHALL NOT fail it.

#### Scenario: Looks stable
- **WHEN** every decision citing a draft note is accepted
- **THEN** index warns that the note looks stable and still exits zero

### Requirement: Labels and changes agree
Index SHALL read the workspace's board, each board in `targets/<repo>/` and each OpenSpec store (the workspace's own and each `targets/<repo>/`) through their JSON commands and report a task label that names no change, repo or known label (`global` is one), suggesting the nearest change name, and an archived change whose slice tasks are not all Done. These SHALL be warnings, and failures under `--check`. Tasks on the workspace's board of a repo at footprint `specs` or `full` SHALL be skipped.

#### Scenario: Typo in a change label
- **WHEN** a task is labelled `pilot2-flight-cor` and the change `pilot2-flight-core` exists
- **THEN** index warns that the label names no change and suggests `pilot2-flight-core`

#### Scenario: Archived too early
- **WHEN** a change is archived while a task labelled with it is To Do
- **THEN** index reports it, and `--check` exits non-zero

#### Scenario: Finished before the repo got its own board
- **WHEN** a finished task on the workspace's board is labelled `pilot` and `add-imu`, and `pilot` moved to `full` with its change `add-imu`
- **THEN** index says nothing about the label

### Requirement: Stores validated
`factory index` SHALL run `openspec validate --all` in each store it reads and SHALL report each invalid spec or change with its store and first error. These SHALL be warnings, and failures under `--check`.

#### Scenario: Invalid spec
- **WHEN** a spec in `targets/app/openspec/` has a requirement with no scenario
- **THEN** index warns naming the store, the spec and the error

#### Scenario: Invalid change under check
- **WHEN** `factory index --check` runs and an active change does not validate
- **THEN** it reports the change and exits non-zero

### Requirement: Finished changes reported
Index SHALL report an active change that has at least one slice task and whose slice tasks are all Done, naming `factory tasks-md <change>` and `openspec archive <change>`. This SHALL be a warning and SHALL NOT fail index, even under `--check`.

#### Scenario: All slices done
- **WHEN** both tasks labelled `login` are Done and change `login` is active
- **THEN** index warns that `login` is ready to archive and names the two commands, and `--check` still passes

#### Scenario: Slice still open
- **WHEN** one task labelled `login` is In Progress
- **THEN** index says nothing about archiving `login`

### Requirement: Decisions line read
For each active and archived change in each store it reads, `factory index` SHALL take the decisions a change builds from the `Decisions:` line that opens the What Changes section of its `proposal.md`. A decision mentioned elsewhere in the proposal SHALL NOT be taken as built by it, and a proposal with no `Decisions:` line SHALL NOT be reported.

#### Scenario: Background mention
- **WHEN** a proposal mentions decision-8 in its Impact section and its `Decisions:` line does not name it
- **THEN** index says nothing about decision-8

### Requirement: Decisions and changes name each other
Index SHALL report a decision on a change's `Decisions:` line whose Related list does not name `change:<name>`, a decision whose Related list names `change:<name>` when that change's `Decisions:` line does not name it, and a decision on a `Decisions:` line that does not exist; an archived decision exists. These SHALL be warnings, and failures under `--check`.

#### Scenario: Decision side missing
- **WHEN** change `referenced-stores` has `Decisions: decision-14` and decision-14's Related list does not name `change:referenced-stores`
- **THEN** index warns naming the decision and the change, and `--check` exits non-zero

#### Scenario: Proposal side missing
- **WHEN** decision-14's Related list names `change:referenced-stores` and that proposal's `Decisions:` line is `none`
- **THEN** index warns naming the decision and the change

#### Scenario: No such decision
- **WHEN** a `Decisions:` line names decision-99 and no decision-99 exists
- **THEN** index warns that the change names a decision that does not exist

#### Scenario: Archived before the board moved
- **WHEN** `pilot`'s archived change `old` has `Decisions: decision-1`, and `.factory/renumbered` says that decision became decision-7, whose Related list names `change:old`
- **THEN** index reports nothing for `old`

### Requirement: Related entries resolve
Index SHALL report a bullet in a decision's Related list whose item has the form of a task ID, a decision ID, `change:<name>`, `spec:<id>` or a `knowledge/` path and names nothing in the workspace. Other entries (free text, URLs, repo names, `groma:` references) SHALL NOT be checked, and neither SHALL a `change:` or `spec:` entry of a decision of a repo at footprint `specs`, whose store the workspace does not read. These SHALL be warnings, and failures under `--check`.

#### Scenario: Typo in a change name
- **WHEN** decision-14's Related list has `change:refrenced-stores` and no such change exists in any store
- **THEN** index warns naming the decision and the entry

#### Scenario: Archived decision
- **WHEN** a Related list has decision-2, which is in the archive of the board
- **THEN** index says nothing about it

#### Scenario: Free text
- **WHEN** a Related bullet is `- the 2026 design review`
- **THEN** index says nothing about it

### Requirement: Map health reported
For each registered repo whose map it can read, index SHALL warn when the repo has no map, unless its doc says `map: none`, and when the map lists a scanner at a version other than the lockfile's. These SHALL be warnings only, even with `--check`, and each SHALL name `factory map <repo>` as the fix.

#### Scenario: No map
- **WHEN** a repo is registered and has no map
- **THEN** index warns and names `factory map <repo>`

#### Scenario: Scanner off the pin
- **WHEN** a repo's map lists `@groma/scanner-csharp` at a version other than the lockfile's
- **THEN** index warns, names `factory map <repo>`, and `factory index --check` still passes

#### Scenario: Workspace's own map
- **WHEN** the workspace has a map at its root that lists a scanner off the lockfile's version
- **THEN** index warns and names `factory map .`; a workspace with no map of its own gets no warning

#### Scenario: Map left out on purpose
- **WHEN** a repo was registered with `--no-map`
- **THEN** index does not warn that it has no map

### Requirement: Review mode lists candidates
`factory index --review` SHALL run the usual checks and then list candidates: items that may be missing a link or be out of date. Candidates SHALL NOT change the exit code, and `factory index --check` SHALL NOT list them. Each candidate SHALL give its kind, the items involved, the reason, and a `factory links` command for each item.

#### Scenario: Candidates do not fail
- **WHEN** `factory index --review` finds candidates and no check fails
- **THEN** it lists them and exits zero

#### Scenario: Check stays quiet
- **WHEN** `factory index --check` runs on the same workspace
- **THEN** it lists no candidates

### Requirement: Review as JSON
`factory index --review --json` SHALL print the candidates as one JSON document, each with `kind`, `items`, `reason` and `look` (the commands to run).

#### Scenario: Agent reads the review
- **WHEN** an agent runs `factory index --review --json`
- **THEN** it gets a JSON array of candidates it can work through one by one

### Requirement: Decisions with no change
Review SHALL list an accepted decision whose Related list names no `change:` and has no `no change:` bullet.

#### Scenario: Process decision recorded
- **WHEN** decision-10's Related list has `- no change: sets how agent text is written`
- **THEN** review does not list decision-10

#### Scenario: Unlinked decision
- **WHEN** an accepted decision's Related list names only tasks
- **THEN** review lists it as a decision with no change

### Requirement: Decision tasks with no decision
Review SHALL list a Done task labelled `decision` that no decision's Related list names.

#### Scenario: Decision never recorded
- **WHEN** TASK-10 is Done, labelled `decision`, and no decision's Related list names TASK-10
- **THEN** review lists TASK-10

### Requirement: Proposals with no Decisions line
Review SHALL list an active or archived change whose proposal has no `Decisions:` line.

#### Scenario: Older proposal
- **WHEN** an archived change's proposal has no `Decisions:` line
- **THEN** review lists the change

### Requirement: Settled guesses
Review SHALL list a `> [!question] Guess` callout, in any `.md` file of the workspace outside `backlog/`, whose text names a task that is now Done.

#### Scenario: Guess outlived its task
- **WHEN** a Guess callout in `docs/distribution.md` names TASK-10 and TASK-10 is Done
- **THEN** review lists the callout with its file and line

### Requirement: Uncited knowledge docs
Review SHALL list a knowledge doc that no task, decision, change proposal or other knowledge doc cites by path. Notices SHALL NOT be listed: nothing is meant to cite them.

#### Scenario: Orphaned research
- **WHEN** `knowledge/research/old-note.md` is cited nowhere
- **THEN** review lists it

#### Scenario: Notice cited nowhere
- **WHEN** `knowledge/notices/linux-only.md` is cited nowhere
- **THEN** review does not list it

### Requirement: Possible requirement changes without a change
Review SHALL list a Done task with no change label whose commits (found by `TASK-<n>` in their messages) touch code that belongs to a capability with a living spec, made after that spec was added. A living spec SHALL name its code as `groma:` elements on a `Code:` line of its Purpose; review SHALL resolve each element, and its children, to files through `groma view`, and SHALL skip a spec with no such line.

#### Scenario: Behaviour changed in the fast lane
- **WHEN** TASK-50 has no change label and its commit edits a file of element `doctorcommand`, which spec `doctor`'s `Code:` line names
- **THEN** review lists TASK-50 with `spec:doctor`

#### Scenario: Commit before the spec
- **WHEN** TASK-8's commit edits the code of `register` before `openspec/specs/register/spec.md` was added
- **THEN** review does not list TASK-8

### Requirement: Tasks with no acceptance criteria reported
Index SHALL warn about each task that is not Done and has no acceptance criteria, naming the task and `backlog task edit <id> --ac`. These SHALL be warnings only, even with `--check`. Tasks labelled `map`, `research`, `prototype`, `grilling`, `task` or `needs-triage` SHALL be skipped.

#### Scenario: Open task with no criteria
- **WHEN** TASK-7 is To Do and has no acceptance criteria
- **THEN** index warns naming TASK-7 and the command that adds one, and `--check` still passes

#### Scenario: Done task
- **WHEN** a Done task has no acceptance criteria
- **THEN** index says nothing about it

#### Scenario: Decision task under a map
- **WHEN** an open task labelled `grilling` has no acceptance criteria
- **THEN** index says nothing about it

### Requirement: Retrospective follow-ups checked
Index SHALL fail on a retrospective whose Findings table has a finding with no `F<n>` follow-up bullet, and on a follow-up whose task or decision ID names nothing in the workspace.

#### Scenario: Missing follow-up
- **WHEN** a retrospective has findings 1 to 3 and follow-ups only for F1 and F2
- **THEN** index names the retrospective and F3, and exits non-zero

#### Scenario: Broken ID
- **WHEN** a follow-up reads `F1: TASK-999` and no TASK-999 exists
- **THEN** index names the retrospective and TASK-999, and exits non-zero

### Requirement: Settled retrospectives reported
Index SHALL warn, without failing even under `--check`, when an `open` retrospective is settled: every finding has a follow-up that exists. Whether the follow-up tasks are Done SHALL NOT matter.

#### Scenario: All follow-ups exist
- **WHEN** an `open` retrospective's follow-ups are a To Do task, a decision and a `no action`
- **THEN** index warns that it looks closed, and `--check` still passes

### Requirement: Notices checked
Index SHALL fail on a notice whose `until:` names no task on the board or no change in the workspace's stores. It SHALL warn, without failing even under `--check`, on a notice body over 300 characters, on more than 10 effectively active notices, and on each inactive notice, naming it as safe to delete. Index SHALL NOT delete a notice.

#### Scenario: Typo in until
- **WHEN** a notice has `until: TASK-4l`
- **THEN** index names the notice and the missing task and exits non-zero

#### Scenario: Ended notice
- **WHEN** a notice's `until:` task is Done
- **THEN** index warns that the notice is inactive and safe to delete, and `--check` still passes

### Requirement: Missing work source reported
For the workspace's own map and the map of each repo at footprint `full` it can read, index SHALL warn when the map lists no work source, naming `groma plugin add backlog` in the map's repo as the fix. It SHALL be a warning only, even with `--check`, and maps of repos at `none` or `specs` SHALL get no such warning.

#### Scenario: Workspace map without the work source
- **WHEN** the workspace's own map lists no work source
- **THEN** index warns, names `groma plugin add backlog`, and `factory index --check` still passes

#### Scenario: Board in the workspace
- **WHEN** a repo at footprint `specs` has a map with no work source
- **THEN** index gives no work-source warning for it

### Requirement: Sources count as citations
Index SHALL count a cites link from a doc's `sources:` as that doc citing the item, using the same rule as `factory links`, and SHALL NOT warn that the cited item does not link back.

#### Scenario: Cited only through sources
- **WHEN** `knowledge/research/b.md` is named only in the `sources:` of `knowledge/research/a.md`
- **THEN** review does not list `b.md` as uncited

#### Scenario: No reverse expected
- **WHEN** a doc's sources cite TASK-7 and TASK-7 does not mention the doc
- **THEN** index raises no warning about it

### Requirement: Spec code on the map
For each living spec in each store it reads, index SHALL warn about each element on the `Code:` line of its Purpose that its groma map does not hold, naming the spec, the element and `factory map`. It SHALL be a warning only, even with `--check`. An element whose map is missing, or cannot be checked because groma is not installed, SHALL NOT be reported.

#### Scenario: Element not on the map
- **WHEN** spec `links` has ``Code: `groma:linkscommand`, `groma:workgraph`.`` and the workspace's map holds only `linkscommand`
- **THEN** index warns naming `spec:links` and `groma:workgraph`, says nothing about `linkscommand`, and `factory index --check` still passes

#### Scenario: Spec in a repo's store
- **WHEN** a spec in `targets/pilot/openspec/` names `groma:motor` on its `Code:` line and the map in `targets/pilot/` does not hold `motor`
- **THEN** index warns naming the spec, its repo and `groma:pilot/motor`

#### Scenario: No map
- **WHEN** a spec names `groma:pilot/motor` and `targets/pilot/` has no map
- **THEN** index gives no such warning about `motor`

#### Scenario: Named outside the Code line
- **WHEN** a spec's Purpose mentions `groma:old-driver` in a sentence and its `Code:` line does not name it
- **THEN** index says nothing about `old-driver`

### Requirement: Missing task documentation reported
Index SHALL warn about each documentation path of a task on the board that names no file or folder, looking in the workspace and, for a task labelled with a repo, in that repo's `targets/` folder and checkout. When the path is inside a change that was archived, it SHALL name `factory relink <change>`. These SHALL be warnings only, even with `--check`. URLs SHALL NOT be checked, nor a task whose repo has no checkout on this machine.

#### Scenario: Change archived
- **WHEN** TASK-1 documents `openspec/changes/add-imu/proposal.md` and `add-imu` was archived
- **THEN** index warns naming TASK-1, the path and `factory relink add-imu`, and `--check` still passes

#### Scenario: File gone
- **WHEN** TASK-2 documents `docs/old.md` and no such file exists
- **THEN** index warns naming TASK-2 and the path

#### Scenario: Repo not on this machine
- **WHEN** TASK-3 is labelled `pilot`, documents `docs/pinout.md`, and this machine has no checkout of `pilot`
- **THEN** index says nothing about it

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

### Requirement: Unassigned tasks reported
On the board of a workspace with at least one registered repo, index SHALL warn about each task that is not Done and is unassigned (`item-ownership`), and about each that has both `global` and a repo's label, naming the labels to add or remove. It SHALL also warn about an open task there whose only repo label is that of a repo with a board in `targets/<repo>/`, naming that folder. None of these SHALL fail `--check`.

#### Scenario: Task on the wrong board
- **WHEN** an open task on the workspace's board has the repo label `api` only, and `targets/api/backlog/` exists
- **THEN** index warns that the task belongs on `api`'s board and names `targets/api/`

#### Scenario: Label forgotten
- **WHEN** a workspace has registered `api` and an open task has the label `ready-for-agent` only
- **THEN** index warns that the task names no repo and is not `global`, and `--check` passes

#### Scenario: No registered repo
- **WHEN** a workspace registers no repo
- **THEN** index reports no unassigned task

#### Scenario: Repo at full
- **WHEN** a task on the board of a repo at `full` has no repo label
- **THEN** index does not report it

#### Scenario: Both labels
- **WHEN** an open task is labelled `global` and `api`
- **THEN** index warns that the two do not combine

### Requirement: Gained origin reported
Index SHALL warn, never failing `--check`, when a repo doc has no `resource:` and the repo's recorded checkout has an `origin`, naming the URL to set.

#### Scenario: Repo pushed to a host
- **WHEN** `notes` was registered with no `origin` and later got one
- **THEN** index names `knowledge/repos/notes.md` and the URL to put in `resource:`

### Requirement: Decision numbers across boards
A number on the line of a repo's change SHALL mean the decision on that repo's board, or the workspace's when that board has none. Where `.factory/renumbered` records that an earlier version recreated the decision, a number in an archived change SHALL mean the decision it became.

#### Scenario: Same number on two boards
- **WHEN** the workspace and `pilot` each have a decision-1, and `pilot`'s change `add-imu` has `Decisions: decision-1`
- **THEN** index compares that change with `pilot`'s decision-1 only
