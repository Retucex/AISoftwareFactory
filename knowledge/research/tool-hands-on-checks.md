---
type: research
title: Hands-on checks of Backlog.md, OpenSpec stores and groma
description: What the installed CLIs do for zero-footprint workspaces, maps, frontier queries, questions and architecture maps.
status: stable
stage: research
tags: [backlog-md, openspec, groma, footprint, verification]
repos: []
stale_after: 2027-03-10
sources:
  - title: backlog.md 1.57.4 (npm), run in a scratch git repo on 2026-12-10
    resource: https://github.com/MrLesk/Backlog.md
  - title: "@fission-ai/openspec 2.3.0 (npm), run with an isolated HOME on 2026-12-10"
    resource: https://github.com/Fission-AI/OpenSpec
  - title: groma.md 0.8.0 (npm), run in a scratch product repo on 2026-12-10
    resource: https://github.com/MrLesk/groma.md
  - title: groma.md 0.8.0 with @groma/scanner-csharp 0.2.3 and @groma/scanner-cpp 0.1.1, run on TeensyPilot on 2026-12-16
    resource: https://github.com/MrLesk/groma.md
---

## Question

Do the tools support what the [design review](design-review-2026-12-10.md) assumes? In particular: an OpenSpec store as a subfolder of the workspace, Backlog.md's real frontmatter, dependencies and questions, and groma writing its bundle outside the product repo. All three CLIs were installed into a scratch folder, nothing global, and per-machine config went to a throwaway `HOME`.

## Findings

### Backlog.md 1.57.4

- **Frontmatter keys** (as written to `backlog/tasks/task-1.2 - <title>.md`): `id`, `title`, `status`, `assignee` (a list, written `'@sam'`), `created_date`, `labels`, `dependencies`, `references`, `parent_task_id`, `priority` (lowercase), `ordinal`. JSON output (`--json`, `schemaVersion: 1`) renames some: `assignees`, `parentTaskId`, `createdAt`.
- **Parent and child tasks** are native: `task create -p TASK-1` gives `TASK-1.1`, `TASK-1.2`. `task list --parent TASK-1` filters by parent.
- **Dependencies** are native (`--dep`) and checked: an unknown id is refused.
- **Frontier query** is native: `task list --ready` lists only unblocked tasks. Combined with `--parent` and `--labels` it is wayfinder's frontier. With `--unassigned` or `--assignee`, it supports claims.
- **`--ready` lists only `To Do` tasks** whose blockers are all `Done`. A blocker that is archived without reaching `Done` (a rejected task) keeps its dependents blocked until it is removed from their `--dep` list. A parent can only be set at creation (`task edit` has no `--parent`). Checked 2026-12-11 while writing the [tracker doc](../../templates/agents/issue-tracker-backlog.md).
- **References** (`--ref <url>`) hold an issue tracker URL, as the bridges v1 decision needs.
- **No `task ask`, `answer` or `promote-answer`** in 1.57.4. The earlier research, from the README, was wrong or describes another version. The nearest feature is **comments**: `task edit --comment <text> --comment-author <name>` appends to a `## Comments` block in the task body.
- **Drafts exist** (`backlog draft`, `task demote`), contrary to the earlier note that they are undefined.
- **Decisions:** `backlog decision create` writes `backlog/decisions/decision-1 - <title>.md` with `id`, `title`, `date`, `status: proposed` and Context, Decision and Consequences sections. The commands are create, edit, view, archive, restore, delete and list.
- **Statuses** are `To Do`, `In Progress`, `Done`. `boards/work.base` uses the right keys (`status`, `priority`); its `status == "open"` filter applies only to OKF question docs, which is correct.
- `init` warns that `remote_operations` is on with no git remote, and offers a config switch.

### OpenSpec 2.3.0 stores

- **A store can be a subfolder of the workspace repo.** `openspec store setup app-a --path <workspace>/targets/app-a --no-init-git` created `.openspec-store/store.yaml` (`version`, `id`) and `openspec/`, and registered it in `~/.local/share/openspec/stores/registry.yaml`. `store doctor` reports "Git: not detected" because the subfolder is not a git root, but lists no issues.
- **Zero footprint works.** From inside a separate product repo, `openspec new change add-login --store app-a` created the change in the workspace store. `openspec list --store app-a` read it back. The product repo had no new files.
- Registration is **per machine**, so each teammate who uses a team workspace registers its stores once. That's a job for `doctor`.

### groma 0.8.0

- **The bundle must be `groma/` or `.groma/` in the repo.** `--directory` refuses any other path.
- **A symlink works around this.** `.groma` → `<workspace>/targets/<repo>/groma`, listed in `.git/info/exclude` (local, never committed). `init` and `scan` then wrote every file into the workspace. The [draft issue](../questions/groma-map-outside-the-repo.md) asks groma for a path outside the repo, which would retire this symlink and the `AGENTS.md` undo below.
- **`init` writes an `AGENTS.md`** into the repo (a `<!-- groma:start -->` block telling agents to run `groma agent-instructions`). That breaks zero footprint. Deleting it is safe: `scan` did not recreate it. If the repo already has a tracked `AGENTS.md`, init appends the block to it, which shows up as a change (checked 2026-12-19).
- **The bundle is OKF-shaped:** `index.md` has `okf_version: "0.2"`, `project.md` has `type: Groma Project`, and `config.json` lists scanners.
- **External systems** are declared with `groma add external <name> --overview <md> --technology <text>`, which writes `externals/<id>.md` with `type: C4 System`, `status`, and `groma.id` / `groma.technology`.
- **Scanning needs scanner plugins.** On a bare Node repo (`package.json` with express and pg), `scanner discover` recommended nothing and `scan` found nothing. Only themes are bundled. Real scanning still needs the trial on a real repo (org-architecture §6).

> [!question] Guess
> Not tested: whether OpenSpec's "Git: not detected" matters for store sync or remote features.

### groma 0.8.0 on TeensyPilot, with the pinned scanners (2026-12-16)

TASK-105 reran the trial on TeensyPilot (C#, C++ and Arduino `.ino`), map in `personal-factory/targets/teensypilot/groma` through the excluded `.groma` symlink. The repo showed no change throughout.

- **`scanner discover` recommends by declarations.** It found `csharp` (three `.csproj`) and `cpp` (18 source files) and printed one `installable` line per scanner, tab separated (`--json` exists too). `groma plugin add <npm>@<version>` added each at the lockfile's version in a second or two and recorded it in `config.json` as `"source": "<npm>@<version>"`. Adding a scanner already configured fails (exit 1) and leaves the config alone; `groma plugin update <id> <npm>@<version>` sets an exact version.
- **One file the cpp scanner cannot parse empties its whole run.** The first scan created nothing: `cpp` stopped at an X-macro in `shared/telemetry_frame.h`, then at `telemetry_fields.cpp` that expands it ("saved scanner data kept"). `groma scan` still exits 0. With those two files in the cpp scanner's `exclude` list in `config.json`, the scan created **31 elements: 1 system and 30 components, 0 relationships, 0 flows**. Components are per source file (a `.h` and `.cpp` pair gives two, suffixed with a hash), tests included. The cpp scanner reports "unresolved call evidence" but no relationship.
- **The C# projects are not analysed.** Both app projects are pre-SDK `.csproj` (`CSHARP_UNSUPPORTED_PROJECT`), and the scanner excludes `*Tests/`. So the C# side adds no element.
- **No scanner reads `.ino`** (as TASK-22 noted): the Arduino sketches are only seen through the `.vsarduino.h` files Visual Micro generated.
- **`groma view <id> --plain` writes nothing.** Checksums and mtimes of every map file were the same before and after `groma view --plain` and `groma view main --plain`. So `factory links` and `factory view` can call it safely.
- **Full-screen `groma view` (no `--plain`) does scan.** It bumped `.groma-state/write-revision` like `groma scan` does.
- **The map records no scan point.** No committed file holds a commit or date of the last scan. `.groma-state/write-revision` is a counter bumped by every scan and full-screen view, in a folder its own `.gitignore` (`*`) keeps out of git. A rescan with nothing new rewrites no Markdown file, so file mtimes do not tell either.
- **Scanner versions drift off the pin, after the command exits.** `groma scan` (and the full-screen `groma view`, which scans) starts a detached `groma scanner refresh`. About five seconds after the scan returns, it rewrites `@groma/scanner-csharp@0.2.3` to `0.2.4` in `config.json`, the newest compatible release; the cpp scanner (0.1.1) has no newer one and stayed. `plugin update`, `plugin list` and `view --plain` start no refresh. Early runs looked intermittent because the config was read before the refresh finished.
- **`"automaticUpdates": false` in `config.json` stops it.** groma documents the setting (default `true`; "`false` disables background updates and their follow-up scan"), but only its interactive Plugins screen changes it (web checkbox or `t` in the terminal). With it set, two scans eight seconds apart left 0.2.3 in place. The factory sets it ([decision-15](../../backlog/decisions/decision-15%20-%20The-factory-turns-off-gromas-automatic-scanner-updates-in-each-map-it-sets-up-the-one-write-to-a-tools-file.md)).

## Recommendation

1. **Questions on a task:** replace `backlog task ask` with a task comment. This affects the round 3 decision and the Q10 and Q12 wording. The owner decides.
2. **Ship a Backlog.md tracker doc** built on `--parent`, `--dep`, `--ready`, `--assignee` and `--ref`. All of these exist, so wayfinding on Backlog.md is viable.
3. **Footprint `none` with groma:** register-repo creates the `.groma` symlink, adds it to `.git/info/exclude`, runs `groma init` and then removes the `AGENTS.md` it wrote. Or it skips groma at `none` until upstream offers an outside-repo path. The owner decides.
4. **`doctor`** registers the workspace's OpenSpec stores on each machine.
