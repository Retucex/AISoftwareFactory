---
id: TASK-52
title: Cut a release with factory next and tasks-md
status: Done
assignee: []
created_date: '2026-12-14T19:35:03Z'
updated_date: '2026-12-15T22:56:11Z'
labels:
  - build
  - ready-for-human
dependencies: []
priority: medium
ordinal: 60000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Installed releases 0.1.0 and 0.1.1 predate factory next, tasks-md, index's label check and the current workflow.md, so personal-factory's CLAUDE.md points at this checkout's dispatcher. Run the release workflow (dry_run first), install it, bump personal-factory's factory.yml and remove the checkout note from its CLAUDE.md. Publishing needs the owner's go-ahead.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A release containing next and tasks-md is published and installed
- [x] #2 personal-factory uses it, with no pointer to the checkout
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
2026-12-15: since TASK-39, install runs in the binary, so bootstrap on main (which downloads the lockfile's v0.1.1 binary) fails with 'install is not a ported command' until this release is cut; the bootstrap workflow is red on main until then.
<!-- SECTION:NOTES:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
v0.2.0 released (Linux x64 and arm64) by run 49667794615, installed with the bootstrap (sha256 checked) and doctor passes. personal-factory bumped to 0.2.0 following user-guide §8 (doctor, adapter, refresh); its CLAUDE.md no longer points at the checkout. The bootstrap workflow, red since TASK-39, should go green on the release commit.
<!-- SECTION:FINAL_SUMMARY:END -->
