# Domain docs: {{repo}}

`{{repo}}` is registered at footprint `none`: its domain docs live in the workspace, never in the product repo. Nothing is written to the product repo except entries in its `.git/info/exclude`.

## Before exploring, read these

- **Glossary:** `{{workspace}}/targets/{{repo}}/GLOSSARY.md`, the product's terms.
- **Decisions:** Backlog.md decisions on the repo's board, in `{{workspace}}/targets/{{repo}}/` (`backlog decision list --plain`, run from there), and those that hold for every repo on the workspace's own board, in `{{workspace}}`. Each board counts its own, so outside this folder write "{{repo}}'s decision-1". A decision about shared code is also published through the team's own channel (a PR, or their ADR folder).
- **Specs:** the OpenSpec store `{{repo}}` at `{{workspace}}/targets/{{repo}}/`. Use `--store {{repo}}` with every `openspec` command.
- **The repo doc:** `{{workspace}}/knowledge/repos/{{repo}}.md` (owner, contacts, where to get context).

If a file is missing, carry on without it; do not create it up front.

## Where new terms and decisions go

A resolved term goes in the glossary above, never in a `GLOSSARY.md` in the product repo. A decision goes on the repo's board (`backlog decision create`, run from `{{workspace}}/targets/{{repo}}/`), never in `docs/adr/` in the product repo.

## Use the glossary's vocabulary

When your output names a domain concept (an issue title, a refactor proposal, a test name), use the glossary's term. If a concept you need is missing, either you are inventing language the project does not use, or there is a gap to note for domain modelling.

## Flag decision conflicts

If your output contradicts a recorded decision, say so explicitly rather than overriding it silently.
