## ADDED Requirements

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
