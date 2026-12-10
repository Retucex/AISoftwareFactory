---
title: AISoftwareFactory
type: readme
status: draft
updated: 2026-12-10
tags: [meta, overview]
---

# AISoftwareFactory

A collection of tools, prompts, skills, subagents and conventions that take a piece of software through its whole lifecycle with AI agents doing most of the work and humans steering.

## Lifecycle

The factory covers every stage, from first idea to long-term upkeep:

1. **Ideation**: capture and shape raw ideas.
2. **Requirements**: turn an idea into clear, testable requirements.
3. **Research**: investigate options, prior art, libraries and risks.
4. **Design**: decide architecture and record decisions.
5. **Implementation**: write the code.
6. **Testing**: verify behaviour against the requirements.
7. **Deployment**: ship it.
8. **Maintenance**: fix, update and evolve it over time.

> [!question] Guess
> "Design" is not in the original list of stages. It was added because architecture decisions usually sit between research and implementation. Remove it if you would rather fold it into Research.

## Principles

### 1. Stack agnostic
Nothing in the factory assumes a particular model, vendor, language, framework or infrastructure. Prompts and skills describe *what* to do; stack-specific details live in small, swappable adapters.

### 2. Markdown files are king
Every artifact the factory produces (ideas, requirements, research notes, questions, decisions, plans, status) is a plain `.md` file. Humans and agents communicate through these files, not through chat logs. The repo should open cleanly as an [Obsidian](https://obsidian.md) vault: wiki-links, callouts and tags are welcome.

### 3. Frontmatter for cheap sorting and filtering
Every markdown artifact starts with YAML frontmatter (type, status, dates, tags, links). Agents and tools can then find, sort and filter files by reading only the frontmatter, without loading whole documents into context.

### 4. Kanban boards for progress
Work items move across kanban-style boards (for example `backlog → in progress → review → done`). Boards are markdown too, so they render in Obsidian and stay diff-friendly in git.

Decided: work items and the board live in [Backlog.md](https://github.com/MrLesk/Backlog.md), specs in [OpenSpec](https://github.com/Fission-AI/OpenSpec), and the factory's own docs use the Open Knowledge Format. See [docs/conventions.md](docs/conventions.md).

### 5. Minimize context and token usage
Agents should load the least they need to do the job well: frontmatter before bodies, summaries before full documents, focused subagents instead of one giant context. Quality comes first, but waste is a bug.

### 6. Scales from solo to enterprise
The same factory works for one person on a side project and for a company with many teams, differing architectures, APIs and standards to respect, and approval processes. Defaults stay lightweight for solo use; organizational constraints are opt-in. Most of that context (which teams own what, which architectures and API contracts apply, what compliance is needed) is captured during requirements gathering and then honoured by every later stage.

### 7. Adopt one person at a time, never silo anyone
Adoption is gradual: one engineer on personal work, then at work while teammates carry on as normal in the same repos, then their team, then more teams. Every step must be painless, for greenfield and brownfield code. The factory leaves no footprint in repos whose team has not opted in, and its output reaches others through their normal channels (code, pull requests, their existing tracker), so nobody has to adopt it to collaborate with someone who has. See [docs/conventions.md](docs/conventions.md) §2.

## Repository layout

> [!question] Guess
> This layout is a proposal and nothing below exists yet except the top-level files.

```text
README.md        This file: goal and principles
CLAUDE.md        Instructions for AI agents working in this repo
LICENSE          License (placeholder, to be chosen)
docs/            Conventions: which tool owns what, OKF frontmatter, file naming
prompts/         Reusable prompts, grouped by lifecycle stage
skills/          Agent skills, grouped by lifecycle stage
agents/          Subagent definitions
tools/           Scripts and helpers (stack agnostic where possible)
adapters/        One folder per AI tool (adapters/<tool>/) for tool-specific setup
templates/       OKF templates for ideas, research and questions
```

## Status

Early bootstrap. See open questions in this README (marked **Guess**) for decisions still to make.

## License

Not chosen yet. See [LICENSE](LICENSE).
