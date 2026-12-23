# Knowledge index

> [!note] Generated
> Rebuilt by `factory index` from each doc's frontmatter. Do not edit by hand.

## Ideas

| Doc | Status | Description |
|---|---|---|
| [Backfill specs in a brownfield repo](ideas/brownfield-spec-backfill.md) | new | How a brownfield repo gets its first specs (grow with the work, touched backfill, full backfill) and a backfill skill. |
| [Relationships between repos, and an overseer over many workspaces](ideas/cross-repo-relationships.md) | new | How repos depend on each other (uses, builds, deploys, documents), and acting on it across workspaces. |
| [Register many repos, repos with no origin, and leave no trace](ideas/easier-registration.md) | promoted | Register a folder of repos at once, recognise repos with no origin, and skip the map to leave a repo untouched. |
| [Shipping the factory's own skills](ideas/factory-skills.md) | promoted | Where factory skills live, how releases and adapters ship them, and leaving out forked upstream originals. |
| [Tasks, docs and decisions that belong to no repo](ideas/global-work.md) | promoted | A task can be global, said with a label; one that names neither a repo nor global is reported. |
| [Move a repo between footprints](ideas/move-footprint.md) | exploring | Move a registered repo's specs, glossary, tasks, decisions and map between footprints none, specs and full, either way. |
| [Repos whose system is not shippable code](ideas/non-code-systems.md) | new | The lifecycle on pipeline, docs and other non-code repos: what spec, map, test, release and operate mean. |
| [Notices loaded into every session](ideas/notices.md) | promoted | Short temporary instructions (e.g. "Linux builds only until TASK-41") loaded every session, ending on their own. |
| [Retrospectives as a doc type and a skill](ideas/retrospectives.md) | promoted | A retrospective doc type and a /factory-retro skill that turns a session into findings and follow-up tasks. |
| [A pointer to the workspaces in sessions started outside any repo](ideas/session-pointer.md) | promoted | A session started in ~ or another folder outside git gets a few lines naming the workspaces and their repos. |
| [See what's next across all product repos](ideas/start-anywhere.md) | promoted | factory next covers every registered repo, and works inside a repo and outside any workspace. |
| [Switch between repos in factory view](ideas/view-repo-switch.md) | promoted | factory view shows all work, global work or one repo's, and every list follows the choice. |
| [Work on any registered repo, or on none, from any folder](ideas/work-from-any-folder.md) | promoted | Sessions, tasks and factory view follow the repo being worked on, not the start folder; some work has no repo. |

## Questions

| Doc | Status | Description |
|---|---|---|
| [Backlog.md: references or labels on decisions](questions/backlog-links-on-decisions.md) | open | Draft issue for Backlog.md: let a decision carry references or labels, as a task does. |
| [groma: one file the cpp scanner cannot parse empties the scan](questions/groma-cpp-scan-one-bad-file.md) | open | Draft issue for groma: skip a C++ file that does not parse, and let the scan report the failure. |
| [groma: a map folder outside the repo, and init without AGENTS.md](questions/groma-map-outside-the-repo.md) | open | Draft issue for groma: accept a map path outside the repo, and let init leave AGENTS.md alone. |
| [groma: turn off automatic scanner updates from a command](questions/groma-turn-off-scanner-updates.md) | open | Draft issue for groma: a non-interactive way to set automaticUpdates, so an exact scanner version holds. |
| [groma: JSON output for view](questions/groma-view-json.md) | open | Draft issue for groma: view --json, so other tools can read a map without parsing text. |
| [OpenSpec: show archived changes](questions/openspec-show-archived-changes.md) | open | Draft issue for OpenSpec: let openspec show find a change after it is archived. |

## Research

| Doc | Status | Description |
|---|---|---|
| [Benchmarking the factory and token usage](research/benchmarking-token-usage.md) | draft | What to measure in a factory run, where token numbers come from, how to compare versions, when to clear. |
| [Brownfield slice on TeensyPilot](research/brownfield-slice-teensypilot.md) | stable | What broke taking TeensyPilot at footprint none from install to all twelve built slices (TASK-6.1 to 6.7). |
| [Cloning referenced stores with the machine's git credentials](research/cloning-referenced-stores.md) | stable | When doctor clones or contacts a store's remote today, and whether it should ask, only print, or never clone. |
| [Codex CLI as the second adapter](research/codex-cli-adapter.md) | draft | How Codex CLI loads instructions, skills and hooks and logs tokens, and how each adapter duty maps onto it. |
| [GitHub Copilot CLI as an adapter](research/copilot-cli-adapter.md) | stable | How Copilot CLI loads instructions, skills and hooks and logs tokens, tried hands-on, and what the adapter does. |
| [Design review decisions and tool facts (2026-12-10)](research/design-review-2026-12-10.md) | draft | The 33 owner-approved decisions from the grilling review, and the OpenSpec and Backlog.md facts behind them. |
| [Factory CLI language](research/factory-cli-language.md) | stable | Should tools/factory move off POSIX shell, and to what? C# against TypeScript, Go and Python, with a spike. |
| [How fast the factory CLI is, and where its time goes](research/factory-cli-speed.md) | stable | Baseline times of the factory's reading commands and view, what made them faster, the targets and CI's margin. |
| [GitHub Issues as a repo's tracker (first bridge trial)](research/github-issues-trial.md) | stable | What the first tracker changed in the bridge contract, register and docs, and what the next trackers reuse. |
| [Holistic gap review, 2026-12-15](research/holistic-gap-review.md) | stable | Where the toolkit falls short of the README; lifecycle coverage, missing skills, CI, adoption scale, next steps. |
| [What the factory keeps on a machine](research/machine-wide-layout.md) | stable | Options for where pinned tools live, how factory reaches PATH, where store clones go, and several workspaces. |
| [Matt Pocock skills vs the factory design](research/matt-pocock-skills.md) | stable | What each mattpocock-skills skill does, where it overlaps or conflicts with the factory, and what to adopt. |
| [Onboarding slice on TeensyPilot](research/onboarding-slice-teensypilot.md) | stable | What broke moving TeensyPilot from footprint none to full by hand, and taking a change through at full (TASK-12). |
| [Organisation-wide architecture with groma.md](research/org-architecture.md) | draft | How per-repo groma.md maps roll up into a team and org architecture landscape that agents can query cheaply. |
| [Parallel sessions in git worktrees](research/parallel-sessions-worktrees.md) | stable | Running parallel agent sessions on one repo in git worktrees, and keeping the board consistent; sources and a try. |
| [What decisions are for in the workflow (TASK-160)](research/role-of-decisions.md) | stable | Each step that writes, reads or checks decisions, whether to keep it, and what counts as a decision. |
| [Session handoffs](research/session-handoffs.md) | stable | Does the factory need handoff notes? Tested by starting a fresh session from the board and docs alone. |
| [What a fresh session loads and how agents find their way (TASK-141)](research/session-load-audit.md) | stable | Start context of 63 sessions, what fills it, how agents read docs and find items, and where to save. |
| [What one small session loaded and did (TASK-143)](research/session-load-task-143.md) | stable | Context loaded at start, steps taken and result for a session that added one task, with the waste it showed. |
| [Session start folder](research/session-start-folder.md) | stable | Getting workspace context in sessions started in the product repo, zero footprint; five leads tried hands-on. |
| [Store id clashes across workspaces](research/store-id-clashes.md) | stable | What OpenSpec and doctor do when two workspaces give one store id to different repos, and the options. |
| [Hands-on checks of Backlog.md, OpenSpec stores and groma](research/tool-hands-on-checks.md) | stable | What the installed CLIs do for zero-footprint workspaces, maps, frontier queries, questions and architecture maps. |
| [A unified view over Backlog.md, OpenSpec, groma and trackers](research/unified-work-view.md) | stable | Should the factory build one TUI or local page over tasks, decisions, specs, maps and issues? Options, links, updates. |
| [Writing for agents across the factory](research/writing-for-agents.md) | stable | What writing-for-agents prescribes, each agent-facing factory file checked against it, and what to change. |

## Retrospectives

| Doc | Status | Description |
|---|---|---|
| [Notices session, idea to slices](retros/2026-12-17-notices-session.md) | closed | What an agent lacked taking notices from idea through grilling and promotion to slices. |

## Notices

| Doc | Status | Description |
|---|---|---|
| [Build for Linux only](notices/build-for-linux-only.md) | active |  |
| [Cut a release only when a story needs it](notices/no-unneeded-releases.md) | active |  |
| [Use this repo's own factory](notices/use-the-checkout-factory.md) | active |  |
