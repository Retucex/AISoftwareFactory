---
updated_date: '2026-12-20T04:53:34Z'
title: An operator playbook says what the factory does in test, release and operate
id: decision-21
date: '2026-12-19T21:03:03Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
The lifecycle names test, release and operate, but today test is tdd inside implement, release is openspec archive, and operate has nothing. Teams differ most in these stages, and the toolkit is stack agnostic. The owner wants what happens here to be up to the operator (the person or team running the factory): free text, skills, scripts and the like, set at setup or at any later point, with an optional guide through common flows (2026-12-20).

### Related

- TASK-79: the task that asked
- knowledge/research/holistic-gap-review.md: §2, the gap
- TASK-169: agents follow the playbook; TASK-170: the wizard
- change:operator-playbook: builds all of it: the playbook's place, the rule to follow it, and the wizard
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
What the factory does in test, release and operate is up to the operator, who writes it in a **playbook**: a markdown file in their own words, linking whatever they want used. The toolkit sets no fixed scope.

- **Text first, anything attached.** Plain text is enough. It can also link skills, scripts, CI jobs and docs: "to release, run `scripts/release.sh`, then use the `release-notes` skill". It has no schema, and no command parses it. It may name tools and vendors, since it belongs to the operator, not to the toolkit.
- **Where it lives.** One `playbook.md` per repo, beside the skills' config for that repo, so it follows the footprint: in the workspace at `none`, in the repo at `specs` and `full`. A `playbook.md` at the workspace root is the default for all its repos; where the two differ, the repo's wins. What it links lives where the operator likes, within the footprint.
- **An opt-in wizard.** `/factory-playbook` guides the operator through it, at setup (`/factory-register` offers it) or at any later point. It reads what the repo already has (CI, deploy scripts, contributing guide) and says how the repo seems to test and release. Then, stage by stage, it offers the common flows below, the one that fits first, and always "describe it yourself" and "skip". It shows the playbook before writing it. Run again, it changes the existing playbook instead of starting over.
- **Never needed.** The operator can write or edit the file by hand, or tell an agent what they want in any session; the agent writes it down in the same session.
- **The operator sets the freedom, per action.** "Deploy to staging freely, ask before production, never touch the database." Anything not mentioned keeps the ask-first rule for irreversible and outward-facing actions. A playbook never widens a repo's footprint or overrides its team's rules.
- **Text hardens into tools.** When an agent notices it is repeating the same playbook steps, it offers to turn them into a script or skill and link it. It does so only on a yes.
- **With no playbook.** The factory keeps the record and hands off the rest: tests as the change's specs ask, archiving the change at release, and bugs, incident follow-ups, dependency updates and retirements entering as tasks on the normal path. It deploys and monitors nothing.

The common flows describe steps, never a tool; the wizard fills in the tools the repo has:

| Stage | Flows offered |
|---|---|
| Test | tests in CI only; a named test for each scenario before archive; a manual checklist before release |
| Release | merging is the release; tag, changelog and publish a version; staging, then production after a yes; another team releases |
| Operate | bugs come in as tasks; an incident gets a write-up with follow-up tasks; dependency updates in regular batches; another team operates |

> [!question] Guess
> These flows come from general practice, not from this toolkit's use. Start with them and correct the list from real playbooks.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
README's lifecycle and workflow.md §1 and §2 say that the playbook sets these stages, and give the default. Follow-ups to create once accepted: an OpenSpec change for the playbook (the file and its place, the `/factory-playbook` skill with its flows, the offer in `/factory-register`, the rule that agents read the playbook before testing, releasing or taking up production work, and the user guide), and the term in GLOSSARY.md.

The factory can now deploy or watch production where an operator asks for it, with their tools and access. Results depend on how clear the playbook is, and no command can check that it was followed. The toolkit has one more skill and a list of flows to maintain.

Left for later, with nothing here in their way: a playbook for the other stages, which could clash with the flow the factory already has there; timed work ("each Monday"), which for now needs the operator's own scheduler or CI to start it; and complete example playbooks, drawn from real use.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- One fixed scope, where the factory owns the record and the team's tooling owns the doing (the first draft): predictable, but decides for every team what only the team knows. It stays as the default with no playbook.
- Free text in the repo doc with no guide (the second draft): simplest, but a blank question is hard to answer, and it does not say that skills and scripts belong.
- A wizard everyone goes through at setup: more playbooks written, but it slows down those who do not need one yet.
- Structured settings (keys in `factory.yml` or frontmatter): checkable, but covers only what the toolkit thought of.
- Built-in deploy, changelog and monitoring skills: breaks stack agnosticism, and competes with tools teams already have.
<!-- SECTION:ALTERNATIVES:END -->

