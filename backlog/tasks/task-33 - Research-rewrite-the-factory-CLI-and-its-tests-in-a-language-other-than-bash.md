---
id: TASK-33
title: 'Research: rewrite the factory CLI and its tests in a language other than bash'
status: Done
assignee:
  - '@claude'
created_date: '2026-12-12T02:48:47Z'
updated_date: '2026-12-12T02:59:46Z'
labels:
  - research
dependencies: []
references:
  - tools/factory/factory
  - tools/factory/test.sh
  - tools/factory/test-index.sh
  - tools/factory/index.awk
priority: medium
ordinal: 41000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Find out whether tools/factory (the factory script, index.awk and their bash tests, about 900 lines today) should move off bash before it grows further, and to what. The owner favors C#; treat it as the lead candidate and test it fairly against others.

Questions:
- Pain today: where bash is costing us (quoting, error handling, JSON/YAML/frontmatter parsing, portability across Linux, macOS and Windows, testability). Collect concrete examples from the current scripts and git history.
- Candidates: C# (.NET, single-file or native AOT publish) first; compare with at least Go, Python and TypeScript/Node (backlog and openspec already need Node?).
- Install cost for users: runtime prerequisites, binary size, startup time per call (agents call factory often), how it ships in the release folder and the lockfile, and how doctor checks it.
- Stack agnosticism (CLAUDE.md rule 1, README principles): the factory's own implementation language is internal, but it must not push a stack onto product repos or teammates. Confirm the choice keeps that true.
- Tests: what replaces test.sh and test-index.sh (xUnit or similar for C#), and how end-to-end tests still drive the real CLI in a temp workspace.
- Agent ergonomics: how well coding agents read, edit and debug each candidate; build step cost in a session.
- Migration: big-bang versus command by command behind the same factory entry point; what stays as shell (for example the env shim that is eval'd).

Start from prior knowledge, then check against primary sources and a small spike: port one command (for example index) to C# and to one other candidate, and measure startup time and size.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 Findings doc in knowledge/research/ answers each question, with guesses marked
- [x] #2 Spike: one command ported to C# and one other candidate, startup time, size and install steps recorded
- [x] #3 Recommendation: stay on bash, move to C#, or another language, with the reasons
- [x] #4 Decision recorded with backlog decision and follow-up build tasks created if a rewrite is chosen
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Findings: knowledge/research/factory-cli-language.md. Spike: index ported to C# (AOT 1.8 ms, 2.1 MB; FDD 22 ms; single-file 114 ms) and TypeScript on Node (20 ms with compile cache); both pass test-index.sh unchanged. Recommendation: TypeScript on Node, command by command; C# AOT close second. Left: owner decides (AC 4), then record the decision and create build tasks.

Owner chose C# native AOT (decision-6), against the TypeScript recommendation. Build tasks: TASK-35 skeleton, TASK-36 index, TASK-37 release pipeline, TASK-38 two-stage install, TASK-39 remaining commands, TASK-40 retire shell. TASK-34 now depends on TASK-36 and TASK-39.
<!-- SECTION:NOTES:END -->
