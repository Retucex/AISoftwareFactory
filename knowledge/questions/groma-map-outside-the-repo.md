---
type: question
title: "groma: a map folder outside the repo, and init without AGENTS.md"
description: "Draft issue for groma: accept a map path outside the repo, and let init leave AGENTS.md alone."
status: open
stage: operate
priority: low
tags: [upstream]
repos: []
tasks: [TASK-7]
resource:
answer:
---

## Question

A draft issue for https://github.com/MrLesk/groma.md, not sent. Once it is, put its URL in `resource` and on TASK-7.

**Title:** Allow a map folder outside the repository, and an `init` that leaves AGENTS.md alone

**Body:**

groma 0.8.0, Linux.

**What I want to do.** Map a repository I work in without adding files to it. The team that owns it has not adopted groma, so the map should live in a folder of my own.

**What happens.**

```console
$ cd some-repo
$ groma init --directory ../outside demo
Groma directory must be groma or .groma
$ groma init --directory groma demo      # the repo already tracks an AGENTS.md
$ git status --short
 M AGENTS.md
?? groma/
```

1. `--directory` accepts only `groma` or `.groma`, inside the repository.
2. `init` appends its `<!-- groma:start -->` block to a tracked `AGENTS.md`, or writes a new one, with no way to opt out.

**What would help.**

1. A path outside the repository for the map, remembered outside it too (an option on each command, an environment variable or a user-level setting).
2. An option on `groma init` to skip the agent instructions, for example `--no-agent-instructions`.

**What I do today.** `.groma` is a symlink to a folder outside the repository, listed in `.git/info/exclude`, and the `AGENTS.md` change is undone after `init`. Both work, but they rely on groma following the link.

## Context

The workaround this would retire is the `.groma` symlink and the undone `AGENTS.md` at footprint `none`: [hands-on checks](../research/tool-hands-on-checks.md), [conventions](../../docs/conventions.md) §2.3.

## Answer
