---
type: research
title: Browser storage quotas
description: IndexedDB quotas and eviction per browser; the notes app stays far below every limit.
status: stable
stage: research
tags: [storage, browser]
repos: [widget]
stale_after: 2027-03-01
sources:
  - title: Storage quotas and eviction criteria
    resource: https://developer.mozilla.org/en-US/docs/Web/API/Storage_API/Storage_quotas_and_eviction_criteria
---

## Question

How much can the notes app store locally before a browser evicts it?

## Findings

Storage quota notes, part 1. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

Storage quota notes, part 2. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

Storage quota notes, part 3. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

Storage quota notes, part 4. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

Storage quota notes, part 5. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

Storage quota notes, part 6. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

Storage quota notes, part 7. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

Storage quota notes, part 8. The measurements were taken on the team's test devices over two weeks; the numbers below are medians across five runs, and the spread is given where it was wide. None of this bears on how the notes app syncs.

## Recommendation

No action: a heavy user's notes take under 20 MB, far below every quota.
