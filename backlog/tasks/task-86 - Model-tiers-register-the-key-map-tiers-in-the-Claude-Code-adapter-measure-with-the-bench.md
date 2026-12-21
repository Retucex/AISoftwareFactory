---
id: TASK-86
title: >-
  Model tiers: register the key, map tiers in the Claude Code adapter, measure
  with the bench
status: Done
assignee: []
created_date: '2026-12-16T16:07:03Z'
updated_date: '2026-12-21T18:28:34Z'
labels:
  - build
  - model-tiers
dependencies: []
documentation:
  - >-
    backlog/decisions/decision-13 -
    Factory-text-asks-for-a-model-tier-never-a-model-each-adapter-maps-tiers-to-models.md
modified_files:
  - GLOSSARY.md
  - adapters/claude-code/README.md
  - adapters/claude-code/tiers.json
  - docs/benchmarks.md
  - docs/conventions.md
  - docs/distribution.md
  - docs/user-guide.md
  - tools/bench/adapters/claude-code.mjs
  - tools/bench/agent.json
  - tools/bench/bench.test.mjs
  - tools/bench/compare.mjs
  - tools/factory/Factory.Cli/Commands/AdapterCommand.cs
  - tools/factory/Factory.Cli/Factory.Cli.csproj
  - tools/factory/Factory.Cli/Tiers.cs
  - tools/factory/Factory.Cli/Yaml.cs
  - tools/factory/Factory.Tests/AdapterTests.cs
  - tools/factory/factory
  - tools/bench/agent-tiers.json
priority: low
ordinal: 94000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Implements decision-13: factory skills and subagents ask for a tier (fast, default, deep), never a model, and each adapter maps tiers to its tool's models. Register the tier frontmatter key and the factory.yml override in docs/conventions.md §4 before anything uses them. In the Claude Code adapter, map fast, default and deep to models (default: Haiku, the session model, Opus) and apply a tier where the tool allows it (a subagent's or skill's model field; check which in Claude Code's docs). The toolkit has no factory SKILL.md or subagent yet, so the first one that wants a tier other than default is where this lands; until then, build the mapping and the bench support. Let the bench run a reference task at a given tier, and compare tiers before any skill asks for fast or deep. Codex's mapping comes with TASK-85.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 docs/conventions.md registers the tier key (fast, default, deep) and the factory.yml tier-to-model override
- [x] #2 The Claude Code adapter maps tiers to models, applies a skill's or subagent's tier where Claude Code allows it, and never overrides the session model
- [x] #3 A workspace's factory.yml override changes the mapping, and tests cover the mapping and the override
- [x] #4 The bench can run a reference task at a chosen tier; a comparison of fast against default on the reference tasks is recorded in docs/benchmarks.md
- [x] #5 docs/user-guide.md says what tiers are and how to override the mapping
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: Built the change model-tiers, except the comparison in AC 4.

- `tier` is registered in conventions §4.4. No shipped skill has one, so nothing changes for anyone yet.
- The mapping is adapters/claude-code/tiers.json (fast haiku, deep opus), embedded in the CLI and read by the bench. `factory adapter claude-code` writes `model:` under `tier:` in the release's copy of a subagent definition or a `context: fork` skill. Claude Code loads that folder in place (https://code.claude.com/docs/en/plugins/loading), and doctor compares only its path, so the registration stays as it was; doctor now also warns when the models do not match the mapping.
- A skill without `context: fork` gets no model: there the field changes the person's own turn (https://code.claude.com/docs/en/skills#frontmatter-reference). It is named as staying on the session model.
- Guess: the default workspace's `tiers:` decides for the machine (conventions §4.4).
- Checked with tests on a fixture release, not in a live Claude Code session.

Open, AC 4: the comparison of fast against default costs money and waits for the owner. From the repo root:

    node tools/bench/compare.mjs --tier default --tier fast

18 sessions (3 tasks, 3 trials, opus and haiku), at most about $4.50 (`budget_usd` $0.25 each). Record the table in docs/benchmarks.md §4.6, replacing its "Not run yet" note, then tick AC 4, close the task and run `factory tasks-md model-tiers`.

2026-12-21: AC 4 done. fast (Haiku 5.5) against default (Opus 5.5), 18 sessions, $3.10: all passed, fast 96 to 97% cheaper on all three tasks (docs/benchmarks.md §4.6, with what it does not show).

- The command above was wrong for Opus: a smoke run ($0.80) stopped at the $0.25 budget on every task. tools/bench/agent-tiers.json gives $1 a session.
- Between two tiers a run over the task's cap is now reported, not failed.
<!-- SECTION:NOTES:END -->
