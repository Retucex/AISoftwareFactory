---
id: TASK-91
title: Investigate cloning referenced stores with the machine's git credentials
status: To Do
assignee: []
created_date: '2026-12-16T18:47:38Z'
labels:
  - decision
dependencies: []
priority: low
ordinal: 109000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Doctor clones a referenced store with whatever git credentials the machine has (decision-14). For employer code (design-review-2026-12-10, round 3: it stays on the employer's infrastructure or local only), a clone made without a person's say-so may be unacceptable. Investigate whether doctor should never clone under --yes, ask every time, or only print the git clone command, and how requirements gathering records the team's rule. Owner decides.
<!-- SECTION:DESCRIPTION:END -->
