---
id: TASK-82
title: 'Skill: /factory-landscape, the team and org view'
status: Done
assignee: []
created_date: '2026-12-15T22:51:02Z'
updated_date: '2026-12-19T21:07:12Z'
labels:
  - build
  - landscape-skill
dependencies:
  - TASK-135
documentation:
  - openspec/changes/archive/2026-12-19-landscape-skill/proposal.md
modified_files:
  - skills/factory-landscape/SKILL.md
  - skills/factory-landscape/agents/openai.yaml
  - skills/factory/SKILL.md
  - docs/workflow.md
  - docs/conventions.md
  - docs/user-guide.md
  - README.md
  - knowledge/research/org-architecture.md
priority: low
ordinal: 90000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §9 documents /factory-landscape (architecture/ rebuilt from repo maps) but no task covered it. Build the team or org view from each registered repo's groma map, per knowledge/research/org-architecture.md. Needs repos with maps at footprint specs or full. See knowledge/research/holistic-gap-review.md §5.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 The skill rebuilds architecture/ from the registered repos' groma maps, reading them through groma
- [x] #2 The user guide's What works today table lists it
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-19: Built as a skill over `groma view`, with no new command (change landscape-skill). groma has no view over several repos, so the skill reads each map and joins them. Proof of AC 1: I walked the steps by hand in this session, not in a separate agent session, on a throwaway team workspace with five repos: web-shop (footprint none) and orders-api (full) with real curated groma maps, plus one with no map, one with an empty map and one with no checkout. Run 1 was written by hand; run 2 re-derived the docs from fresh groma output with a throwaway renderer following the same rules, and was byte-identical, both over the existing docs and from none. Also held: hand edits kept when a map changed, a settled guess became a link, a skipped repo kept its relationships, product repos unchanged, factory index passed. `claude plugin validate skills` passes (with one warning about an install line in skills/README.md); dotnet test 634 passed. Not checked: an agent session typing /factory-landscape, draft systems, a map with several systems, a workspace with many repos. Not built: an org workspace reading team workspaces' architecture/.
<!-- SECTION:NOTES:END -->
