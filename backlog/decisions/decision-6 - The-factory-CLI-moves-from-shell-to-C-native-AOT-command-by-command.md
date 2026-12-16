---
updated_date: '2026-12-16T19:42:16Z'
id: decision-6
title: The factory CLI moves from shell to C# native AOT, command by command
date: '2026-12-12T02:59:21Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
tools/factory is about 910 lines of POSIX sh and awk, and register, footprint and upgrade are still to come. TASK-33 found three live parsing and escaping bugs (TASK-34), hand-written YAML-subset parsers, JSON read through inline node -e, and no native Windows. A spike ported factory index to C# and TypeScript; both passed test-index.sh unchanged. Research: knowledge/research/factory-cli-language.md.

### Related

- no change: a plan carried out command by command on the fast lane
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
The factory CLI is rewritten in C# and shipped as native AOT binaries, one per OS and CPU (linux, osx and win; x64 and arm64), built in CI and hosted with the release. The lockfile lists each binary's sha256. install becomes two stages: a small sh bootstrap (plus PowerShell on Windows) downloads and checks the binary, then the binary does the rest. doctor checks the binary's hash. The move is command by command: tools/factory/factory becomes a dispatcher that sends ported commands to the binary and runs the rest in shell. Port index first, then doctor, install, env and init. New commands (register, footprint, upgrade) are written in C# from the start. Tests: xUnit for parsers and rules, plus end-to-end tests that run the real binary in a temporary HOME and workspace. Only AOT ships; framework-dependent, single-file and file-based builds do not.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
Calls take about 2 ms (11.8 ms in shell today) and users need no new runtime: the binary needs only libc. Windows runs natively. Costs: a CI release pipeline on three operating systems, binaries to host and hash per release, a two-stage install, and the .NET SDK (about 0.5 GB) plus a C toolchain for anyone working on the CLI. The toolkit no longer runs straight from a checkout without the SDK or a download. Code must stay trim-safe (source-generated JSON, no reflection-based serializers). The CLI's language stays internal: nothing it writes into a workspace or product repo names it.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
TypeScript on Node (recommended by the research: 20 ms a call, no new prerequisite, no build step, but it ties the factory to Node and has a weaker compiler); C# framework-dependent, single-file or file-based (each adds the .NET runtime or SDK for users, or takes 114 to 780 ms a call); Go (C#'s strengths with easy cross-compiling, but nobody here prefers it); Python (adds a prerequisite for every user); staying on shell (the bugs come from parsing and escaping, which will only grow).
<!-- SECTION:ALTERNATIVES:END -->

