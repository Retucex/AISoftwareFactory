---
id: TASK-170
title: >-
  /factory-playbook guides an operator through common flows and writes their
  playbook
status: Done
assignee: []
created_date: '2026-12-20T04:44:15Z'
updated_date: '2026-12-21T02:49:08Z'
labels:
  - ready-for-agent
  - operator-playbook
dependencies:
  - TASK-169
references:
  - >-
    backlog/decisions/decision-21 -
    An-operator-playbook-says-what-the-factory-does-in-test-release-and-operate.md
documentation:
  - openspec/changes/archive/2026-12-20-operator-playbook/specs/playbook/spec.md
modified_files:
  - skills/factory-playbook/SKILL.md
  - skills/factory-playbook/flows.md
  - skills/factory-playbook/agents/openai.yaml
  - skills/factory-register/SKILL.md
  - skills/factory/SKILL.md
  - docs/workflow.md
  - docs/user-guide.md
  - README.md
priority: medium
ordinal: 188000
---

## Description

<!-- SECTION:DESCRIPTION:BEGIN -->
Slice of change operator-playbook (decision-21). A blank page is hard to fill, so an operator who wants a playbook needs a guide. It is opt-in: nobody has to run it. The common flows are in the change's proposal, describe steps and never a tool, and are still marked there as a guess.
<!-- SECTION:DESCRIPTION:END -->

## Acceptance Criteria
<!-- AC:BEGIN -->
- [x] #1 /factory-playbook reads the repo's CI, deploy scripts and contributing guide, and says how the repo seems to test and release before asking anything
- [x] #2 For each of the three stages it offers the common flows, the best fit first, and always 'describe it yourself' and 'skip'
- [x] #3 It shows the playbook before writing it, and run again it changes the existing playbook instead of starting over
- [x] #4 /factory-register offers it once, and registration completes the same when the person declines
- [x] #5 The skill names no vendor or tool as part of a flow
- [x] #6 The user guide and workflow.md §8 and §9 describe /factory-playbook
- [x] #7 Only a person typing /factory-playbook starts it, and /factory names it
- [x] #8 It writes a playbook for one repo or the workspace's default, as the person chooses
- [x] #9 It is tried by hand on a repo with CI, on a repo with nothing to read, and a second time on an existing playbook, with the results in this task's notes
- [x] #10 claude plugin validate skills passes, and workflow.md no longer marks the wizard as planned
<!-- AC:END -->

## Implementation Notes

<!-- SECTION:NOTES:BEGIN -->
Dry walk-through (AC #9), by an agent following SKILL.md step by step on scratch repos, not a live /factory-playbook session:
- Repo with CI (footprint none, scratch workspace): step 2 found the test job on pull requests, the publish job on v* tags, CHANGELOG.md, the version in package.json and CONTRIBUTING's 'tag vX.Y.Z'. Ranked first: tests in CI only; tag, changelog and publish a version (the spec's release-job scenario); bugs come in as tasks. Operate skipped: the written playbook (targets/ci/agents/playbook.md) has no operate text, and git status in the repo showed nothing new.
- Repo with nothing (README only): step 2 says it found no CI, script or guide; flows still offered. Found a gap: 'another team releases/operates' had 'nothing in the repo deploys' as a fit, which would rank it first in an empty repo. Fixed: dropped that fit, and SKILL.md now says flows with no match keep flows.md's order.
- Re-run on an existing hand-written docs/agents/playbook.md (full): each stage quoted with 'keep it' first; changing only release, a diff of before/after showed one line changed, test and operate kept word for word.
claude plugin validate skills: passed (one warning about skills/README.md lacking an install line, there before this task).
Left for the parent: workflow.md §1 still says '(planned, TASK-170)' (§1 was out of bounds for this slice), so AC #10 is not ticked; README's 'Working today' list does not name /factory-playbook.

AC 9 was a dry walk-through of the skill's steps on scratch repos, not a live /factory-playbook session; a live try is still worth doing.
<!-- SECTION:NOTES:END -->
