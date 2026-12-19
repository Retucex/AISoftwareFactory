## ADDED Requirements

### Requirement: Launcher checked
On Linux, doctor SHALL report whether the launcher is at `~/.local/bin/factory` and current, SHALL offer to write a missing or older one, and SHALL warn when another program is there or when `~/.local/bin` is not on `PATH`. None of these SHALL fail doctor, since `factory env` works without the launcher.

#### Scenario: Launcher missing
- **WHEN** doctor runs with `--yes` and there is no launcher
- **THEN** it writes the launcher

#### Scenario: Folder not on PATH
- **WHEN** the launcher is there and `~/.local/bin` is not on `PATH`
- **THEN** doctor warns and prints the line that adds it

### Requirement: Hook command checked
Once an adapter is set up, doctor SHALL fail when a factory hook in the settings runs a file that does not exist, and SHALL warn when it runs a release's own path although the launcher is there, naming the command that fixes it.

#### Scenario: Release removed
- **WHEN** the hooks run a release that is no longer on the machine
- **THEN** doctor fails and names `factory adapter claude-code`

#### Scenario: Hooks from before the launcher
- **WHEN** the launcher is there and the hooks still name a release's folder
- **THEN** doctor warns and names `factory adapter claude-code`
