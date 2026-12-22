---
id: TASK-173
title: The workflow says where each kind of choice is recorded
status: Done
assignee:
  - '@claude'
created_date: '2026-12-21T18:32:51Z'
updated_date: '2026-12-22T01:53:28Z'
labels:
  - ready-for-agent
  - docs
dependencies: []
references:
  - docs/workflow.md
documentation:
  - knowledge/research/role-of-decisions.md
modified_files:
  - docs/workflow.md
  - docs/user-guide.md
priority: low
ordinal: 191000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Fast lane: docs only, no requirement changes. Someone who settles a choice has to work out from several sections whether it is a decision, a spec requirement, a proposal bullet, a convention or a CLAUDE.md rule. Decisions 17 and 18 each hold several points and look built once a change builds one of them. Review lists a Done decision task with no decision as a gap, though some are rightly settled by an edit (TASK-154). The owner agreed the text to add on 2026-12-21: the table and verdicts in the linked research note.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 docs/workflow.md §6 has the "where a choice is recorded" table of the research note, with its one-line test
- [x] #2 §6 asks for one choice per decision, or one Related bullet per point saying what builds it
- [x] #3 §6 or §3 says a decision task ends in a decision only when its answer passes the §6 test, and what to do with the review candidate when it does not
- [x] #4 No rule is stated twice: text in §6 that the table replaces is removed, and conventions §5.1 agrees with it
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
§6 opens with the table and the one-line test. A decision task whose answer is no decision loses its decision label, so review stops listing it. Conventions §5.1 needed no change.
<!-- SECTION:NOTES:END -->
