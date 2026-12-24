# Task

How to write a Backlog.md task. Pass the fields to one `backlog task create` command; Backlog.md writes the file. A task of one registered repo goes on that repo's board (`targets/<repo>/` in the workspace, or the repo itself at footprint `full`); one whose repo is not known, or that has several or none, goes on the workspace's own. Run `backlog` from the folder that holds the board. Search it first (`backlog search "<words>" --plain`): the work may be there already. For splitting work, subtasks and shell quoting, see `backlog instructions task-creation`.

Write for a **cold reader**: someone who has the repo and the board, and never saw this conversation.

## Every task

**Title**: what works once the task is done, in the glossary's terms.

**Description** (`-d`): the need (who hits what, and when), then what the cold reader cannot look up: a constraint, a measurement, what was ruled out and why. The plan is written when the task starts.

- Weak: `Add a --since option to the report.` It says what to build, so the reader cannot judge scope or a simpler way.
- Solid: `The weekly review needs only the last 7 days, but the report always covers all history, so each person cuts it by hand. Dates are UTC, as in the log files.`

When the request does not say why and the repo does not show it, ask the person, or write your reading in the description under a `> [!question] Guess` callout.

**Acceptance criteria** (`--ac`, one line each, at least one): an observable result a reviewer can check, including the tests and docs the task owes.

- Weak: `Search works well.`
- Solid: `Search returns tasks whose title or description holds the words.`

**Labels** (`-l`): on a workspace's own board, the names of the repos when the work belongs to several, or `global` when it belongs to no registered repo; then, on any board, `ready-for-agent`, or `ready-for-human` when it needs a person's judgement or access. Add a kind of work (`build`, `docs`) only when `labels:` in `backlog/config.yml` lists it; `factory index` reports any other.

## When it applies

Leave out a field with nothing to say. A small task is a title, a description, one criterion and its labels.

| Field | Set it when |
|---|---|
| `--doc <path>` | a spec or doc says what to build; the path is from the board's folder |
| `--ref <url or path>` | an issue, finding or file started the task |
| `--ref groma:<element-id>` | a groma map covers the code it touches, one per element; `groma:<repo>/<element-id>` for a map in `targets/<repo>/` |
| `--dep <id>,<id>` | another task must be Done first; that task exists already |
| `--priority <high\|medium\|low>` | you know how it ranks against the board's open tasks |

Describe behaviour rather than files and snippets, which go stale. A snippet that states a decision better than prose (a schema, a state machine) goes in, trimmed to that.

## Fast-lane task

It changes no requirement (a fix that restores specified behaviour, a refactor, a dependency bump), and its description says so:

```sh
backlog task create "The report counts sessions that cross midnight once" \
  -l ready-for-agent \
  -d "Fast lane: restores specified behaviour, no requirement changes. A session that crosses midnight is counted on both days, so weekly totals come out too high." \
  --ac "A session from 23:50 to 00:10 is counted once, on the day it started, and a test covers it" \
  --plain
```

## Slice of an OpenSpec change

Work that changes a requirement is a slice. It carries the change's name as a label, and links each delta spec it builds with `--doc`; the criteria say what to check and leave the requirements to the spec.

```sh
backlog task create "Search finds tasks by their description" \
  -l ready-for-agent,search \
  -d "Slice of change search. People remember what a task was about, not its title, and open tasks one by one to find it." \
  --ac "Search returns tasks whose title or description holds the words" \
  --ac "An end-to-end test covers each scenario of the delta spec" \
  --ac "The user guide describes the search" \
  --doc openspec/changes/search/specs/search/spec.md \
  --priority medium --plain
```

With no change to slice yet, ask whether to promote one first.
