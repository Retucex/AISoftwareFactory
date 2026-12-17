---
type: idea
title: Notices loaded into every session
description: Short temporary instructions (e.g. "Linux builds only until TASK-41") loaded every session, ending on their own.
status: exploring
stage: requirements
priority: medium
tags: [sessions, context, hooks, view]
repos: []
---

## Problem

Some rules hold for a while and then stop. Example: right now we build only for Linux, and macOS and Windows wait for TASK-41. Every new session has to be told that again.

Neither place we have now fits:

- **`CLAUDE.md`** loads every session, but nothing marks a line as temporary, so it stays after it stops being true. The Linux rule is already there, inside the factory CLI's Release bullet ("macOS and Windows are paused until TASK-41"). Nothing removes it when TASK-41 closes, and it is easy to miss.
- **Decisions** last, and they are not loaded at session start.
- **Agent memory** belongs to one person and one agent, the team can't see it, and the toolkit is stack agnostic.

## Idea

A **notice** is a short, temporary instruction that every session loads until it is switched off or its end condition is met. It can name what ends it (a task, a change, a date), so nobody has to remember to remove it.

```yaml
---
type: notice
title: Build for Linux only
status: active        # active | inactive
until: TASK-41        # optional: inactive once the task is Done (or change:<name> is archived)
expires: 2027-03-01   # optional: inactive after this date
repos: []             # optional: only sessions in these repos; empty = all
---
Build and test for Linux x64 and arm64 only. macOS and Windows builds wait for TASK-41; do not add or fix them.
```

## Why now

The Linux-only rule is being repeated in sessions now, and TASK-41 will end it, so it is a real first example with a known end.

## Requirements

Settled by grilling on 2026-12-17.

### Concept and storage

1. **Toolkit feature.** Every workspace gets notices; this goes through an OpenSpec change.
2. **Glossary.** *notice*: a short, temporary instruction loaded into every session until it is switched off or its end condition is met.
3. **Storage.** One OKF doc per notice in `knowledge/notices/`, `type: notice`. The type and its keys (`until`, `expires`, and `status` values for notices) go in the conventions registry first. The body is what sessions see and follows conventions §7.

### Status and end conditions

4. **Two statuses: `active` and `inactive`.** Nothing else is ever shown as a status. A notice is inactive when its file says `inactive` or when its end condition is met. The view and `list --all` show the reason beside it:

   | Status | Reason shown |
   |---|---|
   | active | waits on TASK-41, expires 2027-03-01, or none |
   | inactive | switched off, TASK-41 done, change archived, or expired 2027-03-01 |

5. **End conditions** (all optional): `until: TASK-n` (the task is Done), `until: change:<name>` (the change is archived), `expires: <date>`. With none, the notice stays active until it is deactivated.
6. **Broken `until:`.** If it names a task or change that does not exist, `factory index` fails and the notice stays active until it is fixed.
7. **Scope.** An optional `repos:` list; empty means every session in the workspace. No filter by kind of work.

### Delivery

8. **`factory notices`** prints the active notices only, never inactive ones. It is the stack-agnostic source; any agent's adapter can call it.
9. **Claude Code hook.** The adapter's `SessionStart` hook prints `factory notices` output in sessions in a registered repo *and* in sessions started in a listed workspace (it prints nothing in the workspace today). `factory next` does not print notices.
10. **Header line** above the notices: while active, notices take precedence over workspace and repo instructions. When the owner repeats a temporary rule, the agent proposes a notice and writes it only after the owner says yes.
11. **No skill.** The header line and `factory notices add --help` cover reading and writing notices.

### Commands and view

12. **CLI.** `factory notices` (active), `factory notices list --all` (every notice with status and reason), `add`, `activate <id>`, `deactivate <id>`, `rm <id>`. Hand-editing the files stays valid; `factory index` validates them like any OKF doc.
13. **`activate` refuses** a notice whose end condition is already met, and asks for the `until:` or `expires:` to be changed or removed first, so the file and the effective status never disagree.
14. **No automatic deletion.** Inactive notices, for any reason, are listed as safe to delete by `factory index` and the view; `rm` or a git rm removes them.
15. **View and links.** `factory view` gets a Notices kind showing status and reason. `factory links` treats `until:` as a link, so TASK-41 shows the notice that waits on it.
16. **Keeping them cheap.** `factory index` warns, without failing, when a notice body runs past about 300 characters or more than about 10 are active.

> [!question] Guess
> The thresholds (300 characters, 10 active notices) are not measured. Check them against real session-start token counts before they become requirements.

### First use

17. Once the feature lands, the Linux-only rule moves out of `CLAUDE.md`'s factory CLI Release bullet into a notice with `until: TASK-41`, and the bullet goes back to describing the release workflow only.
