## MODIFIED Requirements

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
