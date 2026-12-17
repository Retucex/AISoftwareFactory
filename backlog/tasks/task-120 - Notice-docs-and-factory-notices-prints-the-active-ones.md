---
id: TASK-120
title: Notice docs and factory notices prints the active ones
status: To Do
assignee: []
created_date: '2026-12-17T22:18:04Z'
labels:
  - build
  - notices
dependencies: []
references:
  - groma:registry
  - groma:doccheck
  - groma:program
documentation:
  - openspec/changes/notices/specs/notices/spec.md
priority: medium
ordinal: 138000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change notices. The tracer: a notice doc is valid, its effective status is computed, and factory notices prints what a session would load. Idea: knowledge/ideas/notices.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 docs/conventions.md registry gets type notice, its statuses (active, inactive), until and expires, and allows repos on notices; DocCheck validates notice docs
- [ ] #2 effective status: active only when status is active, no until task is Done, no until change is archived, no expires date passed; else inactive with its reason; a missing until target leaves it active
- [ ] #3 factory notices prints active notices with the header (precedence while active; propose a notice and write it only after a yes), filtered by repos: in a registered repo, all with repo labels in the workspace; nothing at all when none applies
- [ ] #4 factory notices list --all shows every notice with status and reason or what it waits on
- [ ] #5 Program.cs switch and Usage; end-to-end tests for each end condition and the repos filter; docs/user-guide.md
<!-- AC:END -->
