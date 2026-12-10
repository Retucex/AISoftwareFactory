# CLAUDE.md

Guidance for AI agents (Claude or any other) working in this repository. Read [README.md](README.md) for the project's goal and principles; this file covers how to work here.

## What this repo is

A toolkit (prompts, skills, subagents, tools, templates) for taking software through its full lifecycle: ideation, requirements, research, design, implementation, testing, deployment, maintenance. The repo itself is the product; there is no application code to build or run yet.

## Rules

1. **Stay stack agnostic.** Do not hard-code a model, vendor, language or infrastructure into shared prompts, skills or templates. If something is stack specific, isolate it and name it as such.
2. **Write markdown.** Research, questions, decisions, plans and status updates go in `.md` files, not only in chat. Keep files Obsidian friendly: use relative markdown links (OKF style) and callouts (`> [!note]`).
3. **Follow [docs/conventions.md](docs/conventions.md).** Specs and changes go to OpenSpec, tasks and decisions to Backlog.md, and ideas, research and questions are OKF docs with frontmatter (use `templates/`).
4. **Track progress in Backlog.md.** Change task status with its CLI; its board is the board. Never hand-edit a board.
5. **Save tokens.** Read frontmatter or headings before whole files. Prefer `grep`/search over reading many files. Delegate narrow tasks to focused subagents instead of growing one context. Do not paste large files into replies; link them.
6. **Mark guesses.** When you assume something the owner has not confirmed, flag it with a `> [!question] Guess` callout so it is easy to find and resolve.
7. **Work at any scale.** Nothing should assume a solo developer or a large org. Keep defaults simple, and make team, architecture, API-contract and compliance constraints configurable inputs, normally established during requirements gathering. Never add factory files to a repo whose team has not opted in, and never require teammates to adopt the factory to collaborate (see README principle 7).
8. **Ask before irreversible actions** such as pushing to `main`, deleting files in bulk, or publishing anything outside the repo.

## Conventions

- File names: `kebab-case.md`.
- Dates: ISO 8601 (`2026-12-10`).
- One topic per file; link related files rather than merging them.
