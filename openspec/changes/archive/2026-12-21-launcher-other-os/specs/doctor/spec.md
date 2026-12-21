## MODIFIED Requirements

### Requirement: Launcher checked
Doctor SHALL report whether the launcher is at its path (`~/.local/bin/factory`, or `~/.local/bin/factory.exe` on Windows) and current, SHALL offer to write a missing or older one, and SHALL warn when another program is there or when `~/.local/bin` is not on `PATH`. None of these SHALL fail doctor, since `factory env` works without the launcher.

#### Scenario: Launcher missing
- **WHEN** doctor runs with `--yes` and there is no launcher
- **THEN** it writes the launcher

#### Scenario: Folder not on PATH
- **WHEN** the launcher is there and `~/.local/bin` is not on `PATH`
- **THEN** doctor warns and prints the line that adds it
