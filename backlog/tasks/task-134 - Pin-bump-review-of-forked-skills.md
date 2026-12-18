---
id: TASK-134
title: Pin-bump review of forked skills
status: Done
assignee: []
created_date: '2026-12-17T22:29:29Z'
updated_date: '2026-12-18T04:25:06Z'
labels:
  - docs
dependencies: []
documentation:
  - docs/distribution.md
priority: medium
ordinal: 152000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
decision-17 point 3: on each mattpocock-skills pin bump, read upstream's diff for every forked skill and take what helps. Write the procedure where the release and bump process is described.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 docs/distribution.md says how a pin bump reviews forked skills (which diff, where the provenance commit is updated)
- [x] #2 each forked skill's provenance note names the upstream commit it was last reviewed against
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
distribution.md §1.3 is the review procedure: which diff to read, and updating each PROVENANCE.md's Last reviewed against. The three forks name 24fe0ef (v1.3.1).
<!-- SECTION:FINAL_SUMMARY:END -->
