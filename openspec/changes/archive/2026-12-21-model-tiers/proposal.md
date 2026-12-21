## Why

Every factory step runs on the model the person picked in their AI tool. Steps differ in what they need: sweeping files is cheap work, design review is not. Factory text may not name a model ([CLAUDE.md](../../../CLAUDE.md) rule 1), so decision-13 has it ask for a tier (`fast`, `default`, `deep`) that each adapter maps to its tool's models. Nothing registers that key, maps it, or measures whether a step does well on another tier.

## What Changes

Decisions: decision-13.

- **The key.** `tier` in the frontmatter of a factory skill or subagent definition, registered in [conventions](../../../docs/conventions.md) §4.4. Factory text never has a `model` key. No shipped skill gets a tier here: the first one that wants one is measured first.
- **The mapping.** `adapters/claude-code/tiers.json` gives Claude Code's models for `fast` and `deep`. The CLI embeds it and the bench reads it, so there is one copy. `default` has no entry and sets nothing.
- **The override.** `factory.yml` may hold `tiers:`, one map per AI tool, since a model name belongs to one tool: `tiers: { claude-code: { fast: <model> } }`.
- **Applied on the release's copy.** `factory adapter claude-code` writes a `model` line under `tier` in the definitions of the release's `toolkit/skills/`, and `--remove` takes it out. Claude Code loads a plugin from a local marketplace in place and reads it again at each session start ([docs](https://code.claude.com/docs/en/plugins/loading)), so the registered path stays the same.
- **Only where the work runs in a subagent.** That is a subagent definition (`agents/**/*.md`) and a skill with `context: fork`. In any other skill, Claude Code's `model` field changes the model of the person's own turn when they type `/name` ([docs](https://code.claude.com/docs/en/skills#frontmatter-reference)), which decision-13 rules out: the adapter names the skill and leaves it on the session model.
- **Doctor** warns when the release's definitions do not match the mapping, as after a reinstall or an edit to `tiers:`.
- **The bench** runs reference tasks at a tier (`compare.mjs --tier`), and compares two tiers by cost, since tokens of two models do not cost the same.

> [!question] Guess
> The skills are installed once per machine, so only one workspace's override can apply. This change takes the default workspace's (the first in the machine's list), whatever folder the command runs in, and warns about another listed workspace that maps tiers differently.

## Capabilities

### New Capabilities

- `model-tiers`: what a tier is, how an adapter maps it to a model, how a workspace overrides that, and how the bench runs one.

### Modified Capabilities

- `doctor`: checks that the tiers are applied.

## Impact

- Code: `groma:adaptercommand`, `groma:yaml`, `groma:doctorcommand` (through the adapter's check), a new `Tiers.cs`, the checkout shim (a newer mapping makes a build stale), and `tools/bench`.
- Docs: conventions §4.4, distribution §3 and §5, benchmarks §4, the adapter's README, the user guide, the glossary.
- Testing: end-to-end tests of the adapter and doctor on a fixture release; unit tests of the bench's options and comparison, with no agent.
- Slices: one, TASK-86.
- Out of scope: giving a shipped skill a tier, Codex's mapping (TASK-85), effort levels, and changing the model of upstream skills.
