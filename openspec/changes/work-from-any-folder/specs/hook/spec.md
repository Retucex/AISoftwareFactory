## ADDED Requirements

### Requirement: Session in a folder of repos
In a session started in a folder outside any git repo that holds registered repos (`workspace-lookup`), `factory hook session-start` SHALL print the path of the workspace the folder resolves to and its `CLAUDE.md`, saying that its relative paths resolve against the workspace.

#### Scenario: Parent folder
- **WHEN** a session starts in `~/src`, outside any git repo, and the default workspace registers `~/src/shop`
- **THEN** the hook prints that workspace's path and its instructions

### Requirement: Pointer in any other folder
In a session started in any other folder outside a git repo and outside every listed workspace, `factory hook session-start` SHALL print, for each listed workspace, its folder, its registered repos and the `factory next --workspace <folder>` command. It SHALL say to run `factory work <task>` before a task, and to read the workspace's `CLAUDE.md`, the repo doc and the repo's notices before other work in a repo. It SHALL NOT print instructions or notices.

#### Scenario: Home folder
- **WHEN** a session starts in `~` and two workspaces are listed
- **THEN** both are named with their repos, and neither's `CLAUDE.md` nor any notice is printed

#### Scenario: Inside a workspace
- **WHEN** a session starts in a folder of a listed workspace
- **THEN** no pointer is printed

### Requirement: Repo list hook
`factory hook repos` SHALL print, in a session started in a folder that holds registered repos, each repo of the workspace the folder resolves to with its footprint and its checkout, or that it has none on this machine. It SHALL then name each other workspace with a checkout below the folder, as the pointer does. Elsewhere it SHALL print nothing. Each adapter SHALL write it as a session start hook.

#### Scenario: Two workspaces below the folder
- **WHEN** `~/src` holds repos of the default workspace and of `team`
- **THEN** the hook lists the default workspace's repos with their checkouts, then names `team` with its repos and its `factory next` command

#### Scenario: In a registered repo
- **WHEN** a session starts in a registered repo
- **THEN** the hook prints nothing

### Requirement: Context within the output limit
When what `factory hook session-start` would print is over 10,000 characters, it SHALL print the rest of the context and, in place of the text of the workspace's `CLAUDE.md`, its path and an instruction to read the whole file before anything else. With the `CLAUDE.md` that `factory init` writes, it SHALL print the text.

#### Scenario: Long instructions
- **WHEN** a workspace's `CLAUDE.md` is 12,000 characters long and a session starts in a repo it registers
- **THEN** the output is under 10,000 characters, names the repo doc and the footprint, and says to read that file

#### Scenario: Instructions as shipped
- **WHEN** a session starts in a repo at `none` of a workspace whose `CLAUDE.md` is as `factory init` wrote it
- **THEN** the hook prints its whole text

## MODIFIED Requirements

### Requirement: Session start prints the workspace context
In a session started in a registered repo, `factory hook session-start` SHALL print the workspace's path, the repo doc, the repo's footprint and, when the workspace has a `CLAUDE.md`, its text (when it fits the output limit), saying that its relative paths resolve against the workspace. The repo SHALL be found by matching its `origin` URL with the `resource:` of the repo docs in the workspaces listed on the machine, its SSH and HTTPS forms counting as equal.

#### Scenario: Registered repo
- **WHEN** a session starts in a clone whose `origin` is `git@github.com:acme/app.git`, and a listed workspace's repo doc has `resource: https://github.com/acme/app`
- **THEN** the hook prints the workspace's path, that repo doc, its footprint and the workspace's `CLAUDE.md`

#### Scenario: Workspace without instructions
- **WHEN** the workspace that registers the repo has no `CLAUDE.md`
- **THEN** the hook still prints the workspace, the repo doc and the footprint

### Requirement: Hooks never stop unrelated work
In a repo nobody registered, in a repo with no `origin`, on a machine with no workspace listed, and on any error in reading the event, the repo or the workspace, every hook SHALL print nothing and exit 0. A hook name that does not exist SHALL be an error.

#### Scenario: Unregistered repo
- **WHEN** a session starts, or writes `openspec/config.yaml`, in a repo no listed workspace registers
- **THEN** the hook prints nothing and exits 0

#### Scenario: Unreadable event
- **WHEN** the event on stdin is not valid JSON
- **THEN** the hook exits 0
