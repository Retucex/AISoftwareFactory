---
id: decision-22
title: >-
  On Windows the launcher is a copy of the factory binary, and hooks run it with
  no shell
date: '2026-12-21T20:48:56Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
Decision-18 put a small POSIX script at ~/.local/bin/factory that runs the release the nearest factory.yml names. Windows has no POSIX shell to run it, and its hooks run in Git Bash, PowerShell or no shell at all depending on the AI tool and what is installed. Claude Code's exec form (`command` plus `args`) and Copilot CLI's `powershell` field run a program without needing Git Bash.

### Related

- decision-18: point 2, the launcher, amended for Windows
- TASK-180: the task that asked for a Windows launcher
- change:launcher-other-os
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1. On Windows, `factory install` copies the release's factory.exe to ~/.local/bin/factory.exe. Run from that folder, the binary acts as the launcher: it picks the release as launcher.sh does and runs that release's factory as a child, passing every argument and returning its exit code.
2. macOS and Linux keep launcher.sh.
3. On Windows the adapters write hooks that need no POSIX shell: Claude Code's exec form (program in `command`, arguments in `args`), and Copilot CLI's `powershell` field, whose guard passes when the program is gone.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
The launcher's choice of release is written twice, in launcher.sh and in C#, and tests hold both to the same cases. The Windows launcher is a binary of about 15 MB, and it carries a launcher number that install reads to replace an older copy and leave a newer one. Removing a release whose binary is the launcher's copy is safe: the copy is a file of its own.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
A factory.cmd batch file: cmd and PowerShell run it, but Git Bash and exec-form hooks cannot run it by its bare name, and reading YAML and sorting versions in batch is fragile. A factory.ps1 script: execution policy can block it, and nothing but PowerShell runs it. The binary as launcher on every OS: replaces a script that works and is tested.
<!-- SECTION:ALTERNATIVES:END -->

