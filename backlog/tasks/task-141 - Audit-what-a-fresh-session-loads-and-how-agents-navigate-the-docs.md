---
id: TASK-141
title: Audit what a fresh session loads and how agents navigate the docs
status: Done
assignee: []
created_date: '2026-12-18T00:18:36Z'
updated_date: '2026-12-18T03:25:43Z'
labels: []
dependencies: []
priority: medium
ordinal: 159000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Start a new context, ask 'what's loaded?', and record what an agent gets at start (CLAUDE.md, memory, hook output, skills) and how it then finds its way through the docs. Look for token savings and shorter paths. Write the findings to knowledge/.
<!-- SECTION:DESCRIPTION:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
From TASK-144 (2026-12-17): agent memory is per machine, per project path and per harness. The desktop held five memories for this repo, the laptop none; three were rules every session needed, two were already in docs/workflow.md §1.

> [!question] Guess
> Recommendation for promoting future memories, not yet confirmed by the owner:
> 1. Durable feedback goes straight into the repo (CLAUDE.md, docs/workflow.md, docs/conventions.md, a repo doc), not memory. Memory keeps only personal or machine-local facts. docs/workflow.md §1 "No handoff notes" already says durable rules go in docs or the workspace CLAUDE.md; say it again where agents write memory, in the CLAUDE.md template.
> 2. /factory-retro (TASK-139) asks whether the session saved any memory that should move into the repo.
> 3. No factory doctor check for now: memory locations are harness specific, so it would belong in the adapter.

Owner confirmed points 1 and 2 on 2026-12-17: point 1 is change rules-not-in-memory (TASK-145), point 2 amends change retrospectives (TASK-139 AC 6).

Findings 2026-12-17: knowledge/research/session-load-audit.md. Start context is about 37.5k tokens in every session (CLAUDE.md about 1.8k, 5%); agents read the big docs by section (2 to 4 whole reads each in 63 sessions); knowledge/index.md read in only 7. Recommendations are marked as a guess, awaiting the owner.

Owner 2026-12-17: rec 1 (connectors) rejected, 2 to 5 agreed. Rec 3 done as the Start points table in CLAUDE.md, extended to start points other than a task. Rec 5 is TASK-146.
<!-- SECTION:NOTES:END -->
