---
name: factory
description: Where you are in the factory, and the next command to type.
disable-model-invocation: true
---

# Factory

The front door: read the state, say where the person is, and name the one command to type next. This skill only reads; the person starts the flow it names.

## 1. Read the state

Find the workspace: the folder with `factory.yml` here or above, or the one the session's start context names. Then read:

- `factory next`, run where the session is: tasks in progress with their latest note, then ready tasks by priority, then changes ready to archive and changes with no slices yet.
- `openspec list`, run in the workspace for its own changes, and once per store under `targets/` with `--store <repo>`. For a repo at footprint `specs` or `full`, run it in the repo when that is where the session is.
- The Ideas table in the workspace's `knowledge/index.md`.

In a product repo, keep to that repo: its doc `knowledge/repos/<repo>.md`, and `factory next` run in the repo, which at every footprint lists that repo's work only (its last line counts the tasks ready in other repos and the global ones; `--all` lists them).

If the person said what they want to do, read only what bears on it.

## 2. Pick the next command

The first row that matches wins, unless the person's own words point at another:

| State | Next |
|---|---|
| `factory` is not installed, or `factory doctor` fails | `factory doctor` (terminal) |
| No workspace on this machine | `factory init <folder>` (terminal) |
| In a git repo no workspace registers | `/factory-register` |
| A task is in progress | say `continue`, naming the task and what its last note leaves to do |
| A task is labelled `needs-info` | answer its `Q:` comment, quoted |
| A change's slices are all Done | `factory tasks-md <change>`, `openspec archive <change>`, then `factory relink <change>` (terminal) |
| Slices are ready to build | `/implement <ids>`, the ready slices of one change |
| A change has no slices | `/factory-slice <change>` |
| An idea is `exploring` with its Requirements settled | `/factory-promote <idea>` |
| An idea is `new`, or `exploring` with questions open | `/factory-grill <idea>` |
| Other tasks are ready | `/implement <id>`, the first one listed |
| Nothing is open | `/factory-grill <topic>` with whatever the person wants next |

Give `/implement` tasks labelled `ready-for-agent` where the board uses that label; one labelled `ready-for-human` is the person's to do.

For work these rows do not cover:

- An effort too big for one change: `/wayfinder`.
- Reports to sort: `/triage`.
- A question for another team: `/to-questionnaire`.
- Which of the team's or org's systems use which: `/factory-landscape`.
- How a repo, or every repo in the workspace, is tested, released and operated: `/factory-playbook`.
- Moving a repo to another footprint, or finishing such a move after its merge: `/factory-footprint <repo> <none|specs|full>`.
- Anything else upstream's skills do (a hard bug, a prototype, a review): `/ask-matt` routes among them. Where it names `grill-with-docs`, `to-tickets` or `domain-modeling`, the factory's own are `/factory-grill`, `/factory-slice` and `/factory-glossary`.

## 3. Answer

In a few lines: where they are (workspace or repo, footprint, what is in flight), then the command on a line of its own with its real arguments filled in, and one sentence on why that one. Add at most two alternatives. You are done when the person could paste the command as it stands.

When the person has you work on a task after this, run `factory work <task>` first, also each time you move to another repo's task in the same session: it prints the repo's checkout, where its files are and the notices in force.
