---
id: TASK-86
title: >-
  Model tiers: register the key, map tiers in the Claude Code adapter, measure
  with the bench
status: To Do
assignee: []
created_date: '2026-12-16T16:07:03Z'
labels:
  - build
dependencies: []
documentation:
  - >-
    backlog/decisions/decision-13 -
    Factory-text-asks-for-a-model-tier-never-a-model-each-adapter-maps-tiers-to-models.md
priority: low
ordinal: 94000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Implements decision-13: factory skills and subagents ask for a tier (fast, default, deep), never a model, and each adapter maps tiers to its tool's models. Register the tier frontmatter key and the factory.yml override in docs/conventions.md §4 before anything uses them. In the Claude Code adapter, map fast, default and deep to models (default: Haiku, the session model, Opus) and apply a tier where the tool allows it (a subagent's or skill's model field; check which in Claude Code's docs). The toolkit has no factory SKILL.md or subagent yet, so the first one that wants a tier other than default is where this lands; until then, build the mapping and the bench support. Let the bench run a reference task at a given tier, and compare tiers before any skill asks for fast or deep. Codex's mapping comes with TASK-85.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 docs/conventions.md registers the tier key (fast, default, deep) and the factory.yml tier-to-model override
- [ ] #2 The Claude Code adapter maps tiers to models, applies a skill's or subagent's tier where Claude Code allows it, and never overrides the session model
- [ ] #3 A workspace's factory.yml override changes the mapping, and tests cover the mapping and the override
- [ ] #4 The bench can run a reference task at a chosen tier; a comparison of fast against default on the reference tasks is recorded in docs/benchmarks.md
- [ ] #5 docs/user-guide.md says what tiers are and how to override the mapping
<!-- AC:END -->
