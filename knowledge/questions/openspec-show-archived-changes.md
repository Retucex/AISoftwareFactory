---
type: question
title: "OpenSpec: show archived changes"
description: "Draft issue for OpenSpec: let openspec show find a change after it is archived."
status: open
stage: operate
priority: low
tags: [upstream]
repos: []
tasks: [TASK-58]
resource:
answer:
---

## Question

A draft issue for https://github.com/Fission-AI/OpenSpec, not sent. Once it is, put its URL in `resource` and on TASK-58.

**Title:** `openspec show` for archived changes

**Body:**

@fission-ai/openspec 2.3.0.

**What I want to do.** Look back at an archived change: why it was made, and which specs it changed.

**What happens.** `openspec list --all --json` lists archived changes, but `show` finds none of them, by folder name or by change name:

```console
$ openspec show 2026-12-19-add-login --type change
✖ Error: Change "2026-12-19-add-login" not found at .../openspec/changes/2026-12-19-add-login/proposal.md
$ openspec show add-login
Unknown item 'add-login'.
```

**What would help.** `openspec show <name> --type change` finding a change under `changes/archive/` too, by its folder name or its name without the date, or an `--archived` option. The same output as for an active change, `--json` and `--deltas-only` included, would be enough.

**What I do today.** I read the files in `openspec/changes/archive/<date>-<name>/` directly.

## Context

It would retire three file reads in [conventions](../../docs/conventions.md) §5.2. Optional: nothing waits on it.

## Answer
