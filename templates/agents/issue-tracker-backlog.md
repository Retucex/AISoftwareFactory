# Issue tracker: Backlog.md

<!--
Factory template for the Matt Pocock skills' "Other" tracker doc. `factory register` copies it
to `targets/<repo>/agents/issue-tracker.md` (footprint none) or `docs/agents/issue-tracker.md`
(full) and fills in the placeholders:
  <workspace>  absolute path of the folder holding the repo's `backlog/`: `targets/<repo>/` in the
               factory workspace, or the product repo itself at full
  <repo>       the repo's `repos/` doc name
  <PREFIX>, <prefix>  that board's task prefix (`task_prefix` in backlog/config.yml), upper and lower case
Checked against backlog.md 1.57.4 (see factory.lock.yml). Delete this comment when filled in.
-->

Tasks for `<repo>` live in Backlog.md in `<workspace>`, a board of its own. Use the `backlog` CLI for every operation, never edit task files by hand, and run it from that folder: `cd <workspace>` first (the CLI has no path option). Add `--plain` to every read so the output is text, or `--json` when you need fields.

> [!note] Only where Backlog.md owns status
> This doc applies where Backlog.md is the system of record (footprint `full`, personal workspaces, the toolkit). Where the team's issue tracker owns status, that tracker's doc is used instead, and a Backlog.md task is only a private working copy linking the issue with `--ref`.

## Conventions

- **Create a task**: `backlog task create "<title>" -d "<body>" --plain`. Multi-line bodies need real newlines (`-d "$(cat <<'EOF' ... EOF)"`), not `\n`. Add `--ac "<criterion>"` once per acceptance criterion, and `--ref <url>` for a linked issue or doc. The new ID (`<PREFIX>-<n>`) is in the first line of output. Before writing one, read the toolkit's `templates/task.md` where the factory is installed: it says what the title, description and criteria hold.
  When `<workspace>` is not the product repo, work that is not `<repo>`'s alone goes on the workspace's own board, two folders up, as `TASK-<n>`: labelled with the name of each of its repos, or `global` when it belongs to none.
- **Read a task**: `backlog task view <id> --plain` (description, acceptance criteria, notes, comments, dependencies).
  When `<workspace>` is not the product repo, its task IDs stay on this board: product code, comments and commit messages describe the behaviour the task changes.
- **List tasks**: `backlog task list --plain`, narrowed with `-s "<status>"`, `-l <label>` (repeatable; every label must match), `--parent <id>`, `--ready`, `--unassigned`, or `--search "<text>"`. Full-text search across tasks and decisions: `backlog search "<text>" --plain`.
- **Make a task a child of a parent**: create it with `-p <parent-id>`; the child gets ID `<parent-id>.<n>`. A parent cannot be added later.
- **Blocking**: `--dep <id>[,<id>...]` on create, or `backlog task edit <id> --dep <ids>` (this replaces the list). Unknown IDs are refused, so create blockers first.
- **Comment**: `backlog task edit <id> --comment "<text>" --comment-author "<name>"`.
- **Apply / remove labels**: `backlog task edit <id> --add-label <label>` / `--remove-label <label>`.
- **Start**: `backlog task edit <id> -s "In Progress"`.
- **Close as done**: `backlog task edit <id> -s Done --final-summary "<what was done>"`, after checking its criteria with `--check-ac <n>`. If the task is a slice of an OpenSpec change (labelled with its name), then run `factory tasks-md <change>` to tick it in the change's `tasks.md`; never edit that file by hand. Then run `factory index` from `<workspace>` and settle each `research:` warning it prints, following the toolkit's conventions doc §4.1.
- **Close as rejected**: comment why, `--add-label wontfix`, then `backlog task archive <id>`. An archived task that never reached `Done` **still blocks its dependents**, so first drop it from each dependent's list (`backlog task edit <dependent> --dep <remaining ids>`, or `--clear-deps`).

Statuses are `To Do`, `In Progress` and `Done`; every other state is a label.

## Triage labels

Label strings equal the canonical role names: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. An open question on a task is a comment starting `Q:` plus `needs-info`; the answer is a comment starting `A:`, and the label comes off.

## When a skill says "publish to the issue tracker"

Create one task per ticket with the command above, in dependency order (blockers first), and label slices of an OpenSpec change with the change name. Then run `factory tasks-md <change>` to write the change's `tasks.md` from them. A **spec** is not a task: the factory keeps specs in OpenSpec, so a spec goes in an OpenSpec change's `proposal.md` (see the toolkit's workflow doc, §2) and its tasks link it with `--doc`.

Before creating them, read each ticket's text against the requirements of the spec it names, and fix any ticket that contradicts its spec. A claim in a ticket that nobody has checked keeps a `> [!question] Guess` callout.

## When a review defers a finding

Write it to the task it is deferred to before closing the reviewed one: `backlog task edit <id> --comment "<finding>" --comment-author "<name>"`, or create a task for it if none fits. Never leave a deferred finding only in the session.

## When a skill says "fetch the relevant ticket"

`backlog task view <id> --plain`. Accept `<PREFIX>-7`, `<prefix>-7` or `7`.

Before building it, apply the fast-lane test: a ticket that changes a requirement carries the label of the OpenSpec change it slices. When it has none, comment `Q: this changes <requirement>; promote a change first, or build it on the fast lane?`, add `needs-info`, and leave it unbuilt.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a parent task; its **child** tasks are the tickets. The factory's label names replace upstream's `wayfinder:` prefix.

- **Map**: `backlog task create "<destination>" -l map -d "<Destination / Notes / Not yet specified / Out of scope>" --plain`. Its **Decisions so far** are the map's implementation notes, which only ever grow (`--append-notes`), so the description is rewritten only when the destination or the fog changes.
- **Child ticket**: `backlog task create "<question>" -p <map-id> -l <type>,<ready-for-agent|ready-for-human> -a "" --plain`, where `<type>` is `research`, `prototype`, `grilling` or `task`.
- **Blocking**: native dependencies. Wire them in a second pass once every ticket has an ID: `backlog task edit <child> --dep <blocker-ids>`. A ticket is unblocked when every blocker is `Done`.
- **Frontier query**: `backlog task list --parent <map-id> --ready --unassigned --plain`. It lists only `To Do` tickets whose blockers are all `Done` and that nobody has claimed; the first listed wins (map order is the ordinal).
- **Claim**: `backlog task edit <id> -a @<name> -s "In Progress"`, the session's first write. `<name>` is the person driving the session.
- **Resolve**: `backlog task edit <id> --comment "<answer>" --comment-author "<name>" -s Done --final-summary "<one-line gist>"`, then append a context pointer to the map's decisions: `backlog task edit <map-id> --append-notes "- <id> <ticket title>: <gist>"`. Use the ID, not a file link: file names change when a task is renamed.
