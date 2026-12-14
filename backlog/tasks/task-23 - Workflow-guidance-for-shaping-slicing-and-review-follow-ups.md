---
id: TASK-23
title: Workflow guidance for shaping, slicing and review follow-ups
status: Done
assignee: []
created_date: '2026-12-12T01:28:03Z'
updated_date: '2026-12-14T00:50:37Z'
labels:
  - build
dependencies: []
documentation:
  - knowledge/research/brownfield-slice-teensypilot.md
priority: medium
ordinal: 31000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Three gaps from brownfield finding 8 and one from finding 4, all doc or prompt changes to workflow.md and the adapter: unverified claims in shaped output get a Guess callout; slicing checks each task against the spec it names; implement writes deferred review findings to the task they are deferred to; the grilling result is written to the idea doc, not left in the transcript.
<!-- SECTION:DESCRIPTION:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
Four rules written once in workflow.md §2 and carried into what sessions and skills read: grilling's result goes to the idea doc (new Requirements section in templates/idea.md); unchecked claims keep a Guess callout through idea, proposal, spec and task text (workspace CLAUDE.md rule 7, tracker doc); slicing reads each task against its spec before publishing (tracker doc); deferred review findings go on the task they are deferred to (tracker doc section, workspace CLAUDE.md rule 8). Existing workspaces pick up the CLAUDE.md and tracker-doc changes only when regenerated or edited by hand.
<!-- SECTION:FINAL_SUMMARY:END -->
