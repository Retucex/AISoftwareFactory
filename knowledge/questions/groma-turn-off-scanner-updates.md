---
type: question
title: "groma: turn off automatic scanner updates from a command"
description: "Draft issue for groma: a non-interactive way to set automaticUpdates, so an exact scanner version holds."
status: open
stage: operate
priority: low
tags: [upstream]
repos: []
tasks: [TASK-112]
resource:
answer:
---

## Question

A draft issue for https://github.com/MrLesk/groma.md, not sent. Once it is, put its URL in `resource` and on TASK-112.

**Title:** A command to turn off automatic scanner updates, so an exact version holds

**Body:**

groma 0.8.0, Linux, `@groma/scanner-csharp`.

**What happens.** A scanner added at an exact version moves to a newer one a few seconds after a scan:

```console
$ groma init --directory groma demo
$ groma plugin add @groma/scanner-csharp@0.2.3
$ grep '"source"' groma/config.json
      "source": "@groma/scanner-csharp@0.2.3",
$ groma scan
$ sleep 15; grep '"source"' groma/config.json
      "source": "@groma/scanner-csharp@0.2.5",
```

So two people, or CI and a laptop, scan with different versions, although the config named one.

`"automaticUpdates": false` in `config.json` stops it, but as far as I can find only the interactive Plugins screen sets it.

**What would help.** Any one of these:

- a command that sets it, for example `groma config set automaticUpdates false`;
- an option on `groma init`;
- treating `groma plugin add <package>@<exact version>` as a pin that background updates leave alone.

**What I do today.** A script writes the key into `config.json`.

## Context

The factory writes the key itself meanwhile ([decision-15](../../backlog/decisions/decision-15%20-%20The-factory-turns-off-gromas-automatic-scanner-updates-in-each-map-it-sets-up-the-one-write-to-a-tools-file.md), [conventions](../../docs/conventions.md) §5.2). A task is on the board to remove that write once groma has the command.

## Answer
