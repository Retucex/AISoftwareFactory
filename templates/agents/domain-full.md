# Domain docs: {{repo}}

How the skills read this repo's domain documentation.

## Before exploring, read these

- **`GLOSSARY.md`** at the repo root: the product's terms.
- **Decisions:** Backlog.md decisions on this repo's board (`backlog decision list --plain`, then `backlog decision view <id> --plain`, from the repo root).
- **Specs:** `openspec/` at the repo root.

If a file is missing, carry on without it; do not create it up front.

## Where new terms and decisions go

A resolved term goes in `GLOSSARY.md`. A decision goes on this repo's board with `backlog decision create`, run from the repo root. A decision about shared code is also published through the team's own channel.

## Use the glossary's vocabulary

When your output names a domain concept (an issue title, a refactor proposal, a test name), use the glossary's term. If a concept you need is missing, either you are inventing language the project does not use, or there is a gap to note for domain modelling.

## Flag decision conflicts

If your output contradicts a recorded decision, say so explicitly rather than overriding it silently.
