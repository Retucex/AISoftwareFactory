## Why

How software is tested, released and operated differs from team to team, and an operator has no place to say how theirs works. An agent that reaches those stages guesses, or stops at archiving the change. [decision-21](../../../backlog/decisions/decision-21%20-%20An-operator-playbook-says-what-the-factory-does-in-test-release-and-operate.md) leaves these stages to the operator, who describes them in a playbook. This change gives the playbook a place, makes agents follow it, and adds an opt-in guide that writes one.

## What Changes

Decisions: decision-21.

- **The file.** `playbook.md`, in the operator's own words, linking whatever they want used: skills, scripts, CI jobs, docs. It has no schema and no frontmatter, like the other docs in the skills' config folder, and no command parses it.
- **Its place.** Beside the skills' config: `targets/<repo>/agents/playbook.md` at footprint `none`, `docs/agents/playbook.md` in the repo at `specs` and `full`. The guard already keeps `docs/agents/` out of a repo at `none`. A `playbook.md` at the workspace root is the default for all its repos, and the repo's wins point by point where the two differ.
- **The rule to follow it.** A rule in `templates/workspace/CLAUDE.md`, which the session-start hook already prints in registered repos. Existing workspaces get it through `factory refresh`. It covers reading the playbook, what it allows, writing down what the person says, and offering to turn repeated steps into tools.
- **The wizard.** A new user-only skill, `/factory-playbook`, with the common flows in a file of its own beside `SKILL.md`, so the list can grow without touching the steps. `/factory-register` offers it once, after registering, and `/factory` names it.
- **The common flows** it starts with. They describe steps, never a tool:

| Stage | Flows offered |
|---|---|
| Test | tests in CI only; a named test for each scenario before archive; a manual checklist before release |
| Release | merging is the release; tag, changelog and publish a version; staging, then production after a yes; another team releases |
| Operate | bugs come in as tasks; an incident gets a write-up with follow-up tasks; dependency updates in regular batches; another team operates |

> [!question] Guess
> These flows come from general practice, not from this toolkit's use. The list is corrected from real playbooks, without a new change unless a requirement changes.

**Permissions in a shared repo.** At `specs` and `full` the playbook is a file in a shared repo, so anyone who can merge there can change what agents may do without asking. The team's normal review guards that, and the repo's playbook still wins over the workspace's (the owner confirmed this on 2026-12-20). Ruled out: letting only the workspace's own playbook lift the ask-first rule, which is safer but means more setup for teams.

## Capabilities

### New Capabilities

- `playbook`: what a playbook is, where it lives, how agents follow it, and the wizard that writes one.

### Modified Capabilities

- `init`: the workspace instructions carry the playbook rule.

## Impact

- Files: `templates/workspace/CLAUDE.md`, the new `skills/factory-playbook/`, `skills/factory-register` and `skills/factory`. No CLI command changes, so no `groma:` element does.
- Docs: conventions §2.3 (the layout), workflow §1, §8 and §9, the README's lifecycle paragraph, and the user guide, with an example playbook that links a script and a skill.
- Testing: a test checks that the `CLAUDE.md` `factory init` writes holds the rule; `claude plugin validate skills` checks the skill's manifest; the wizard is tried by hand on a repo with CI and on one with nothing. A bench run costs money and is asked for first.
- Slices: TASK-169 (the file, its place and the rule), then TASK-170 (the wizard).
- Out of scope: a playbook for the other stages; starting timed work ("each Monday"), which the operator's own scheduler or CI does; complete example playbooks to copy; built-in deploy, changelog or monitoring skills; a command that checks a playbook was followed.
