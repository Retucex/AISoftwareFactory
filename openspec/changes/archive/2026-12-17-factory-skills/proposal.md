## Why

decision-17 makes the factory own the skills that carry its flow, but nothing can ship one. A release carries only the pinned upstream skill repos, and `factory adapter claude-code` installs only those. Nine planned skills wait on this (`/factory`, `/factory-register`, `/factory-footprint`, `/factory-promote`, `/factory-landscape`, `/factory-slice`, `/factory-grill`, `/factory-glossary`, `/factory-retro`), and decision-17's rule that the install leaves out each forked upstream original has no mechanism either. Found while slicing the retrospectives change (TASK-135).

Idea and grilling: [knowledge/ideas/factory-skills.md](../../../knowledge/ideas/factory-skills.md).

## What Changes

Decisions: decision-17.

- **A skills folder.** `skills/` at the repo root is a Claude Code marketplace holding one plugin, `factory`. Each factory skill is `factory-<verb>/SKILL.md` with `name: factory-<verb>` in its frontmatter and `agents/openai.yaml`. The `.claude-plugin/` manifests are committed and labelled Claude Code specific.
- **Install copies it.** `factory install` copies `skills/` into the release's `toolkit/skills/`. Factory skills carry the toolkit's version; the lockfile pins nothing for them.
- **The Claude Code adapter installs it.** It registers the release's `toolkit/skills/` as a `directory` marketplace and enables the `factory` plugin; `--remove` takes both out.
- **Forked originals left out.** `factory.lock.yml` gets a `forks:` list under each skills repo (`grill-with-docs`, `to-tickets`, `domain-modeling` for `mattpocock-skills`, once their forks exist). The adapter writes a permission deny rule `Skill(<plugin>:<skill>)` for each, and `--remove` takes them out.
- **Doctor checks it.** A factory skill missing or older than the release, a listed fork without its deny rule, and an upstream skills plugin installed outside the factory (information only, never removed).
- **Docs.** `GLOSSARY.md` (*Factory skill*, *Fork*, *Upstream skill*: added at grilling); `docs/distribution.md` §1 (`forks:`) and §5 and §6 (how factory skills install, the names); `adapters/claude-code/README.md`; this repo's `CLAUDE.md` (trying a checkout's skills with `claude --plugin-dir`); `docs/user-guide.md`.

> [!note] Checked (TASK-135, Claude Code 2.1.352)
> The bare `/factory-<verb>` works for a plugin skill whose frontmatter sets `name:`, as does `/factory:factory-<verb>`, so the docs use the bare form.

> [!note] Checked (TASK-133, Claude Code 2.1.352)
> A deny rule stops the model from loading a forked original. The original stays in the model's skill list, but with a same-description fork beside it the model picked the fork 3 times in 3, so no filtered copy of upstream is needed.

## Capabilities

### New Capabilities

- `factory-skills`: the skills folder, how the Claude Code adapter installs it, and how forked originals are left out.

### Modified Capabilities

- `install`: copies the skills folder into the release.
- `doctor`: checks factory skills, forks' deny rules and outside installs of upstream skills.

## Impact

- Code: `groma:installcommand` (copy `skills/`), `groma:adaptercommand` (marketplace, plugin, deny rules), `groma:doctorcommand`, the lockfile reader (`forks:`). The release workflow carries `skills/` with the toolkit. Run `tools/factory/factory map .` after adding files.
- Testing: end-to-end tests with a fixture skill: the release holds it, the adapter's settings register it and the deny rules, `--remove` restores the settings, doctor reports each case. Hands-on checks in a real Claude Code session for the two guesses.
- Unblocks: every `Skill:` task (TASK-54 to TASK-60, TASK-126, TASK-127, TASK-132, TASK-139).
- Out of scope: other tools' adapters (TASK-85); model tiers in skill frontmatter (TASK-86); writing any real factory skill.
