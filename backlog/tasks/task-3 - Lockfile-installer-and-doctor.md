---
id: TASK-3
title: Lockfile, installer and doctor
status: Done
assignee: []
created_date: '2026-12-11T01:36:32Z'
updated_date: '2026-12-11T02:07:27Z'
labels:
  - build
  - ready-for-agent
dependencies: []
documentation:
  - docs/distribution.md
priority: high
ordinal: 3000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
YAML lockfile pinning the Pocock skills (sha), Backlog.md, OpenSpec and groma (optional); POSIX shell installer into a factory-managed per-user folder; doctor that checks factory.yml, offers fixes, registers stores.
<!-- SECTION:DESCRIPTION:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Built: factory.lock.yml; tools/factory/factory (install, doctor, env, version); factory.yml for this repo; tools/factory/test.sh (12 end-to-end checks, real install in a throwaway HOME). Tested with bash, bash --posix and zsh sh emulation; not yet on dash or macOS. Follow-ups: adapter install step, npm transitive lock, referenced-store paths.
<!-- SECTION:NOTES:END -->
