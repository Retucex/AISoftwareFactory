## Why

The bootstrap installs the toolkit on macOS and Windows (TASK-41), but three things around it are still Linux only. There is no launcher, so each shell names a release's folder, and an upgrade leaves that path and the hooks stale. `factory releases` refuses to run, so old releases pile up at about 300 MB each. The adapters' hooks are untested on Windows: Copilot's guard uses `test`, which only a POSIX shell has, and a quoted path followed by arguments is no command in PowerShell, which Claude Code uses there when Git Bash is missing.

## What Changes

Decisions: decision-18, decision-22.

- **The launcher on macOS** is `launcher.sh`, as on Linux: install and doctor stop skipping it there.
- **The launcher on Windows** is a copy of the release's `factory.exe` at `~/.local/bin/factory.exe` (decision-22). Run from that folder, the binary picks the release as `launcher.sh` does (the nearest `factory.yml`'s `toolkit:`, else the newest installed, the newest for `factory hook`), runs that release's `factory` with every argument, and returns its exit code. Install prints the PowerShell line that puts the folder on the user's `PATH`. The copy carries a launcher number, so install replaces an older copy and leaves a newer one, as with the script.
- **Hooks on Windows need no POSIX shell.** Claude Code gets the exec form: the program in `command`, the arguments in `args`. Copilot CLI gets a `powershell` command whose guard runs the program only when it is there. Doctor and `factory releases` read both forms.
- **`factory releases` runs on macOS and Windows.** It finds a release's path in settings written with `\` as well as `/`, finds the newest release by its `bin/factory.cmd` on Windows, and deletes read-only files (git's objects) when it removes a release.

## Capabilities

### New Capabilities

### Modified Capabilities

- `install`: writes the launcher on macOS and Windows; the Windows launcher is the binary's copy.
- `doctor`: checks the launcher on every OS.
- `releases`: runs on every OS.
- `hook`: hooks an adapter writes on Windows run with no POSIX shell.

## Impact

- Code: `groma:launcher`, `groma:installcommand`, `groma:doctorcommand`, `groma:adaptercommand` (and the Copilot adapter beside it), `groma:releasescommand`, `groma:releases`, `Program.cs` (launcher mode).
- Docs: `docs/user-guide.md`, `docs/distribution.md` drop their Linux only notes.
- CI: `ci-other-os` runs the launcher, releases and adapter tests on macOS and Windows; the `bootstrap` workflow's Windows and macOS jobs run a bare `factory` after the install.
- Testing: the release choice is one C# function with unit tests that mirror `LauncherTests`' cases for `launcher.sh`. End-to-end, a stand-in release under a temporary home; the binary's copy as the launcher is checked against the AOT build (`FACTORY_BIN`) and by the bootstrap workflow. On Windows the tests run the hook commands the adapters wrote: the exec form directly, the `powershell` one with `powershell -NoProfile -Command`.
- Out of scope: the binary as launcher on macOS or Linux; launchers for `backlog`, `openspec` or `groma`.

> [!question] Guess
> Copilot CLI runs a `powershell` hook in Windows PowerShell or in PowerShell 7, whichever it finds; the docs name neither. The command is written to work in both.
