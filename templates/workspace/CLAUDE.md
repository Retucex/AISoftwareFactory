# CLAUDE.md

This is a factory **workspace** (kind `{{kind}}`; `factory.yml` names its toolkit version). It holds ideas, research, questions, and the specs and tasks of the repos registered in `knowledge/repos/`. It never holds product code.

## Rules

1. **Resolve paths through `knowledge/repos/<repo>.md`.** Its `footprint` key says where that repo's specs, glossary, tasks and map live. At `footprint: none` they are here, in `targets/<repo>/`: specs, map, glossary (`targets/<repo>/GLOSSARY.md`), and the repo's own board with its tasks and decisions. Nothing is added to that product repo except entries in its `.git/info/exclude`.
2. **Skills' config for a registered repo is in `targets/<repo>/agents/`,** never in the product repo. Read the tracker, triage-label, domain and standards docs there before running factory-slice, triage, implement or wayfinder on that repo.
3. **To resume** (a new session, or `continue`), run `factory next` first, as a plain command (no subshell, `||` or `$(…)`). Unless the person says otherwise, resume a task in progress before any To Do task, whatever its priority. **Before working on a task, run `factory work <id>`**, also when you move to another repo's task in the same session: it prints the repo's checkout, where its files are and the notices in force.
4. **A repo's tasks and decisions go on its own Backlog.md board**: in `targets/<repo>/` here at `none` and `specs`, in the repo at `full`. The ID's prefix names the board (`API-12`). This workspace's own board holds the rest as `TASK-<n>`: work whose repo is not known yet, work of several repos (labelled with their names), and work of no registered repo (labelled `global`). `backlog` works on the board of the folder it runs in, so `cd` there first. Change them with the `backlog` CLI, never by hand. Create a phase's tasks before doing its work. Every task has a description that gives the need and at least one acceptance criterion a reviewer can check; read `templates/task.md` in the toolkit before writing one. **Closing a task is part of the task:** when its criteria are met and its checks pass, close it without asking, as the repo's tracker doc says (`targets/<repo>/agents/issue-tracker.md`, "Close as done"). Leave it open, with a note saying what is missing, only when something is not done or could not be checked.
5. **Product output reads as the team's own work** and goes through the repo's normal channels (branches, PRs with good descriptions, the team's tracker). Code, comments, commit messages and PRs describe the behaviour they change, in the repo's own words; workspace task IDs, the factory and links to this workspace stay here.
6. **Ideas, research and questions are OKF docs** in `knowledge/`, with frontmatter (templates in the toolkit's `templates/`); run `factory index` after adding one. Use relative markdown links and callouts, never wiki-links.
7. **Mark guesses** with a `> [!question] Guess` callout, also in idea docs, proposals, specs and task text: a claim stays marked until it is checked against code, docs or a measurement.
8. **Nothing lasting lives only in chat or in your own memory.** Grilling's result goes in the idea doc; a review finding deferred to another task goes on that task. When the person gives a rule or preference that later sessions need, write it in a file the workspace carries, in the same session: this `CLAUDE.md` for a rule, `knowledge/repos/<repo>.md` for one about a single repo, a decision for a choice. Your tool's memory is for facts about the person or this machine.
9. **Ask before irreversible or outward-facing actions** (pushing, opening or merging PRs, deleting files). Changes to this workspace's own board and docs are neither.
10. **Index first, then bodies.** To find what the workspace knows, read `knowledge/index.md` (one line per doc), then open only the docs whose description bears on the question. Read any other doc's frontmatter or headings before the whole file.
11. **Before building a task, apply the fast-lane test:** does it change a requirement? If not (a fix restoring specified behaviour, a refactor, a dependency bump), it takes the fast lane. If so, it is built as a slice of an OpenSpec change, labelled with the change name. With no such label, ask instead of building: comment `Q: this changes <requirement>; promote a change first, or build it on the fast lane?`, add `needs-info`, and move on to the next task.
12. **A decision and the change that builds it name each other.** Open a proposal's What Changes section with a `Decisions:` line naming the decisions the change builds (`Decisions: decision-14`, or `Decisions: none`), and add `change:<name>` to each one's Related list, as `docs/conventions.md` §5.1 in the toolkit says. `factory index --check` fails while either side is missing.
13. **When asked to review links**, run `factory index --review --json`. For each candidate, read the items with its `look` commands, then add the missing link, add a `- no change: <why>` bullet to the decision's Related list, settle the guess, or leave it. End with what you changed and why you left the rest.
14. **Read a repo's groma map before its code.** In the map's folder (`targets/<repo>/` at `none`, the repo otherwise), run `groma view --plain` (systems and relationships) or `groma view <element-id> --plain` (one element), then open only the files the elements name. Name the elements a task touches in its references (`backlog task edit <id> --add-ref groma:<repo>/<element-id>`), and link those a change alters from its `design.md`. When a slice that adds, moves or removes a project, module or service merges, run `factory map <repo>`. A map of the workspace's own code is in `groma/` at its root: its elements are `groma:<element-id>`, and `factory map .` refreshes it.
15. **Record each file you change on its task, where the map reads the board:** a repo whose `groma plugin list` shows `workSource backlog` (the workspace's own map, or a repo at `full`). Run `backlog task edit <id> --modified-file <path>` with paths from the repo root. The flags replace the whole list, so repeat one for every entry already there. Done when the list names every file the task changed.
16. **Follow the playbook in test, release and operate.** Before testing, releasing or taking up production work, read `docs/workflow.md` §1 in the toolkit (the defaults, and how to work with a playbook), then the repo's `playbook.md` and this workspace's, where they exist. The repo's is `targets/<repo>/agents/playbook.md` at `footprint: none`, `docs/agents/playbook.md` in the repo at `specs` and `full`; `playbook.md` at this workspace's root is the default for all repos, and where the two differ the repo's wins.
    - Skip rule 9's ask only for an action the playbook clearly allows; an action it does not mention keeps the ask-first rule. A playbook never widens a repo's footprint or overrides its team's rules: follow those, and name the conflict.
    - Never stop only because there is no playbook: do the default. Write what the person says about these stages in the playbook, in the same session.

## Start points

Start from what you are given, read that item, then follow its links. Search or open bodies only when this runs out.

| Given | Start with |
|---|---|
| nothing, or `continue` | `factory next` (rule 3) |
| a task | `backlog task view <id> --plain`, in the folder of its board (rule 4); before working on it, `factory work <id>` (rule 3) |
| a change | `factory links change:<name>` (its specs and tasks) |
| a decision or knowledge doc | `factory links <decision-n or path>` |
| a topic, no item | `knowledge/index.md` (rule 10), `backlog search <words> --plain` (tasks) |
| a registered repo's code | `groma view --plain` to find the element, then `groma view <element-id> --plain` (rule 14) |

## Toolkit

The toolkit's files are outside this workspace; `factory path <file>` prints where one is. Read `docs/workflow.md` before moving work between stages (idea, change, slices, PR), and `docs/conventions.md` before adding a doc, frontmatter key or label: run `factory path docs/workflow.md`, then read the file it prints. Templates are in `templates/`.

The pinned tools (`factory`, `backlog`, `openspec`, `groma`) are normally on PATH. Only if `backlog` is not found, run `eval "$(factory env)"` in that shell first, or `eval "$(~/.local/bin/factory env)"` if `factory` is not found either.
