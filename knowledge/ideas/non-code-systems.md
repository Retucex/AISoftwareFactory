---
type: idea
title: Repos whose system is not shippable code
description: The lifecycle on pipeline, docs and other non-code repos: what spec, map, test, release and operate mean.
status: new
stage: ideation
priority: medium
tags: [lifecycle, pipelines, ci, docs, groma, openspec, testing]
repos: []
---

## Problem

Every stage of the lifecycle assumes the repo ships code: groma maps code ([decision-16](../../backlog/decisions/decision-16%20-%20A-workspace-has-its-own-groma-map-only-when-it-holds-code-of-its-own.md) sets no map up when no scanner finds any), "build" means "write the code", "test" means running it, and "release" means shipping a binary or package. Many repos have a different kind of system:

- **Pipeline repos**: GitHub Actions reusable workflows, Azure DevOps (ADO) YAML templates, shared CI/CD libraries. Their behaviour is "when this trigger fires, these jobs run with these effects". They usually cannot run on a laptop, they have side effects (deploys, publishes, secrets), and their consumers are other repos.
- **Docs repos**: a user guide, a runbook set, an API portal, a handbook. Their "behaviour" is what a reader can learn or do. They usually describe a system that lives in another repo, so they drift when that repo changes.
- Others with the same gap: infrastructure-as-code, configuration and policy repos, schema or contract repos, prompt and skill repos.

The toolkit is already one of these in part. Most of it is skills, prompts, templates and docs; its release is a GitHub workflow ([docs/distribution.md](../../docs/distribution.md) §1.2) whose only test is a `dry_run`; its prompts are verified by paid agent sessions ([docs/benchmarks.md](../../docs/benchmarks.md)). Each of those answers was found ad hoc.

## Idea

Keep the lifecycle and its tools. For each kind of system, write down what each stage means, so an agent does not have to invent it. The core of this is a **verification ladder**: the steps from cheapest to most real, with the cost and side effects of each, so an agent knows which steps it may run alone and which need a human.

| Stage | Pipeline repo | Docs repo |
|---|---|---|
| Requirements | OpenSpec fits as is: a scenario is trigger → effect ("WHEN a `v*` tag is pushed THEN the release job publishes the binaries and writes their hashes"). Inputs, outputs, secrets and permissions are part of the contract. | Requirements are reader outcomes ("a new Linux user who follows the install page ends with a working `factory doctor`") and coverage ("every command in spec X has a reference page"). |
| Map | Workflows → jobs → steps, triggers, templates and reusable workflows called, with the repos they come from. Parseable without AI (`uses: org/repo/...@v1`, ADO `template:` and `resources.repositories`). | The site's own structure: nav or table of contents (`mkdocs.yml`, `toc.yml`, a sidebar file), plus which system each section describes. |
| Test ladder | 1. Static: schema and lint (actionlint for Actions; ADO YAML preview, which expands templates without running). 2. Local run where one exists (`act` for Actions; ADO has none). 3. Dry-run input in a sandbox branch or fork. 4. Real run. Steps 3 and 4 cost CI minutes and may have side effects. | 1. Build the site with warnings as errors, link check, prose lint. 2. Examples and commands in the docs run in a sandbox (doctest style). 3. A reader walk-through: a fresh agent session follows a page with nothing else and reports where it got stuck. 4. A human review. |
| Release | Tag a version consumers pin (`@v2`, a template ref); a major version needs its consumers moved. | Publish the site; version it beside the system it describes when there are several live versions. |
| Operate | Run history: failure rate, duration, flaky jobs, deprecation warnings from the runner, pinned actions with updates. | Broken links, pages past `stale_after`, pages whose described spec changed since they were written, reader feedback. |

### Where this lives

Most repos are mixed: code plus a `.github/workflows/` folder plus a `docs/` folder. So the kind belongs to a part of a repo, not the whole repo. A proposal:

- A small **system profile** per kind (code, pipelines, docs to start) in the toolkit: generic, stack agnostic text naming the map source, the test ladder and what release means. Stack-specific steps (actionlint, ADO preview, mkdocs) go in adapters, as with any stack detail.
- A repo doc lists the parts that are not code (for example `docs/` is docs, `.github/workflows/` is pipelines); a repo that is all pipelines or all docs says so once.
- `/factory-build` and the test stage read the profile of the part a task touches, and run the ladder's free steps on their own; paid or side-effecting steps are asked for, as benchmarks already are.

> [!question] Guess
> The profile name, the repo doc key that lists parts, and whether a profile is a skill, a template or a section of the workflow doc are all open. `kind` is taken (factory.yml and interface docs), so it cannot be reused for this.

## Why now

The toolkit has hit this three times without naming it: its release workflow, its docs (the user guide upkeep rule), and its prompts (benchmarks). The next registered repo that is mostly pipelines or docs would get a code-shaped flow with no map and no test step that fits. Groma maps just became part of registration, so the "no code, no map" case now shows up as a visible gap.

## Requirements

<!-- Grilling's result: decisions, constraints and open questions. Unchecked claims get a > [!question] Guess callout. -->

Not grilled yet. Open questions to settle:

- Which kinds first? Proposed: pipelines and docs, because the toolkit has both and can dogfood them.
- Does a non-code map come from groma (a scanner for workflow YAML or a docs nav file, if groma takes custom scanners) or from a factory script that writes the same OKF bundle?
- Is a reader walk-through (a fresh agent following a page) a good enough docs test, and how is its result recorded?
- How does an agent iterate on a pipeline it cannot run locally without pushing many trial commits? A scratch branch, a fork, squash before review?
- Who owns the safety rules for pipelines (secrets, `pull_request_target`, deploy permissions): a profile, or the security review?
- Should the toolkit write specs for its own release workflow and docs as the first trial?

> [!question] Guess
> groma has no scanner for CI YAML or docs nav files. Not checked against groma 0.8's scanner list.

> [!question] Guess
> ADO's YAML preview (the pipeline run API with `previewRun`) expands templates without running jobs, so it works as a static check. Not checked.
