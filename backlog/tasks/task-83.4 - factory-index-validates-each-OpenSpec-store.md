---
id: TASK-83.4
title: factory index validates each OpenSpec store
status: Done
assignee: []
created_date: '2026-12-16T16:32:29Z'
updated_date: '2026-12-19T20:27:02Z'
labels:
  - build
  - cli
  - openspec-checks
dependencies:
  - TASK-83.2
documentation:
  - openspec/changes/archive/2026-12-16-openspec-checks/proposal.md
parent_task_id: TASK-83
priority: high
ordinal: 98000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Spec: index, requirement 'Stores validated'. Run openspec validate --all --json --no-interactive in each store LinkCheck reads (it exits 1 when an item fails, so read the JSON, not the exit code). One line per invalid item: store, type and id, first ERROR message. Warning; failure under --check.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 An invalid spec or change in any store is reported with its store and first error
- [x] #2 factory index --check exits non-zero on it; a valid store prints nothing new
- [x] #3 Unit test on the parse and check; end-to-end test on a fixture store
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
LinkCheck runs openspec validate --all --json --no-interactive in each store and reports each rejected item with its store and first error: warning, FAIL under --check. Unit tests on ParseValidation and Invalid; end-to-end test in IndexLinksTests. Register and init test stubs answer validate.
<!-- SECTION:FINAL_SUMMARY:END -->
