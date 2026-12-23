# Copilot CLI adapter

Stack specific: this adapter is for GitHub Copilot CLI only, not Copilot's cloud agent or its IDE extensions. Once per machine, after `factory install`:

```sh
factory adapter copilot            # again after an upgrade
factory adapter copilot --remove   # take the hooks and skills out
```

It writes the user's Copilot settings (`~/.copilot/settings.json`, or `$COPILOT_HOME/settings.json`), keeping the previous file as `settings.json.factory-backup`. Checked with Copilot CLI 1.0.129. Early versions, such as 1.0.28, keep their settings in `config.json` and do not read this file: run `copilot update` first.

| Setting | What it does |
|---|---|
| `skillDirectories` | The factory skills (the release's `toolkit/skills/`) and each skill the pinned skills repos publish, one entry each. They run by their bare names: `/factory`, `/factory-<verb>`, `/implement`. An upstream skill the lockfile lists under `forks:` is not listed, so the factory's fork is the only one. |
| `hooks.SessionStart` | `factory hook session-start --json`: in a registered repo, gives the session the workspace's `CLAUDE.md` (or, when the text would be over 10,000 characters, an instruction to read it), the repo doc path and, at footprint `none`, the no-factory-files rule. In a folder outside any repo with registered repos below it, gives the path and the `CLAUDE.md` of their workspace; in any other folder outside a repo and a workspace, a short pointer to each workspace, with no instructions. |
| `hooks.SessionStart` (a second one) | `factory hook repos --json`: in a folder outside any repo with registered repos below it, each repo of their workspace with its footprint and its checkout on this machine, then the other workspaces with repos below the folder. In any other folder, nothing. |
| `hooks.SessionStart` (a third one) | `factory hook notices --json`: the active notices, in a registered repo, inside a listed workspace or in a folder with registered repos below it. In any other folder, nothing. |
| `hooks.PreToolUse` (`Write\|Edit`) | `factory hook guard --json`: in a repo at footprint `none`, refuses new factory files, also in a patch. The command first checks that `factory` is there, since Copilot blocks every edit when a guard cannot run. |

A session started in the workspace needs none of this for its instructions: Copilot reads `CLAUDE.md` itself.

## Differences from Claude Code

- **Skills are folders, not a plugin.** Copilot runs a plugin's skill only as `/<plugin>:<skill>`, so `/factory-grill` would be unknown.
- **Access to the workspace is asked for.** Copilot has no setting that lets every session read a folder. It asks the first time a session in another repo reads the workspace, and can remember the answer for that repo. With `copilot -p`, pass `--add-dir <workspace>`.
- **Slash commands need an interactive session.** `copilot -p "/factory-grill"` sends the words as plain text.
- **Model tiers are not applied.** Every skill runs on the session's model. No shipped skill asks for `fast` or `deep` yet.
- **`factory usage` reads Copilot's session logs, but `factory usage --starts` does not** ([usage-report.md](../../docs/usage-report.md) §4). Sessions of early versions, such as 1.0.28, hold no token counts per call.

As in Claude Code, the guard does not see files a shell command writes, so it is a backstop.

## Checks

`factory doctor` checks, once this has run, that the listed skills are this release's and that the hooks run a program that is there, and warns when a hook this release writes is not in the settings, as after an upgrade. `factory releases` keeps a release these settings name. What was tried, and how: [the research](../../knowledge/research/copilot-cli-adapter.md). The code is `CopilotAdapter` and `HookCommand` in [tools/factory/Factory.Cli](../../tools/factory/Factory.Cli/Commands/).
