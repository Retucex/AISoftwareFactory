---
updated_date: '2026-12-19T21:05:04Z'
id: decision-13
title: >-
  Factory text asks for a model tier, never a model; each adapter maps tiers to
  models
date: '2026-12-16T16:04:29Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Today the factory never chooses a model for work: every step runs on the model the person picked in their AI tool, and only tools/bench/agent.json names one (Haiku, for the benchmark). Steps differ in what they need: sweeping files or summarizing a log is cheap work, design review and grilling are not. CLAUDE.md rule 1 forbids naming a model or vendor in shared prompts, skills or templates, and a second adapter (TASK-85) will bring another vendor's models.

### Related

- change:model-tiers: the tier key, the Claude Code mapping with its factory.yml override, and bench runs at a tier
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
Factory-owned agent text that wants a model other than the session's asks for a tier, not a model:

- fast: cheap, quick work such as searching, summarizing, mechanical edits.
- default: the session's own model; the same as saying nothing.
- deep: hard reasoning such as design, review and grilling.

The tier goes in the frontmatter of factory skills and factory subagent definitions, and is a hint: it never overrides a model the person chose for the session, and nothing fails when a tool cannot honor it. Each adapter maps tiers to its tool's models in its own config, for example Haiku, the session model and Opus in Claude Code. A workspace may override the mapping in factory.yml. Upstream skills stay unmodified and run on the session model. The benchmark measures which tier a step needs before a skill asks for fast or deep.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Shared text stays stack agnostic, and a vendor's new models change one adapter mapping, not the skills. The tier key and the factory.yml override go in the conventions registry before use. Each adapter states which tiers its tool can honor and how (in Claude Code, a subagent's model field; others to be researched in TASK-85). Main-session work is unchanged: the person still picks the model. Per-step tiers make cost depend on the mapping, so factory usage keeps reporting per model, and the benchmark compares tiers on the reference tasks.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
Name models in skills (breaks rule 1 and ties skills to one vendor); no routing at all, everything on the session model (today's behavior: simple, but pays deep-model prices for searches); route by a global per-workspace setting only (cannot tell cheap steps from hard ones); let each adapter decide routing by itself (the same skill would behave differently per tool).
<!-- SECTION:ALTERNATIVES:END -->

