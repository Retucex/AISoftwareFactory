---
title: AISoftwareFactory
type: readme
status: draft
updated: 2026-12-10
tags: [meta, overview]
---

# AISoftwareFactory

A distribution that takes a piece of software through its whole lifecycle with AI agents doing most of the work and humans steering. It assembles proven tools ([OpenSpec](https://github.com/Fission-AI/OpenSpec), [Backlog.md](https://github.com/MrLesk/Backlog.md), the [Matt Pocock skills](https://github.com/mattpocock/skills), [groma.md](https://github.com/MrLesk/groma.md)), pins and installs them, and fills the gaps between them: workspaces outside the code, gradual adoption, living specs, and multi-repo landscapes. See [docs/distribution.md](docs/distribution.md).

## Lifecycle

The factory covers every stage, from first idea to long-term upkeep. Stages are labels for what kind of work something is, not gates that must happen in order:

1. **Ideation**: capture and shape raw ideas.
2. **Requirements**: turn an idea into clear, testable requirements.
3. **Research**: investigate options, prior art, libraries and risks.
4. **Design**: decide architecture and record decisions.
5. **Build**: write the code.
6. **Test**: verify behaviour against the requirements.
7. **Release**: ship it.
8. **Operate**: fix, update and evolve it over time.

How work moves through them is in [docs/workflow.md](docs/workflow.md).

## Principles

### 1. Stack agnostic
Nothing in the factory assumes a particular model, vendor, language, framework or infrastructure. Prompts and skills describe *what* to do; stack-specific details live in small, swappable adapters.

### 2. Markdown files are king
Every artifact the factory produces (ideas, requirements, research notes, questions, decisions, plans, status) is a plain `.md` file. Humans and agents communicate through these files, not through chat logs. The repo should open cleanly as an [Obsidian](https://obsidian.md) vault: callouts and tags are welcome; links are relative markdown links, never wiki-links, so they also work on Git hosts.

### 3. Frontmatter for cheap sorting and filtering
Every markdown artifact starts with YAML frontmatter (type, status, dates, tags, links). Agents and tools can then find, sort and filter files by reading only the frontmatter, without loading whole documents into context.

### 4. Kanban boards for progress
Work items move across a kanban board (`To Do → In Progress → Done`). Boards are markdown too, so they render in Obsidian and stay diff-friendly in git.

Decided: work items and the board live in [Backlog.md](https://github.com/MrLesk/Backlog.md), specs in [OpenSpec](https://github.com/Fission-AI/OpenSpec), and the factory's own docs use the Open Knowledge Format. See [docs/conventions.md](docs/conventions.md).

### 5. Minimize context and token usage
Agents should load the least they need to do the job well: frontmatter before bodies, summaries before full documents, focused subagents instead of one giant context. Quality comes first, but waste is a bug.

### 6. Scales from solo to enterprise
The same factory works for one person on a side project and for a company with many teams, differing architectures, APIs and standards to respect, and approval processes. Defaults stay lightweight for solo use; organizational constraints are opt-in. Most of that context (which teams own what, which architectures and API contracts apply, what compliance is needed) is captured during requirements gathering and then honoured by every later stage.

### 7. Adopt one person at a time, never silo anyone
Adoption is gradual: one engineer on personal work, then at work while teammates carry on as normal in the same repos, then their team, then more teams. Every step must be painless, for greenfield and brownfield code. The factory leaves no footprint in repos whose team has not opted in, and its output reaches others through their normal channels (code, pull requests, their existing tracker), so nobody has to adopt it to collaborate with someone who has. See [docs/conventions.md](docs/conventions.md) §2.

## Repository layout

Toolkit content is in flat folders by kind; each file's `stage` frontmatter says which stage it serves. Folders are created when their first file lands.

```text
README.md        This file: goal and principles
CLAUDE.md        Instructions for AI agents working in this repo
GLOSSARY.md      Canonical terms
LICENSE          Apache-2.0
docs/            Conventions, workflow, distribution, user guide
skills/          The factory's own agent skills
agents/          Subagent definitions
prompts/         Reusable prompts
templates/       OKF templates for ideas, research, questions and repos
tools/           Scripts (index rebuild, frontmatter validation, install, doctor)
adapters/        One folder per AI tool or stack (adapters/<tool>/)
bridges/         One folder per team issue tracker or wiki (bridges/<tool>/)
boards/          Obsidian views over the board
```

This repo is also its own workspace (`footprint: full`): its ideas and research are in `knowledge/`, its tasks and decisions in `backlog/`, its specs in `openspec/`. It never holds other projects' work.

## Status

Early bootstrap: the design is settled (see [the design review](knowledge/research/design-review-2026-12-10.md)); work is tracked in `backlog/`.

To use the factory on your own products, start with the [user guide](docs/user-guide.md).

## License

[Apache-2.0](LICENSE).
