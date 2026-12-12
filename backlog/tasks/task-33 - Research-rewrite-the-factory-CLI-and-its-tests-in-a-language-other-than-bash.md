---
id: TASK-33
title: 'Research: rewrite the factory CLI and its tests in a language other than bash'
status: To Do
assignee: []
created_date: '2026-12-12T02:48:47Z'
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
- [ ] #1 Findings doc in knowledge/research/ answers each question, with guesses marked
- [ ] #2 Spike: one command ported to C# and one other candidate, startup time, size and install steps recorded
- [ ] #3 Recommendation: stay on bash, move to C#, or another language, with the reasons
- [ ] #4 Decision recorded with backlog decision and follow-up build tasks created if a rewrite is chosen
<!-- AC:END -->
