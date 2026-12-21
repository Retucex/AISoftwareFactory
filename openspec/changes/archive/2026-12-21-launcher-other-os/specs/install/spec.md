## MODIFIED Requirements

### Requirement: Launcher written
`factory install` SHALL write the launcher to `~/.local/bin/factory` (on Windows `~/.local/bin/factory.exe`, a copy of the release's binary) and SHALL bring an older launcher up to date. It SHALL leave any other file or link at that path as it is and say so. When `~/.local/bin` is not on `PATH`, install SHALL print the line that adds it, for PowerShell on Windows.

#### Scenario: Fresh install
- **WHEN** a person runs `factory install` and there is no launcher
- **THEN** the launcher is there, runnable, and install says it wrote it

#### Scenario: Someone else's factory
- **WHEN** the launcher's path holds another program, or a link
- **THEN** install leaves it unchanged, warns, and still succeeds

#### Scenario: Older release installed again
- **WHEN** the launcher on the machine is newer than the one this release holds
- **THEN** install leaves it

#### Scenario: Windows
- **WHEN** a person runs `factory install` on Windows and `~/.local/bin` is not on `PATH`
- **THEN** `~/.local/bin/factory.exe` is there and install prints the PowerShell line that adds the folder to the user's `PATH`

### Requirement: Launcher picks the release
The launcher SHALL run the `factory` of the release that the nearest `factory.yml`, in the current folder or above, names as `toolkit:`, passing every argument and returning its exit code. With no such file it SHALL run the newest installed release, comparing versions by number. When the named release is not installed it SHALL run nothing, SHALL print how to install that version, and SHALL exit non-zero. The Windows launcher SHALL choose as the script does.

#### Scenario: In a workspace
- **WHEN** releases 0.5.0 and 0.10.0 are installed and a person runs `factory version` in a subfolder of a workspace whose `factory.yml` says `toolkit: 0.5.0`
- **THEN** release 0.5.0 runs

#### Scenario: Elsewhere
- **WHEN** the same person runs `factory version` in a folder with no `factory.yml` above
- **THEN** release 0.10.0 runs

#### Scenario: Version not installed
- **WHEN** `factory.yml` names 0.11.0 and it is not installed
- **THEN** the launcher prints the commands that install 0.11.0 and exits non-zero

#### Scenario: Exit code on Windows
- **WHEN** the Windows launcher runs a release whose `factory` exits 3
- **THEN** the launcher exits 3
