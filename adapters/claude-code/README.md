# Claude Code adapter

Stack specific: this adapter is for Claude Code only. Once per machine, after `factory install`:

```sh
factory adapter claude-code            # again after factory init or an upgrade
factory adapter claude-code --remove   # take the hooks, skills and deny rules out
```

It writes the user's Claude Code settings (`~/.claude/settings.json`, or `$CLAUDE_CONFIG_DIR/settings.json`), keeping the previous file as `settings.json.factory-backup`:

| Setting | What it does |
|---|---|
| `extraKnownMarketplaces`, `enabledPlugins` | The factory skills (the release's `toolkit/skills/`) become the `directory` marketplace `factory` with its plugin `factory` enabled; they run as `/factory-<verb>` (or `/factory:factory-<verb>`). Each skills repo in the release that is a Claude Code plugin marketplace (today `mattpocock-skills`, at its pinned sha) becomes a `directory` marketplace with its plugins enabled. Skills show as `mattpocock-skills:<skill>`. Claude Code installs them on the first session. |
| `permissions.deny` | `Skill(<plugin>:<skill>)` for each upstream skill the lockfile lists under `forks:`, so the model uses the factory's fork instead of the original. `--remove` takes these out and keeps your own deny rules. |
| `hooks.SessionStart` | `factory hook session-start`: in a repo some workspace registered, prints that workspace's `CLAUDE.md` (or, when the output would be over 10,000 characters, an instruction to read it), the repo doc path and, at footprint `none`, the no-factory-files rule. In a folder outside any repo with registered repos below it, prints the path and the `CLAUDE.md` of their workspace; in any other folder outside a repo and a workspace, a short pointer to each workspace, with no instructions. |
| `hooks.SessionStart` (a second one) | `factory hook repos`: in a folder outside any repo with registered repos below it, prints each repo of their workspace with its footprint and its checkout on this machine, then names the other workspaces with repos below the folder. In any other folder, nothing. |
| `hooks.SessionStart` (a third one) | `factory hook notices`: in a registered repo, inside a listed workspace or in a folder with registered repos below it, prints the active notices. In any other folder, nothing. |
| `hooks.PreToolUse` (`Write\|Edit\|MultiEdit\|NotebookEdit`) | `factory hook guard`: in a repo at footprint `none`, refuses a new file under `openspec/`, `backlog/`, `groma/`, `docs/adr/`, `docs/agents/`, or a root `GLOSSARY.md`, `CONTEXT.md`, `CONTEXT-MAP.md`. Files the team already tracks in git stay editable. |
| `permissions.additionalDirectories` | Each workspace in the machine list, so sessions can read it. `--remove` leaves these. |

## Model tiers

A factory skill or subagent asks for a tier, never a model ([conventions.md](../../docs/conventions.md) §4.4). [`tiers.json`](tiers.json) maps them to Claude Code's models, as aliases, so a new model version needs no change here:

| Tier | Model |
|---|---|
| `fast` | `haiku` |
| `default` | none written: the session's own model |
| `deep` | `opus` |

The adapter writes `model: <model>` under `tier` in the release's copy of a definition (`toolkit/skills/`), and `--remove` takes it out. `tiers: claude-code:` in the default workspace's `factory.yml` changes the mapping; run the adapter again after editing it. A model is an alias or a full name.

| Definition | Tier applied? |
|---|---|
| A subagent (`agents/*.md` in the plugin) | Yes, through its [`model` field](https://code.claude.com/docs/en/sub-agents#choose-a-model): an alias, a full model ID or `inherit`. Claude can still pass another model when it starts the subagent. |
| A skill with `context: fork` | Yes: its [`model` field](https://code.claude.com/docs/en/skills#frontmatter-reference) becomes the model of the subagent it runs in. |
| Any other skill | No. There the field changes the model of the person's own turn when they type `/name`, and does nothing when Claude loads the skill. The adapter names the skill and leaves it on the session's model. |

The person keeps the last word: `CLAUDE_CODE_SUBAGENT_MODEL` with `CLAUDE_CODE_SUBAGENT_MODEL_FORCE=1` puts every subagent on one model. `CLAUDE_CODE_SUBAGENT_MODEL` alone does not override a definition's model. No shipped skill asks for `fast` or `deep` yet.

## Checks

`factory doctor` checks what this wrote (distribution.md §3): the factory skills registered from this release, a deny rule for each fork, the tiers applied, a warning for a hook this release writes that is not in the settings, as after an upgrade, and, as information only, an upstream skills plugin also installed from another marketplace. The hooks run the launcher, `~/.local/bin/factory`, which runs the newest installed release, so an upgrade leaves them as they are; without a launcher they name the release's own binary. They match repos by `origin` URL against each workspace's `knowledge/repos/` docs, and do nothing in a repo nobody registered; outside a repo they go by the checkouts recorded on the machine. Why: [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md) and [distribution.md](../../docs/distribution.md) §5. The code is `AdapterCommand` and `HookCommand` in [tools/factory/Factory.Cli](../../tools/factory/Factory.Cli/Commands/).

> [!question] Guess
> The guard does not see Bash redirects, so it is a backstop for the session hook, not a fence. And an upgrade moves the marketplace to the new release's folder: whether Claude Code then refreshes its plugin cache on its own, or needs `/plugin` to update it, is not yet checked (TASK-5).
