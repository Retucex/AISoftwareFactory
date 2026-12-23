# notices Specification

## Purpose

Carry short, temporary instructions into every session until they end: the notice doc and its effective status, the `factory notices` command, and the session-start hook that prints them (docs/conventions.md §4.3).

Code: `groma:notices`, `groma:noticescommand`, `groma:hookcommand`.

## Requirements

### Requirement: Notice docs
A notice SHALL be an OKF doc in the workspace's `knowledge/notices/` with `type: notice`, a `title`, `status` (`active` or `inactive`) and a body that is the instruction. It MAY have `until:` (a task ID, or `change:<name>`), `expires:` (an ISO date) and `repos:` (a list of repo doc names).

#### Scenario: Valid notice
- **WHEN** `knowledge/notices/linux-only.md` has `type: notice`, a title, `status: active`, `until: TASK-41` and a body
- **THEN** `factory index` accepts it

### Requirement: Effective status
A notice SHALL be active only when its `status` is `active`, no `until:` task is Done, no `until:` change is archived, and no `expires:` date has passed. Otherwise it SHALL be inactive, with the reason: switched off, task done, change archived, or expired. An `until:` that names no task or change SHALL leave the notice active.

#### Scenario: Task done
- **WHEN** a notice has `status: active` and `until: TASK-41`, and TASK-41 is Done
- **THEN** the notice is inactive with the reason `TASK-41 done`

#### Scenario: Expired
- **WHEN** a notice has `expires: 2027-03-01` and today is 2027-03-02
- **THEN** the notice is inactive with the reason `expired 2027-03-01`

#### Scenario: No end condition
- **WHEN** a notice has `status: active` and neither `until:` nor `expires:`
- **THEN** the notice stays active until it is deactivated

### Requirement: Active notices printed
`factory notices` SHALL print the active notices that apply where it runs, each as its title and body. In a registered repo these SHALL be the notices whose `repos:` is empty or names that repo; in the workspace, every active notice, those with `repos:` labelled by their repos. It SHALL never print an inactive notice.

#### Scenario: Narrowed to another repo
- **WHEN** `factory notices` runs in the registered repo `app`, and an active notice has `repos: [site]`
- **THEN** that notice is not printed

### Requirement: Notices header
Above the notices, `factory notices` SHALL print a header saying that notices take precedence over the workspace and repo instructions while active, and that an agent hearing the owner repeat a temporary rule proposes a notice and writes it only after the owner agrees. When no notice applies it SHALL print nothing, header included.

#### Scenario: Nothing active
- **WHEN** every notice is inactive
- **THEN** `factory notices` prints nothing and exits zero

### Requirement: All notices listed
`factory notices list --all` SHALL list every notice with its effective status, its reason when inactive, and what it waits on when active (`TASK-41`, `change:<name>`, a date, or `none`).

#### Scenario: Mixed notices
- **WHEN** one notice is active with `until: TASK-41` and one was deactivated
- **THEN** the list shows `active` with `TASK-41` and `inactive` with `switched off`

### Requirement: Notices managed through the command
`factory notices add` SHALL write a new notice doc from a title, a body and the optional keys; `activate <id>` and `deactivate <id>` SHALL set its `status`; `rm <id>` SHALL delete its file. `activate` SHALL refuse a notice whose end condition is met, naming the `until:` or `expires:` to change. Notices edited by hand SHALL work the same.

#### Scenario: Activate an ended notice
- **WHEN** a person runs `factory notices activate linux-only` and its `until:` task is Done
- **THEN** the command changes nothing, names `until: TASK-41`, and exits non-zero

### Requirement: Session start loads notices
A `SessionStart` hook SHALL print the `factory notices` output in a session started in a registered repo, inside a listed workspace, or in a folder outside any repo that holds registered repos (`workspace-lookup`). Anywhere else it SHALL print nothing, and on any error it SHALL let the session go on.

The hook SHALL be separate from the one that prints the workspace context, so that a context over the output limit for one hook never hides a notice.

#### Scenario: Session in the workspace
- **WHEN** a session starts inside a workspace listed on the machine, and one notice is active
- **THEN** the hook prints the header and that notice

#### Scenario: Unregistered repo
- **WHEN** a session starts in a repo no workspace registers
- **THEN** the hook prints nothing

#### Scenario: Folder of repos
- **WHEN** a session starts in `~/src`, which holds registered repos, and one active notice has `repos: [shop]`
- **THEN** the hook prints that notice, labelled `shop`

#### Scenario: Home folder
- **WHEN** a session starts in `~` and a notice is active
- **THEN** the hook prints nothing
