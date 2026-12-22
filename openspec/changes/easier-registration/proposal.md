## Why

Someone with a folder of repos registers them one at a time. A repo with no `origin` registers, then is not recognised: `next` calls it unregistered, and the hooks and the guard ignore it. A repo at `none` always gets a `.groma` link and an exclude line, even when the person wants no trace in it ([the idea](../../../knowledge/ideas/easier-registration.md), settled with the owner on 2026-12-22).

## What Changes

Decisions: decision-23.

- **One lookup finds the registered repo a folder is in.** By `origin` where there is one, else by the checkout recorded on this machine, worktrees included. The hooks, the guard and every command use it. This builds point 4 of decision-23.
- **Registering again records a new path.** `factory register <path> --name <repo>` on a registered repo only records the checkout. It takes a repo with the same `origin`, or one with none when the recorded checkout is gone, so a name is never moved to a different project that is still there. A second machine uses the same command. `factory map` was ruled out for this: it would create the map `--no-map` left out.
- **`factory register --all <folder>`** offers the unregistered git repos below the folder in a checklist with nothing ticked, since such a folder also holds other people's projects. Without a terminal it only lists them; `--yes` registers them all. All get footprint `none`.
- **`--no-map`** leaves a repo at `none` untouched. The default keeps the map: agents read less code with it, and git never shows the link. The repo doc records the choice in a new key, `map: none`, because `factory map` with no repo would otherwise create the map on its next run. Naming the repo, `factory map <repo>`, creates it and drops the key.

> [!question] Guess
> The key `map: none`, and how a person changes their mind, were settled while writing this, not with the owner.

## Capabilities

### New Capabilities

- `repo-lookup`: how commands and hooks find the registered repo a folder is in.

### Modified Capabilities

- `register`: `--all`, `--no-map`, and recording a checkout again.
- `hook`: uses the lookup, so repos with no `origin` get their context.
- `map`: uses the lookup, and leaves alone a repo registered with no map.
- `index`: a repo registered with no URL that has gained an `origin`; no warning for a map left out on purpose.

## Impact

- Code: `groma:repos`, `groma:machine`, `groma:registercommand`, `groma:hookcommand`, `groma:noticescommand`, `groma:nextcommand`, `groma:indexcommand`, `groma:mapcommand`, `groma:tasksmdcommand`, `groma:maphealth`.
- Docs: `docs/user-guide.md` §3, `docs/conventions.md` §2.3 and §4 (the key `map`, added before it is used), `docs/distribution.md` §5, `templates/repo.md`, `skills/factory-register`.
- Order: its text for `hook` starts from `work-from-any-folder`'s. Archive it after that one.
- Testing: end to end through the commands with real git repos: one with no `origin`, one of its worktrees, one moved; `--all` on a folder that also holds a workspace and a nested repo.
- Out of scope: a map folder outside the repo, which waits on groma (TASK-7); moving a repo from `full` back to `none` (TASK-81).
