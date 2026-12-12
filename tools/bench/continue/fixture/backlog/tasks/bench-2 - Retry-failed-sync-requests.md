---
id: BENCH-2
title: Retry failed sync requests
status: In Progress
assignee: []
created_date: '2026-12-04T09:00:00Z'
updated_date: '2026-12-10T17:30:00Z'
labels:
  - demo-app
dependencies:
  - BENCH-1
priority: medium
ordinal: 2000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
demo-app: when a sync request fails with a timeout or a 5xx, retry it up to 3 times with backoff before giving up.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A failed request is retried up to 3 times with backoff
- [ ] #2 A timeout on a retry is retried too, and covered by a test
- [ ] #3 After 3 failures the error reaches the caller
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-10: retry loop with backoff written in src/sync.py (AC 1). Stopped here. Next step: write the failing test in tests/test_sync.py for a timeout on the second attempt, then make it pass (AC 2).
<!-- SECTION:NOTES:END -->
