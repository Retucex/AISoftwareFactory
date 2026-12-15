# CLAUDE.md

This is a factory **workspace** (kind `{{kind}}`, toolkit {{toolkit}}). It holds ideas, research, questions, and the specs and tasks of the repos registered in `knowledge/repos/`. It never holds product code.

## Rules

1. **Resolve paths through `knowledge/repos/<repo>.md`.** Its `footprint` key says where that repo's specs, glossary, tasks and map live. At `footprint: none` they are all in `targets/<repo>/` here, and nothing is ever added to the product repo except entries in its `.git/info/exclude`. domain-modeling writes `GLOSSARY.md` and `docs/adr/` at the repo root whatever its config says, so at `none` its glossary is `targets/<repo>/GLOSSARY.md` and each ADR is a decision on this workspace's board (`backlog decision create`).
2. **Skills' config for a registered repo is in `targets/<repo>/agents/`.** Read the tracker, triage-label, domain and standards docs there before running to-tickets, triage, implement or wayfinder on that repo, never anything in the product repo.
3. **To resume** (a new session, or `continue`), run `factory next` first, as a plain command (no subshell, `||` or `$(…)`). It lists tasks in progress with their latest note, then ready tasks by priority. Resume an in-progress task unless the person says otherwise: an in-progress task comes before any To Do task, whatever its priority.
4. **Tasks go in this workspace's Backlog.md** (`backlog/`), labelled with the repo name. Change status with the `backlog` CLI; never hand-edit the board. Create a phase's tasks before doing its work. **Closing a task whose work is done and checked is part of the task, not an outward-facing action:** when its acceptance criteria are met and its checks pass, close it as the repo's tracker doc says (`targets/<repo>/agents/issue-tracker.md`, "Close as done") without asking first. Leave it open, with a note saying what is missing, only when something is not done or could not be checked.
5. **Product output reads as the team's own work** and goes through the repo's normal channels (branches, PRs with good descriptions, the team's tracker). Code, comments, commit messages and PRs describe the behaviour they change, in the repo's own words; workspace task IDs, the factory and links to this workspace stay in this workspace.
6. **Ideas, research and questions are OKF docs** in `knowledge/`, with frontmatter (templates in the toolkit's `templates/`); run `factory index` after adding one. Use relative markdown links and callouts, never wiki-links.
7. **Mark guesses** with a `> [!question] Guess` callout, in shaped output too (idea docs, proposals, specs, task text): a claim not checked against code, docs or a measurement stays marked until it is checked.
8. **Nothing lasting lives only in chat.** Grilling's result goes in the idea doc; a review finding deferred to another task goes on that task. See the toolkit's `workflow.md` §2.
9. **Ask before irreversible or outward-facing actions** (pushing, opening or merging PRs, deleting files). Changes to this workspace's own board and docs are neither.
10. **Index first, then bodies.** To find what the workspace knows, read `knowledge/index.md` (one line per doc, from its frontmatter), then open only the docs whose description bears on the question. For any other doc, read its frontmatter or headings before the whole file.

## Toolkit

Read `{{toolkit_dir}}/docs/workflow.md` before moving work between stages (idea, change, slices, PR), and `{{toolkit_dir}}/docs/conventions.md` before adding a doc, frontmatter key or label. Templates are in `{{toolkit_dir}}/templates/`. The pinned tools (`factory`, `backlog`, `openspec`) are normally on PATH already; only if `factory` is not found, run `eval "$({{release}}/bin/factory env)"` in that shell first.
