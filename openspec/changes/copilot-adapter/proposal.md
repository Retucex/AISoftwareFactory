## Why

The factory has one adapter, Claude Code. A person who works in GitHub Copilot CLI gets none of it: no `/factory` skills, no workspace context in a product repo, and nothing that stops factory files at footprint `none`. The owner asked on 2026-12-21 for the factory to be usable from Copilot CLI. What Copilot CLI 1.0.129 does was tried hands-on ([research](../../../knowledge/research/copilot-cli-adapter.md)).

## What Changes

Decisions: none.

- **`factory adapter copilot [--remove]`** writes the user's Copilot settings (`~/.copilot/settings.json`, or under `COPILOT_HOME`), as `factory adapter claude-code` does for Claude Code, and touches nothing else in them.
- **Skills by folder, not as a plugin.** Copilot runs a plugin's skill only as `/<plugin>:<skill>`, and every skill and doc names `/factory-<verb>`. So the adapter lists the factory's skills folder and each published upstream skill in `skillDirectories`, which keeps bare names. A forked original is left out by not listing it.
- **The same hooks, as JSON.** Copilot reads a session hook's output only as `{"additionalContext": ...}`, so `factory hook session-start` and `factory hook notices` get `--json`. So does `factory hook guard`: without it the model learns only that the hook exited with code 2.
- **The guard reads Copilot's edits**: the `path` key, and the files an `apply_patch` text names. Copilot blocks every edit when a guard's program is missing, so the hook command first checks that it is there.
- **Doctor and `factory releases`** cover the Copilot settings as they do Claude Code's.
- **Usage.** `factory usage` reads Copilot's session logs into the same rows.

## Capabilities

### New Capabilities

- `copilot-adapter`: sets up Copilot CLI: skills, session context, notices, guard, removal, and doctor's checks.

### Modified Capabilities

- `hook`: JSON output, and the guard over other tools' ways of naming a file.

## Impact

- Code: `groma:adaptercommand`, `groma:hookcommand`, `groma:doctorcommand`, `groma:releases`, and a new Copilot adapter beside them.
- Docs: `adapters/copilot/README.md`, `docs/user-guide.md`, `docs/distribution.md` §3, §5 and §6, `README.md`; `docs/usage-report.md` with the usage slice.
- Compatibility: Claude Code's settings and hook commands stay as they are.
- Testing: end to end through the commands with a throwaway home, as `AdapterTests` does, and a run of the real Copilot CLI against a mock model before each slice closes.
- Limits: Copilot has no user-level setting for read access to the workspace, so it asks once per repo; `--add-dir` covers `-p` runs. Slash commands need an interactive session.
- Out of scope: model tiers (no shipped definition asks for one), a bench adapter, Copilot's cloud agent and the IDE extensions.
