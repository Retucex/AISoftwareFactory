---
id: TASK-9
title: Lock npm transitive dependencies per release
status: Done
assignee: []
created_date: '2026-12-11T02:07:27Z'
updated_date: '2026-12-15T21:46:18Z'
labels:
  - build
dependencies: []
priority: low
ordinal: 9000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
factory install pins each npm package exactly, but not their dependencies. Ship an npm lockfile per toolkit release so installs are reproducible (distribution.md §2 guess).
<!-- SECTION:DESCRIPTION:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
The toolkit ships tools/factory/npm/package.json (the lockfile's pins; groma, the optional one, under optionalDependencies) and its package-lock.json (79 packages, 38 KB). install copies both into the release and runs npm ci, with --omit=optional for --skip-optional, and skips npm when every wanted tool is at its pin and the release's lock equals the toolkit's. The release's toolkit copy includes tools/factory/npm. NpmLockTests checks package.json and package-lock.json against factory.lock.yml. Checked: offline MachineCommandTests (stub npm ci), FACTORY_NETWORK_TESTS install, and a real install in a scratch HOME where a transitive dependency (chalk 6.0.1) matched the lock and --skip-optional left groma out. distribution.md §2's guess replaced with how it works and how to bump a pin. The bootstrap workflow now also triggers on tools/factory/npm/.
<!-- SECTION:FINAL_SUMMARY:END -->
