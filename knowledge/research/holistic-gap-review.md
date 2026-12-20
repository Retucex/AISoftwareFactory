---
type: research
title: Holistic gap review, 2026-12-15
description: Where the toolkit falls short of the README; lifecycle coverage, missing skills, CI, adoption scale, next steps.
status: stable
stage: research
tags: [review, roadmap, lifecycle, adoption]
repos: []
stale_after: 2027-01-15
sources:
  - title: README (lifecycle and principles)
    resource: ../../README.md
  - title: workflow.md (stages and what you type)
    resource: ../../docs/workflow.md
  - title: user guide, What works today
    resource: ../../docs/user-guide.md
  - title: Design review 2026-12-10
    resource: design-review-2026-12-10.md
---

## Question

Measured against the README (eight lifecycle stages, seven principles), where is the toolkit thin or missing, and what should come next?

## Findings

The infrastructure is strong: lockfile and pinned install, a native AOT CLI with 328 tests, conventions, the work view and links, a benchmark harness, twelve decisions. One brownfield slice (TeensyPilot) went end to end. The gaps are in the layers on top of that infrastructure.

### 1. The factory's own skills do not exist

`workflow.md` §9 tells people to type `/factory`, `/factory-register`, `/factory-promote`, `/factory-footprint` and `/factory-landscape`. None exists. Three have tasks (TASK-53, TASK-43, TASK-54); `/factory-footprint` and `/factory-landscape` have none. The README layout lists `skills/`, `agents/`, `prompts/` and `bridges/`, and none of those folders exists. Today the flow is upstream skills plus "promotion by hand" (user guide, What works today), so a new user hits a documented command that is not there.

### 2. Lifecycle coverage is lopsided

| Stage | Coverage |
|---|---|
| Ideation, requirements | Good: OKF idea docs, grilling, domain-modeling |
| Research | Good: OKF research notes, status upkeep, index |
| Design | Partial: decisions and OpenSpec; architecture is only research (org-architecture.md), with no task |
| Build | Good: to-tickets, implement, tdd, code-review, tasks-md |
| Test | Thin: tdd inside implement only. Nothing checks a change's OpenSpec scenarios as acceptance tests before archive |
| Release | Thin: "release" means `openspec archive`. Product versioning, changelogs, release notes and deploy are not covered |
| Operate | Missing: no guidance for incidents, bug intake from production, dependency upkeep, or retiring a feature |

> [!note] Settled
> [decision-21](../../backlog/decisions/decision-21%20-%20An-operator-playbook-says-what-the-factory-does-in-test-release-and-operate.md): an operator's playbook says what the factory does in these stages; with none, it keeps the record and hands off the rest.

### 3. No CI runs the tests on push

The only push workflow is `bootstrap`, and it does not run `dotnet test` or `node --test tools/bench`. Tests run only in the `release` workflow, which is why release builds were broken on five platforms for three days before anyone saw it (TASK-73). A push workflow running the tests on Linux, plus macOS and Windows at least weekly, would have caught it.

### 4. Stack agnosticism is unproven

There is one adapter (Claude Code) and one model in practice. The principle is kept in the text but never tested by a second AI tool. A second adapter (any other agent CLI) would show what is Claude-specific in the skills, hooks and usage report.

### 5. Adoption stops at "one person"

Principle 7 describes four steps: personal, at work among non-adopters, team, many teams. Only the first is exercised. Not built yet: the greenfield slice (TASK-11), moving footprint (TASK-12, `/factory-footprint`), team trackers (TASK-74 to 77; no bridge exists), referenced-store paths on each machine (TASK-10), and anything for org scale (landscape, architecture, approval processes). Principle 6's compliance and approval constraints have no conventions or tasks.

### 6. Platforms and onboarding

The bootstrap runs on Linux only (TASK-41). The user guide has not been run by anyone but its author; there is one workspace on one machine. A cold read-through on a fresh machine (or by a second person) is the cheapest test of the onboarding story.

### 7. The toolkit does not fully use its own process

`openspec/specs/` is empty: the toolkit's own capabilities (install, register, refresh, view) have no living specs, though product repos are asked to keep them. The shell CLI is still half retired (TASK-40). README's Status line still says "early bootstrap".

## Recommendation

In order:

1. **CI on push** running the tests (new task). Cheap, and it would have prevented TASK-73.
2. **Finish TASK-52**, then **TASK-53 `/factory`** and **TASK-54 `/factory-promote`**, so the documented flow works without hand steps.
3. **TASK-11, the greenfield slice**, the other half of the core promise.
4. **Decide the scope of test, release and operate** (new decision): what the factory does in each, even if minimal. Then add at least spec-scenario checks before archive.
5. **Fix the README**: layout and status should match the repo (new docs task).
6. **TASK-74, GitHub Issues trial**, which starts the team-adoption path; then `/factory-footprint` (new task) and TASK-12.
7. Later: a second adapter, macOS and Windows bootstrap, org scale (landscape, compliance), and specs for the toolkit itself.
