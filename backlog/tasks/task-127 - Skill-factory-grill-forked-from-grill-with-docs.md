---
id: TASK-127
title: 'Skill: /factory-grill, forked from grill-with-docs'
status: To Do
assignee: []
created_date: '2026-12-17T22:24:52Z'
updated_date: '2026-12-18T00:16:02Z'
labels:
  - build
dependencies:
  - TASK-135
references:
  - knowledge/research/notices-session-retrospective.md
documentation:
  - docs/workflow.md
priority: medium
ordinal: 145000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
workflow.md §2 step 2: grilling starts from the living specs the idea touches, runs with domain-modeling, and writes its result to the idea doc's Requirements section. The generic grilling skill knows none of this, so it rests on the agent remembering (in the notices session domain-modeling never ran). Retrospective: knowledge/research/notices-session-retrospective.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [ ] #1 starts from the idea doc and the living specs it touches (openspec list --specs, openspec show)
- [ ] #2 keeps GLOSSARY.md and decisions up to date as terms settle (domain-modeling's job)
- [ ] #3 writes the settled design to the idea doc's Requirements section and sets the idea to exploring and stage requirements before the session ends
- [ ] #4 workflow.md §8 and §9 list it; docs/user-guide.md updated
- [ ] #5 calls upstream grilling and factory-glossary through the Skill tool (Call the Skill tool with ...), leaving grilling unmodified
- [ ] #6 checks the idea doc's Requirements section was written before it finishes
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
decision-17: start as a fork of upstream grilling with a provenance note; runs /factory-glossary for terms; ends in factory index.

Amended 2026-12-17: fork grill-with-docs (the composer), not grilling. grilling stays upstream and unmodified; skill-to-skill loading is a known weak spot upstream (changelog #878), so call it by the Skill tool and check the result.
<!-- SECTION:NOTES:END -->
