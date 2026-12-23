# hook Specification

## Purpose

The Claude Code hooks, run as `factory hook <name>`, that bring the workspace context into a session started in a registered repo, and keep factory files out of a repo at footprint `none` (decision-5, decision-9). The hook that prints notices is specified in `notices`.

Code: `groma:hookcommand`.

## Requirements

### Requirement: Session start prints the workspace context
In a session started in a registered repo, `factory hook session-start` SHALL print the workspace's path, the repo doc, the repo's footprint and, when the workspace has a `CLAUDE.md`, its text (when it fits the output limit), saying that its relative paths resolve against the workspace. The repo SHALL be found as `repo-lookup` says.

#### Scenario: Registered repo
- **WHEN** a session starts in a clone whose `origin` is `git@github.com:acme/app.git`, and a listed workspace's repo doc has `resource: https://github.com/acme/app`
- **THEN** the hook prints the workspace's path, that repo doc, its footprint and the workspace's `CLAUDE.md`

#### Scenario: Workspace without instructions
- **WHEN** the workspace that registers the repo has no `CLAUDE.md`
- **THEN** the hook still prints the workspace, the repo doc and the footprint

### Requirement: Footprint none rule
When the repo is at footprint `none`, the session-start hook SHALL also say that no factory file (specs, tasks, glossary, ADRs, skill config) is written in the repo, that they go in the workspace, and that only `.git/info/exclude` may change.

#### Scenario: Repo at none
- **WHEN** a session starts in a repo registered at `none`
- **THEN** the rule is printed before the workspace's instructions

#### Scenario: Repo at full
- **WHEN** a session starts in a repo registered at `full`
- **THEN** the rule is not printed

### Requirement: Guard refuses new factory files
`factory hook guard` SHALL refuse a file edit, with exit code 2 and the reason on stderr, when it would add a factory file to a repo registered at footprint `none`. Factory files are, from the repo root, everything under `openspec/`, `backlog/`, `groma/`, `docs/adr/` and `docs/agents/`, and `GLOSSARY.md`, `CONTEXT.md` and `CONTEXT-MAP.md`. The reason SHALL name the file, the workspace and the repo doc. Every other edit SHALL be let through.

#### Scenario: New factory file
- **WHEN** a session writes `docs/adr/0001-x.md` in a repo at `none`
- **THEN** the guard exits 2 and names the file and the workspace to write it in

#### Scenario: File the team tracks
- **WHEN** the repo at `none` already tracks `GLOSSARY.md` in git and a session edits it
- **THEN** the guard lets the edit through

#### Scenario: Same name in a subfolder
- **WHEN** a session writes `lib/GLOSSARY.md` in a repo at `none`
- **THEN** the guard lets it through

#### Scenario: Repo at specs or full
- **WHEN** a session writes `openspec/changes/x/proposal.md` in a repo at `full`
- **THEN** the guard lets it through

### Requirement: Hooks never stop unrelated work
In a repo nobody registered, on a machine with no workspace listed, and on any error in reading the event, the repo or the workspace, every hook SHALL print nothing and exit 0. A hook name that does not exist SHALL be an error.

#### Scenario: Unregistered repo
- **WHEN** a session starts, or writes `openspec/config.yaml`, in a repo no listed workspace registers
- **THEN** the hook prints nothing and exits 0

#### Scenario: Unreadable event
- **WHEN** the event on stdin is not valid JSON
- **THEN** the hook exits 0

### Requirement: Hooks outlive an upgrade
When the launcher is on the machine, an adapter SHALL write hooks that run it, so they name no release. For a hook the launcher SHALL run the newest installed release, whatever the folder's `factory.yml` names, and SHALL exit 0 with no output when no release is installed.

#### Scenario: New release installed
- **WHEN** a person installs a newer release after the adapter was set up
- **THEN** the same hook commands run the newer release

#### Scenario: Workspace on an older version
- **WHEN** a session starts in a workspace whose `factory.yml` names an older release
- **THEN** the hook runs the newest installed release

### Requirement: Hooks run on Windows with no POSIX shell
On Windows, an adapter SHALL write hooks that run whether or not Git Bash is installed: for Claude Code, the program in `command` and its arguments in `args`; for Copilot CLI, a `powershell` command. Copilot's guard SHALL pass when its program is not on the machine. Doctor and `factory releases` SHALL read the program of a hook in either form.

#### Scenario: Claude Code without Git Bash
- **WHEN** `factory adapter claude-code` runs on Windows
- **THEN** each factory hook has the launcher (or the release's binary) in `command` and `hook` and its subcommand in `args`, and running that program with those arguments gives the hook's output

#### Scenario: Copilot guard with the program gone
- **WHEN** on Windows the program Copilot's guard names has been deleted and the guard's `powershell` command runs
- **THEN** it exits 0

#### Scenario: Doctor reads the exec form
- **WHEN** the Claude Code hooks are in exec form and their program does not exist
- **THEN** doctor fails and names `factory adapter claude-code`

### Requirement: Output as JSON
With `--json`, `factory hook session-start` and `factory hook notices` SHALL print the same text as one JSON object, `{"additionalContext": "<text>"}`, for AI tools that read a hook's output only as JSON. When there is no text they SHALL print nothing. With `--json`, `factory hook guard` SHALL also give a refusal on stdout, as `{"permissionDecision": "deny", "permissionDecisionReason": "<reason>"}`, and keep its exit code.

#### Scenario: Registered repo
- **WHEN** `factory hook session-start --json` runs for a session in a registered repo
- **THEN** its output is one JSON object whose `additionalContext` is what the hook prints without `--json`

#### Scenario: Nothing to say
- **WHEN** `factory hook notices --json` runs in a repo no workspace registers
- **THEN** it prints nothing and exits 0

#### Scenario: Refusal explained
- **WHEN** `factory hook guard --json` refuses a file
- **THEN** stdout holds the reason, naming the file and the workspace to write it in, and the exit code is 2

### Requirement: Guard reads each tool's edits
The guard SHALL find the edited files in the event's `file_path`, `notebook_path` or `path`, and in the files a patch adds, updates or moves to. It SHALL refuse the edit when any of them is a factory file the guard refuses.

#### Scenario: Path key
- **WHEN** the event's tool input is `{"path": "docs/adr/0002-x.md"}` in a repo at `none`
- **THEN** the guard exits 2

#### Scenario: Patch with one factory file
- **WHEN** a patch adds `src/a.c` and `openspec/changes/x/proposal.md` in a repo at `none`
- **THEN** the guard exits 2 and names `openspec/changes/x/proposal.md`

#### Scenario: Patch that deletes
- **WHEN** a patch only deletes `docs/adr/0009-draft.md`
- **THEN** the guard lets it through

### Requirement: Session in a folder of repos
In a session started in a folder outside any git repo that holds registered repos (`workspace-lookup`), `factory hook session-start` SHALL print the path of the workspace the folder resolves to and its `CLAUDE.md`, saying that its relative paths resolve against the workspace.

#### Scenario: Parent folder
- **WHEN** a session starts in `~/src`, outside any git repo, and the default workspace registers `~/src/shop`
- **THEN** the hook prints that workspace's path and its instructions

### Requirement: Pointer in any other folder
In a session started in any other folder outside a git repo and outside every workspace, `factory hook session-start` SHALL print, for each listed workspace, its folder, its registered repos and the `factory next --workspace <folder>` command. It SHALL say to run `factory work <task>` before a task, and to read the workspace's `CLAUDE.md`, the repo doc and the repo's notices before other work in a repo. It SHALL NOT print instructions or notices.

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
