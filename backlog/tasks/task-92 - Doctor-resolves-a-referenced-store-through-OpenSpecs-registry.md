---
id: TASK-92
title: Doctor resolves a referenced store through OpenSpec's registry
status: Done
assignee: []
created_date: '2026-12-16T18:48:43Z'
updated_date: '2026-12-16T19:51:05Z'
labels:
  - build
  - cli
  - referenced-stores
dependencies: []
priority: medium
ordinal: 110000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice 1 of change referenced-stores (decision-14). A store in factory.yml can give git: (and optional ref:) instead of path:. Doctor takes OpenSpec's registered folder for its id as the store's path, accepts it when the folder exists, and warns (not fails) when the clone's origin is not the git: URL. When the id is not registered it reports a problem and names both fixes: git clone into <data folder>/stores/<id> then register, or openspec store register <folder> --id <id>. No cloning yet. Spec: openspec/changes/referenced-stores/specs/doctor/spec.md, requirement 'Referenced stores resolved through the registry', and the CI check scenario of 'Referenced stores cloned when missing'.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 A git: store registered at an existing clone of its URL is reported registered
- [x] #2 A clone whose origin differs gets a warning naming both URLs and doctor does not fail on it
- [x] #3 An unregistered git: store under --check names both fixes and exits non-zero
- [x] #4 distribution.md §3 shows a git: store in the factory.yml example and its guess callout points at decision-14 and TASK-89; templates/workspace/factory.yml comment mentions git:; user-guide.md says how to reference another workspace's store
- [x] #5 End-to-end tests use a local bare repo as the git: URL (no network)
<!-- AC:END -->
