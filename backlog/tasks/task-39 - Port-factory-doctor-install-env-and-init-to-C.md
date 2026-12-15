---
id: TASK-39
title: Port factory doctor, install, env and init to C#
status: Done
assignee: []
created_date: '2026-12-12T02:59:45Z'
updated_date: '2026-12-15T21:43:17Z'
labels:
  - build
dependencies:
  - TASK-36
  - TASK-38
ordinal: 47000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Port the remaining shell commands. Read factory.yml and the lockfile with a real YAML parse, and drop the flat-subset limit from the lockfile header. Read JSON with source-generated System.Text.Json instead of node -e. env gains --shell pwsh. Init's template rendering fixes TASK-34 bug 3. Port test.sh's cases to end-to-end xUnit tests; the network-bound install tests stay opt-in. Decision: decision-6. Research: knowledge/research/factory-cli-language.md.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 doctor, install, env, init and version run in the C# binary with today's output and exit codes
- [x] #2 Every test.sh case is an xUnit test, and test.sh is removed
- [x] #3 factory init --name 'R&D' writes R&D, and a name with | works
- [x] #4 factory env --shell pwsh prints PowerShell lines
<!-- AC:END -->

## Final Summary

<!-- SECTION:FINAL_SUMMARY:BEGIN -->
doctor, install, env and init run in the C# binary (Commands/{Doctor,Install,Env,Init}Command.cs; Release.cs, Lockfile.cs, Yaml.cs, Paths.cs) with the shell's output lines and exit codes. factory.yml and the lockfile are read with YamlDotNet's node model (pinned [18.1.1], trim-clean AOT publish); package.json and openspec store list with System.Text.Json's JsonDocument (no reflection, so no source generator needed). env --shell pwsh. init renders with string replacement, so --name 'R&D' and 'a|b' work (TASK-34 bug 3). test.sh is gone: MachineCommandTests (offline: own lockfile, stub npm, local git repo as skills) covers every case but bootstrap's download; NetworkInstallTests (FACTORY_NETWORK_TESTS=1) does the real install and the bad-download refusal. 326 tests pass on JIT and AOT, network ones included. The dispatcher keeps env and version in shell as a fallback when no binary can run them (stale build, or an installed release that predates the port), so eval "$(factory env)" never breaks. Exploratory: doctor --check here and on personal-factory, env both shells, init personal and team with the real backlog and openspec in a scratch HOME, doctor --yes registering the team store, env and doctor in a fresh worktree. Known: the bootstrap workflow on main downloads the v0.1.1 binary, which has no install, so it fails until the next release (TASK-52); at a release tag lockfile and binary match.
<!-- SECTION:FINAL_SUMMARY:END -->
