# CLAUDE.md

Guidance for AI agents (Claude or any other) working in this repository. Read [README.md](README.md) for the project's goal and principles; this file covers how to work here.

## What this repo is

The toolkit: a distribution (its own skills, prompts, subagents, tools and templates, plus pinned upstream tools) for taking software through its full lifecycle: ideation, requirements, research, design, build, test, release, operate. There is no application code to build or run yet.

It is also its own workspace (`footprint: full`): research and ideas in `knowledge/`, tasks and decisions in `backlog/`, specs in `openspec/`. It never holds other projects' work. Terms are in [GLOSSARY.md](GLOSSARY.md); use them.

## Rules

1. **Stay stack agnostic.** Do not hard-code a model, vendor, language or infrastructure into shared prompts, skills or templates. If something is stack specific, isolate it and name it as such.
2. **Write markdown.** Research, questions, decisions, plans and status updates go in `.md` files, not only in chat. Keep files Obsidian friendly: use relative markdown links only (never wiki-links) and callouts (`> [!note]`).
3. **Follow [docs/conventions.md](docs/conventions.md) and [docs/workflow.md](docs/workflow.md).** Specs and changes go to OpenSpec, tasks and decisions to Backlog.md (`backlog decision`, never `docs/adr/`), and ideas, research and questions are OKF docs with frontmatter (use `templates/`). New frontmatter keys go in the conventions registry first.
4. **Track progress in Backlog.md.** Change task status with its CLI; its board is the board. Never hand-edit a board.
5. **Save tokens.** Read frontmatter or headings before whole files. Prefer `grep`/search over reading many files. Delegate narrow tasks to focused subagents instead of growing one context. Do not paste large files into replies; link them.
6. **Mark guesses.** When you assume something the owner has not confirmed, flag it with a `> [!question] Guess` callout so it is easy to find and resolve.
7. **Work at any scale.** Nothing should assume a solo developer or a large org. Keep defaults simple, and make team, architecture, API-contract and compliance constraints configurable inputs, normally established during requirements gathering. Never add factory files to a repo whose team has not opted in, and never require teammates to adopt the factory to collaborate (see README principle 7).
8. **Ask before irreversible actions** such as deleting files in bulk or publishing anything outside the repo.
9. **Commit and push straight to `main` in this repo.** No feature branches or pull requests here. This is how this repo works, not a toolkit default: product repos still follow [docs/workflow.md](docs/workflow.md) §7 and their team's channels.

## Conventions

- File names: `kebab-case.md`.
- Dates: ISO 8601 (`2026-12-10`).
- One topic per file; link related files rather than merging them.

## Tools

`backlog`, `openspec` and `factory` come from the installed release, not the global `PATH`. Prefix each command with `eval "$(tools/factory/factory env)" &&` (run from the repo root); an agent's shell does not keep env between commands.
