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
| `hooks.SessionStart` | `factory hook session-start`: in a repo some workspace registered, prints that workspace's `CLAUDE.md`, the repo doc path and, at footprint `none`, the no-factory-files rule. |
| `hooks.SessionStart` (a second one) | `factory hook notices`: in a registered repo or a session started inside a listed workspace, prints the active notices. |
| `hooks.PreToolUse` (`Write\|Edit\|MultiEdit\|NotebookEdit`) | `factory hook guard`: in a repo at footprint `none`, refuses a new file under `openspec/`, `backlog/`, `groma/`, `docs/adr/`, `docs/agents/`, or a root `GLOSSARY.md`, `CONTEXT.md`, `CONTEXT-MAP.md`. Files the team already tracks in git stay editable. |
| `permissions.additionalDirectories` | Each workspace in the machine list, so sessions can read it. `--remove` leaves these. |

`factory doctor` checks what this wrote (distribution.md §3): the factory skills registered from this release, a deny rule for each fork, and, as information only, an upstream skills plugin also installed from another marketplace. The hooks run the launcher, `~/.local/bin/factory`, which runs the newest installed release, so an upgrade leaves them as they are; without a launcher they name the release's own binary. They match repos by `origin` URL against each workspace's `knowledge/repos/` docs, and do nothing in a repo nobody registered. Why: [decision-5](../../backlog/decisions/decision-5%20-%20Claude-Code-sessions-get-the-workspace-context-from-a-user-level-hook.md) and [distribution.md](../../docs/distribution.md) §5. The code is `AdapterCommand` and `HookCommand` in [tools/factory/Factory.Cli](../../tools/factory/Factory.Cli/Commands/).

> [!question] Guess
> The guard does not see Bash redirects, so it is a backstop for the session hook, not a fence. And an upgrade moves the marketplace to the new release's folder: whether Claude Code then refreshes its plugin cache on its own, or needs `/plugin` to update it, is not yet checked (TASK-5).
