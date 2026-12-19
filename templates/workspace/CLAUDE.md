# CLAUDE.md

This is a factory **workspace** (kind `{{kind}}`; `factory.yml` names its toolkit version). It holds ideas, research, questions, and the specs and tasks of the repos registered in `knowledge/repos/`. It never holds product code.

## Rules

1. **Resolve paths through `knowledge/repos/<repo>.md`.** Its `footprint` key says where that repo's specs, glossary, tasks and map live. At `footprint: none` they are all in `targets/<repo>/` here, and nothing is ever added to the product repo except entries in its `.git/info/exclude`. At `none`, its glossary is `targets/<repo>/GLOSSARY.md` and its decisions are on this workspace's board (`backlog decision create`).
2. **Skills' config for a registered repo is in `targets/<repo>/agents/`.** Read the tracker, triage-label, domain and standards docs there before running factory-slice, triage, implement or wayfinder on that repo, never anything in the product repo.
3. **To resume** (a new session, or `continue`), run `factory next` first, as a plain command (no subshell, `||` or `$(…)`). It lists tasks in progress with their latest note, then ready tasks by priority, then changes ready to archive or not sliced yet. Resume an in-progress task unless the person says otherwise: an in-progress task comes before any To Do task, whatever its priority.
4. **Tasks go in this workspace's Backlog.md** (`backlog/`), labelled with the repo name. Change status with the `backlog` CLI; never hand-edit the board. Create a phase's tasks before doing its work. Every task you create has a description that gives the need and at least one acceptance criterion a reviewer can check; read `templates/task.md` in the toolkit (Toolkit, below) before writing one. **Closing a task whose work is done and checked is part of the task, not an outward-facing action:** when its acceptance criteria are met and its checks pass, close it as the repo's tracker doc says (`targets/<repo>/agents/issue-tracker.md`, "Close as done") without asking first. Leave it open, with a note saying what is missing, only when something is not done or could not be checked.
5. **Product output reads as the team's own work** and goes through the repo's normal channels (branches, PRs with good descriptions, the team's tracker). Code, comments, commit messages and PRs describe the behaviour they change, in the repo's own words; workspace task IDs, the factory and links to this workspace stay in this workspace.
6. **Ideas, research and questions are OKF docs** in `knowledge/`, with frontmatter (templates in the toolkit's `templates/`); run `factory index` after adding one. Use relative markdown links and callouts, never wiki-links.
7. **Mark guesses** with a `> [!question] Guess` callout, in shaped output too (idea docs, proposals, specs, task text): a claim not checked against code, docs or a measurement stays marked until it is checked.
8. **Nothing lasting lives only in chat or in your own memory.** Grilling's result goes in the idea doc; a review finding deferred to another task goes on that task. When the person gives a rule or preference that later sessions need, write it in a file the workspace carries, in the same session: this `CLAUDE.md` for a rule, `knowledge/repos/<repo>.md` for one about a single repo, a decision for a choice. Your tool's memory stays on one machine, so keep only facts about the person or this machine there. See the toolkit's `workflow.md` §2.
9. **Ask before irreversible or outward-facing actions** (pushing, opening or merging PRs, deleting files). Changes to this workspace's own board and docs are neither.
10. **Index first, then bodies.** To find what the workspace knows, read `knowledge/index.md` (one line per doc, from its frontmatter), then open only the docs whose description bears on the question. For any other doc, read its frontmatter or headings before the whole file.
11. **Before building a task, apply the fast-lane test** (the toolkit's `workflow.md` §2): does it change a requirement? A task that changes one is built as a slice of an OpenSpec change, labelled with the change name. When it has no such label, ask instead of building: comment `Q: this changes <requirement>; promote a change first, or build it on the fast lane?`, add `needs-info`, and move on to the next task. A task that changes no requirement (a fix restoring specified behaviour, a refactor, a dependency bump) takes the fast lane.
12. **A decision and the change that builds it name each other.** When you write a proposal, open its What Changes section with a `Decisions:` line naming the decisions the change builds (`Decisions: decision-14`, or `Decisions: none`), and add `change:<name>` to each named decision's Related list (`backlog decision edit <id> --context`; the toolkit's `conventions.md` §5.1). `factory index --check` fails while either side is missing.
13. **When asked to review links**, run `factory index --review --json`. For each candidate, run its `look` commands to read the items, then add the missing link, add a `- no change: <why>` bullet to the decision's Related list, settle the guess, or leave it. End with what you changed and, for each candidate you left, why.
14. **Read a repo's groma map before its code.** For a registered repo's architecture, run `groma view --plain` (systems and relationships) or `groma view <element-id> --plain` (one element, its children and links) in the map's folder: `targets/<repo>/` at `none`, the repo otherwise. Then open only the files the elements name. Name the elements a task touches in its references (`backlog task edit <id> --add-ref groma:<repo>/<element-id>`), and link the elements a change alters from its `design.md`. When a slice that adds, moves or removes a project, module or service merges, run `factory map <repo>`. If the workspace holds code of its own, its map is in `groma/` at its root: run groma there, name its elements `groma:<element-id>`, and refresh it with `factory map .` at the root (`factory map` with no repo refreshes it too).
15. **Record each file you change on its task, where the map reads the board.** This applies in a repo whose `groma plugin list` shows `workSource backlog` (the workspace's own map, or a repo at `full`): groma pins the task to the components that own its modified files. After changing a file, run `backlog task edit <id> --modified-file <path>` with paths from the repo root. The flags replace the whole list, so repeat one for every entry already there (`backlog task view <id> --plain` shows them). Done when the list names every file the task changed.

## Start points

Start from what you are given, read that item, then follow its links. Search or open bodies only when this runs out.

| Given | Start with |
|---|---|
| nothing, or `continue` | `factory next` (rule 3) |
| a task | `backlog task view <id> --plain` |
| a change | `factory links change:<name>` (its specs and tasks, each with the command that opens it) |
| a decision or knowledge doc | `factory links <decision-n or path>` |
| a topic, no item | `knowledge/index.md` (rule 10), `backlog search <words> --plain` (tasks) |
| a registered repo's code | `groma view --plain` to find the element, then `groma view <element-id> --plain` (rule 14 says in which folder) |

## Toolkit

The toolkit's own files are outside this workspace: `factory path <file>` prints where one is. Read `docs/workflow.md` before moving work between stages (idea, change, slices, PR), and `docs/conventions.md` before adding a doc, frontmatter key or label: run `factory path docs/workflow.md`, then read the file it prints. Templates are in `templates/` (`factory path templates` prints the folder).

The pinned tools (`factory`, `backlog`, `openspec`, `groma`) are normally on PATH already. Only if `backlog` is not found, run `eval "$(factory env)"` in that shell first, or `eval "$(~/.local/bin/factory env)"` if `factory` is not found either.
