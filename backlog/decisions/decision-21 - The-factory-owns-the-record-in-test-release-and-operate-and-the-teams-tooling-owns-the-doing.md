---
id: decision-21
title: >-
  The factory owns the record in test, release and operate, and the team's
  tooling owns the doing
date: '2026-12-19T21:03:03Z'
status: proposed
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The lifecycle names test, release and operate, but today test is tdd inside implement, release is openspec archive, and operate has nothing. The factory is stack agnostic and runs no infrastructure, so it has to say what it does there and what it hands off.

### Related

- TASK-79: the task that asked
- knowledge/research/holistic-gap-review.md: §2, the gap
- no change: proposed; its follow-ups are created once it is accepted
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
One rule for all three stages: the factory keeps what was required, what was checked, what shipped and what came back. Running it belongs to the team's own tools, which the repo doc names.

- **Test.** The factory owns the link from requirement to check: before a change is archived, each scenario in its delta specs has named evidence, a test or a manual check someone did. It hands off the test framework, CI, environments, and load and security testing.
- **Release.** The factory owns archiving the change, which makes the specs describe what shipped, and can list the changes archived since a given release as material for notes. It hands off version numbers, the changelog's format, publishing, deploying, rollout and rollback.
- **Operate.** The factory owns intake: a bug, an incident's follow-up, a dependency update or a retirement enters as a task and takes the normal path. A fix that restores specified behaviour and a dependency bump take the fast lane; retiring a feature is a change that removes requirements. An incident's lessons are a knowledge doc whose follow-ups are tasks. It hands off monitoring, alerting, on-call, incident response and update bots.

A repo doc may say how its team tests, releases and operates, so agents use those channels. Nothing is required of a repo whose team has not opted in.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
README's lifecycle and workflow.md §1 and §2 say what is the factory's and what is the team's at each stage. Follow-ups to create once accepted: a scenario evidence check before archive (a change, and the largest piece); operate guidance in workflow.md; a place in the repo doc for the team's test, release and operate channels; a list of changes archived since a release (low priority). The factory never claims to deploy or monitor, so a person without such tooling gets no help there.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Record and hand off everything, adding nothing: cheapest, but nothing would check that a scenario was ever tested, which is the one check only the factory can make, since it holds the specs.
- Own the stages with built-in deploy, changelog and monitoring skills: breaks stack agnosticism, and competes with tools teams already have.
- Optional adapters per release or monitoring tool: possible later without undoing this decision, but no workspace has asked for one.
<!-- SECTION:ALTERNATIVES:END -->

