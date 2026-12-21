---
id: TASK-85
title: 'Second adapter: Codex CLI, to prove stack agnosticism'
status: To Do
assignee: []
created_date: '2026-12-16T16:04:18Z'
updated_date: '2026-12-21T20:12:21Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/holistic-gap-review.md
  - knowledge/research/codex-cli-adapter.md
priority: medium
ordinal: 93000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
The factory has one adapter (Claude Code) and one model family in practice, so stack agnosticism (README principle; CLAUDE.md rule 1) is untested (knowledge/research/holistic-gap-review.md §4). Build a second adapter for Codex CLI: it reads AGENTS.md and writes a session log, so it is the cheapest second tool to try. Scope, per docs/distribution.md §5-6: install the pinned skills, deliver the workspace context pointer (and the footprint none rule and guard, or say what Codex cannot guard), write usage rows for factory usage --from-rows (docs/usage-report.md §2), and add tools/bench/adapters/codex.mjs. Record every Claude-specific assumption it turns up in skills, hooks, templates or the usage report, and fix or isolate each. Research first how Codex loads user-level instructions and skills; the notes in knowledge/research/session-start-folder.md and benchmarking-token-usage.md are partly unverified. Copilot comes after this, once its context-delivery gap at footprint none is researched.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Research doc: how Codex CLI gets user-level instructions, skills and session logs, from primary sources
- [ ] #2 factory adapter codex installs the skills and wires the workspace context in a registered repo, with the footprint none rule
- [ ] #3 factory usage --from-rows reports a Codex session from rows the adapter wrote
- [ ] #4 The bench runs the three reference tasks through a Codex adapter (smoke run, one trial each)
- [ ] #5 Each Claude-specific assumption found is fixed, isolated and named stack specific, or filed as a task
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-21: Copilot CLI came first after all, as change copilot-adapter (TASK-177, TASK-178). Reusable here: --json hook output, the guard's reading of apply_patch text, and CopilotAdapter's listing of published skills without forks.
<!-- SECTION:NOTES:END -->
