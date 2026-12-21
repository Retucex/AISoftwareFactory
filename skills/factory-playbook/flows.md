# Common flows

The flows `/factory-playbook` offers, by stage. Each describes steps; the skill fills in the jobs, scripts and docs the repo has. **Fits when** lists what in the repo points to the flow, for ranking it first.

> [!question] Guess
> These flows come from general practice, not from this toolkit's use (decision-21). Correct the list from real playbooks; a new flow is a new entry here and needs no change to `SKILL.md`.

## Test

### Tests in CI only

The CI runs the tests on each pull request; an agent runs only the tests for what it changed and leaves the full suite to CI.
**Fits when:** a CI job runs the tests on pull requests or pushes.

### A named test for each scenario before archive

Each scenario in the change's specs has a test that names it, and the change is archived only when all of them pass.
**Fits when:** the repo has a test suite and OpenSpec changes, and no CI, or a CI that runs the tests without gating on them.

### A manual checklist before release

A person works through a checklist before each release; the agent prepares it from the change's scenarios and waits for the person's result.
**Fits when:** the repo has no automated tests, or its contributing guide or release docs describe manual checks.

## Release

### Merging is the release

Merging to the main branch ships the work; nothing else is done at release beyond archiving the change.
**Fits when:** a CI job deploys or publishes on each push to the main branch, or the repo is a service with no version numbers.

### Tag, changelog and publish a version

Choose the next version, update the changelog, tag the commit, and let the publishing job (or a script) build and publish it.
**Fits when:** a CI job runs on tags, the repo has a changelog or a version field, or a release script exists.

### Staging, then production after a yes

Deploy to a staging environment, check it, and deploy to production only after the person says yes.
**Fits when:** CI, deploy scripts or docs name more than one environment.

### Another team releases

The repo's team hands the merged work to another team, which releases it; the agent's part ends at the hand-off, which the playbook names.
**Fits when:** the contributing guide or docs say a release, platform or ops team ships the code.

## Operate

### Bugs come in as tasks

Production bugs are reported where the team tracks work and taken as tasks on the normal path, starting with triage.
**Fits when:** always offered; first when the repo has an issue tracker in use or bug-report templates.

### An incident gets a write-up with follow-up tasks

After an incident, write what happened, why, and what changes, and create a task for each follow-up.
**Fits when:** the repo has incident, postmortem or on-call docs, or runbooks.

### Dependency updates in regular batches

Dependency updates are gathered and taken as a batch at a set interval, each batch a task with its tests.
**Fits when:** the repo has a dependency-update bot's config or a lockfile with many dependencies.

### Another team operates

Another team runs the software in production; the agent takes up only the tasks that team files.
**Fits when:** the docs name an ops, platform or SRE team that runs the software.
