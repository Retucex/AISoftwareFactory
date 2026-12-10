# CLAUDE.md

Guidance for AI agents (Claude or any other) working in this repository. Read [README.md](README.md) for the project's goal and principles; this file covers how to work here.

## What this repo is

A toolkit (prompts, skills, subagents, tools, templates) for taking software through its full lifecycle: ideation, requirements, research, design, implementation, testing, deployment, maintenance. The repo itself is the product; there is no application code to build or run yet.

## Rules

1. **Stay stack agnostic.** Do not hard-code a model, vendor, language or infrastructure into shared prompts, skills or templates. If something is stack specific, isolate it and name it as such.
2. **Write markdown.** Research, questions, decisions, plans and status updates go in `.md` files, not only in chat. Keep files Obsidian friendly: wiki-links (`[[note]]`) and callouts (`> [!note]`) are fine.
3. **Always add frontmatter** to new markdown artifacts. Minimum fields:
   ```yaml
   ---
   title: Short human title
   type: idea | requirement | research | decision | question | plan | task | doc
   status: draft | open | in-progress | review | done | archived
   created: YYYY-MM-DD
   updated: YYYY-MM-DD
   tags: []
   ---
   ```
   (Guess: this schema is a starting point; the authoritative version will live in `docs/` once written.)
4. **Track progress on boards.** When you start, move, or finish a work item, update its `status` frontmatter and the relevant board.
5. **Save tokens.** Read frontmatter or headings before whole files. Prefer `grep`/search over reading many files. Delegate narrow tasks to focused subagents instead of growing one context. Do not paste large files into replies; link them.
6. **Mark guesses.** When you assume something the owner has not confirmed, flag it with a `> [!question] Guess` callout so it is easy to find and resolve.
7. **Work at any scale.** Nothing should assume a solo developer or a large org. Keep defaults simple, and make team, architecture, API-contract and compliance constraints configurable inputs, normally established during requirements gathering.
8. **Ask before irreversible actions** such as pushing to `main`, deleting files in bulk, or publishing anything outside the repo.

## Conventions

- File names: `kebab-case.md`.
- Dates: ISO 8601 (`2026-12-10`).
- One topic per file; link related files rather than merging them.
