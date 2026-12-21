# releases Specification

## Purpose

Show which toolkit releases a machine holds and what uses each, and remove the ones nothing uses, each only when a person agrees.

Code: `groma:releasescommand`, `groma:releases`.

## Requirements

### Requirement: Installed releases listed
`factory releases` SHALL list each installed release in the factory data folder, newest first by number, with its version, its size, and each thing that uses it, workspaces by path. It SHALL change nothing. It SHALL run on Linux, macOS and Windows.

#### Scenario: One used, one not
- **WHEN** releases 0.4.0 and 0.10.0 are installed, a listed workspace names 0.10.0, and a person runs `factory releases`
- **THEN** 0.10.0 comes first with its size and that workspace's path, and 0.4.0 follows with its size, marked unused

#### Scenario: Size of a release with links
- **WHEN** a release holds a link to a folder outside it
- **THEN** its size leaves out what the link points at

#### Scenario: Windows paths
- **WHEN** on Windows the AI tool's settings name `C:\Users\me\.local\share\factory\0.4.0\bin\factory.cmd`
- **THEN** 0.4.0 is in use, and the list names the settings file

### Requirement: Only release folders are offered
The command SHALL treat as a release only a folder that is not a link, is named as a version, and holds a `toolkit/factory.lock.yml` naming that same version. It SHALL never offer anything else in the data folder, and SHALL name a version-named entry it leaves alone, with the reason.

#### Scenario: Stores folder
- **WHEN** the data folder holds `stores/` with clones
- **THEN** it is neither listed nor offered

#### Scenario: A version-named folder that is no release
- **WHEN** the data folder holds `0.3.0` with no lockfile in it, or `0.3.0` is a link
- **THEN** the command says it leaves it alone and why, and never offers it

### Requirement: A release in use is never offered
A release SHALL count as in use when a workspace names it (in `factory.yml` or its `CLAUDE.md`; the listed workspaces and the one the command runs in), when it is the running factory's version or holds the running binary, or when this shell's `PATH` has it.

#### Scenario: Workspace on an old release
- **WHEN** a listed workspace's `factory.yml` names 0.4.0 and a person runs `factory releases --remove`
- **THEN** 0.4.0 is not offered, and the list shows that workspace beside it

#### Scenario: The running version
- **WHEN** the factory that runs is 0.4.0 and no workspace names it
- **THEN** 0.4.0 is not offered

### Requirement: Hooks and the launcher keep their release
A release SHALL count as in use when the AI tool's user-level settings name its folder, when it is the newest one the launcher can run, when the file or link at the launcher's path names it, or when a link in the data folder points into it.

#### Scenario: Hooks from before the launcher
- **WHEN** Claude Code's settings hold a hook that runs a program in release 0.4.0
- **THEN** 0.4.0 is not offered, and the list names the settings file

#### Scenario: Newest release
- **WHEN** no workspace names the newest installed release
- **THEN** it is not offered, since the launcher runs it outside a workspace

### Requirement: Nothing removed while in doubt
When the workspace list, a listed workspace's `factory.yml` or the AI tool's settings cannot be read, or a workspace names no toolkit version, the command SHALL name each such problem and its fix, SHALL NOT call any release unused, and with `--remove` SHALL remove nothing and exit non-zero.

#### Scenario: Listed workspace gone
- **WHEN** the machine's list names a folder that has no `factory.yml`
- **THEN** `factory releases` says so and names the list file, and `factory releases --remove` asks nothing and removes nothing

### Requirement: Each removal needs a person's yes
`factory releases --remove` SHALL ask about each unused release on its own and SHALL remove only those answered yes. Without a terminal it SHALL remove nothing and, when a release is unused, exit non-zero. After a yes it SHALL check again that the release is unused before removing it.

#### Scenario: One yes, one no
- **WHEN** 0.2.0 and 0.3.0 are unused and the person answers no to 0.3.0 and yes to 0.2.0
- **THEN** 0.2.0 is removed, 0.3.0 stays, and the command says what it did

#### Scenario: No terminal
- **WHEN** `factory releases --remove` runs with its input or output redirected, even with `y` as input
- **THEN** nothing is removed and it says a terminal is needed

### Requirement: Removal stays inside the release
Removing a release SHALL delete its folder, read-only files included, and nothing a link in it points at. A removal that fails partway SHALL leave no folder named as a version, and SHALL name what is left to delete.

#### Scenario: Link out of a release
- **WHEN** a removed release holds a link to a folder outside it
- **THEN** the link is gone and that folder and its files are unchanged

#### Scenario: Read-only files
- **WHEN** a release holds a skills clone whose git objects are read-only
- **THEN** the release is removed whole

#### Scenario: Files that cannot be deleted
- **WHEN** part of the release cannot be deleted
- **THEN** the command fails, names the folder that is left, and the next `factory releases` no longer lists that version as installed
