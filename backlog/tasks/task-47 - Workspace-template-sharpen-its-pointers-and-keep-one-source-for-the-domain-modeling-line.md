---
id: TASK-47
title: >-
  Workspace template: sharpen its pointers and keep one source for the
  domain-modeling line
status: In Progress
assignee: []
created_date: '2026-12-14T03:30:17Z'
updated_date: '2026-12-15T21:32:08Z'
labels:
  - docs
dependencies: []
documentation:
  - knowledge/research/writing-for-agents.md
priority: low
ordinal: 55000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Gaps found in TASK-26 (knowledge/research/writing-for-agents.md §2) in templates/workspace/CLAUDE.md and the session-start hook: (1) the Toolkit pointer names docs/ but no branch, so say when to read workflow.md (moving work between stages: idea, change, slices, PR) and when conventions.md (adding a doc, frontmatter key or label); (2) rule 5 steers only by negation (PR descriptions never mention the factory): add the positive target; (3) a product-repo session at footprint none gets the domain-modeling redirect twice, from the hook line and rule 1 (decision-9 put it in both). Keep one copy in context per session without breaking decision-9's guarantee when the workspace has no CLAUDE.md. Check each edit with a smoke run of the reference tasks.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The Toolkit pointer lists its branches and rule 5 states a positive target
- [x] #2 A session at footprint none sees the domain-modeling redirect once, and AdapterTests cover it
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Done: Toolkit pointer names when to read workflow.md (moving work between stages) and conventions.md (adding a doc, frontmatter key or label). Rule 5 positive target landed with TASK-51. Hook leaves its domain-modeling line out when the workspace CLAUDE.md mentions domain-modeling (rule 1), so a session sees it once; with no CLAUDE.md the hook still says it (decision-9). AdapterTests: Session_start_gives_the_domain_modeling_redirect_once. Checked against the real personal-factory/TeensyPilot pair: one copy. Missing: the reference-task smoke run; on this machine claude refuses to start (sandbox needs socat: install socat, then node tools/bench/compare.mjs --trials 1).
<!-- SECTION:NOTES:END -->
