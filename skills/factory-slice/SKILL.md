---
name: factory-slice
description: Split an OpenSpec change into vertical-slice tasks on the board.
argument-hint: "<change>"
disable-model-invocation: true
---

# Factory Slice

Break an OpenSpec change into **tracer-bullet** tasks: vertical slices, each naming the tasks that **block** it, published to Backlog.md and checked against the change's specs.

Work in the factory workspace: the folder with `factory.yml`, or the one the session's start context names.

## 1. Read the change

The argument names the change; without one, take it from `openspec list`, asking when several have no tasks.

- `factory links change:<change>`: the store that holds it, and any tasks already labelled with it. Slices that exist are kept: add what is missing.
- Its `proposal.md`, each delta `spec.md`, and `design.md` if there is one, read in full. Every `openspec` command on a repo at footprint `none` takes `--store <repo>`; at `specs` or `full`, run it in the repo.
- The board's tracker doc, which rules wherever it differs from the commands below: `targets/<repo>/agents/issue-tracker.md` at `none`, `docs/agents/issue-tracker.md` in the repo otherwise. The workspace's own changes need none.

Done when you can list every requirement and scenario the change adds, modifies or removes.

## 2. Find the code

Where the repo has a groma map, run `groma view --plain` in the folder that holds it (`targets/<repo>/` at `none`, the repo otherwise, the workspace root for its own code), then `groma view <element-id> --plain` for each element the change touches; open only the files those name. Note the element ids for step 5. Use the glossary's terms in titles and descriptions, and respect recorded decisions.

Look for prefactoring: make the change easy, then make the easy change.

## 3. Draft the slices

- Each slice cuts a narrow but COMPLETE path through every layer it needs (schema, API, UI, tests), and is verifiable on its own.
- Each fits one fresh context window.
- Prefactoring comes first.
- Documentation the change makes stale is updated in the slice that makes it stale.
- A blocker is a task that genuinely gates this one.

**A wide refactor is the exception**: one mechanical change whose blast radius spans the codebase, so no vertical slice can land green. Sequence it as **expand–contract**: add the new form beside the old; migrate the call sites in batches, each its own task blocked by the expand; then delete the old form in a task blocked by every batch. If even the batches cannot stay green alone, let them share an integration branch, with a final integrate-and-verify task blocked by all of them.

**Work the change does not cover.** If it serves only this change's intent, amend the proposal and delta specs, run `openspec validate <change> --strict`, and slice that too. If it serves other work or changes the intent, it is its own change, or a fast-lane task when it changes no requirement: put it on the board, make the slice depend on it, and name it in the proposal's Impact.

## 4. Check against the specs, then ask

Read each slice's text against the requirements it builds. Fix a slice that contradicts its spec ("behaviour unchanged" where the spec changes it). Every requirement in the delta specs is covered by at least one slice. A claim nobody checked keeps a `> [!question] Guess` callout.

Present the slices as a numbered list: title, blocked by, what it delivers end to end, the requirements it covers. Ask whether the granularity and the blockers are right, and what to merge or split. Iterate until the person approves; publishing waits for that.

## 5. Publish

Create the tasks in dependency order, blockers first, from the folder that holds the board:

```sh
backlog task create "<what works once it is done>" \
  -l <labels>,<change> \
  -d "Slice of change <change>. <the behaviour it makes work, and what the reader cannot look up>" \
  --ac "<observable criterion>" --ac "<another>" \
  --doc <path to the delta spec it builds> \
  --ref groma:<element-id> \
  --dep <blocker-id>,<blocker-id> \
  --priority <high|medium|low> --plain
```

- **Labels:** the change name, always. For a repo's change on the workspace's board, the repo name. Then `ready-for-agent`, or `ready-for-human` when a slice needs a person's judgement or access. A label for the kind of work (`build`, `docs`) only when `labels:` in the board's `backlog/config.yml` lists it: `factory index` reports any other.
- **Doc:** the delta spec's path from the board's folder, once per spec the slice builds.
- **Groma:** one `--ref` per element the slice touches: `groma:<repo>/<element-id>` for a repo's map at `none`, `groma:<element-id>` for a map beside the board. Only ids step 2 found; leave it out where there is no map.
- **Criteria** are what a reviewer checks, including the tests and docs. They link the spec's requirements through `--doc` instead of restating them.
- Describe behaviour rather than files and snippets, which go stale. A snippet from a prototype that states a decision better than prose (a schema, a state machine) goes in, trimmed to that.

## 6. Finish

Run `factory tasks-md <change>` (add `--repo <repo>` if it says two stores hold the change; at footprint `specs`, run it in the repo), then `factory index`, and fix what they report about the change.

You are done when the change's `tasks.md` lists every slice, each with the change label, a delta spec and its blockers. Show the tasks that can start now (`backlog task list -l <change> --ready --plain`) and the next step: `/implement` with those ids.
