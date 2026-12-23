---
name: factory-promote
description: Turn an accepted idea into an OpenSpec change, creating the repo for a new product.
argument-hint: "<idea doc>"
disable-model-invocation: true
---

# Factory Promote

Turn a shaped idea into an OpenSpec change: a proposal and its delta specs. The idea doc is the source, and the change must stand without this conversation. The idea doc and the change's folder are the record of this step, so the board gets its first tasks from `/factory-slice`.

Work in the factory workspace: the folder with `factory.yml`, or the one the session's start context names.

## 1. Check the idea is ready

Read the idea doc the argument names (without one, ask which, from the `exploring` ideas in `knowledge/index.md`). It is ready when its Requirements section settles what must be true, what is out of scope and which decisions were taken. If the section is empty or an open question would change the proposal, stop and name `/factory-grill <idea>`.

Two more ways out:

- It changes no requirement: it takes the fast lane, one task and no change. Say so and stop.
- It holds several intents: propose one change per intent, and promote the ones the person picks.

Check each `> [!question] Guess` callout you can against the code or docs now. A guess still unchecked keeps its callout wherever it is carried.

## 2. Find where the change goes

| The idea is for | Run `openspec` |
|---|---|
| a registered repo at footprint `none` | in the workspace, with `--store <repo>` on every command |
| a registered repo at `specs` or `full` | in the repo |
| a product with no repo yet | in the new repo, after [NEW-PRODUCT.md](NEW-PRODUCT.md) |
| the workspace itself, or anything else that belongs to no registered repo (a **global** change) | at the workspace's root, in its own `openspec/` |

A personal workspace has no `openspec/` until its first global change. When it is missing, create it before any other `openspec` command, at the workspace's root: `openspec init --tools none --no-animation .`

An existing repo no workspace registers is registered first: stop and name `/factory-register <repo>`.

Read each living spec the idea touches (`openspec list --specs`, `openspec show <spec> --type spec`), and the active changes (`openspec list`) that touch the same ones.

## 3. Write the proposal

`openspec new change <name>`: a kebab-case name that says what changes, since it becomes the label of every slice. Then read `openspec instructions proposal --change <name>` and write `proposal.md` with these sections:

- **Why:** the problem, and why now. Link the idea doc, relative to the proposal, where its reader may see it: a proposal inside a shared repo stands alone.
- **What Changes:** the first line is `Decisions: decision-14, decision-15.`, naming the decisions this change builds, or `Decisions: none.` Then the solution and its implementation decisions, as bullets a reader can check.
- **Capabilities:** *New* and *Modified*, one entry per spec. Every user story in the idea lands in one of them.
- **Impact:** affected code and systems (as `groma:` elements where there is a map), testing decisions with the seams agreed, and what is out of scope.

For each decision on the `Decisions:` line, add `- change:<name>: <what it builds>` to its Related list. Read it with `backlog decision view <id> --json`, then pass the whole Context, list included, to `backlog decision edit <id> --context`, which replaces the section.

## 4. Write the delta specs

Read `openspec instructions specs --change <name>` and write one `specs/<capability>/spec.md` per capability. Where deltas go wrong:

- **MODIFIED copies the whole living requirement**, with every scenario, and edits the copy. Archiving replaces the old text with it, so whatever the copy leaves out is lost.
- Each requirement states one behaviour in under 500 characters, using SHALL; examples and edge cases are scenarios.
- A new capability opens with a `## Purpose` of one or two sentences.
- Requirements describe what can be observed. How it is built belongs in the proposal, or in `design.md` when there is more than the proposal can hold.

Run `openspec validate <name> --strict` and fix what it reports until it passes. Then compare the idea's Requirements with the deltas, item by item: each is a requirement, a scenario, an implementation decision in the proposal, or out of scope there. Check the other way too: every requirement traces to an item of the idea, and what the idea puts out of scope appears only under the proposal's out of scope.

## 5. Close the idea

In the idea doc's frontmatter set `status: promoted` and `change: <name>`. Run `factory index` and fix what it reports about the idea, the change and its decisions.

You are done when the change validates with `--strict`, every item of the idea has its place, and the index passes. Show the person the change's path and what it adds or modifies, ask them to review it, and name the next step: `/factory-slice <name>`.
