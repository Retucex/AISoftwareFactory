---
name: factory-glossary
description: Domain modeling for a factory workspace and its repos. Use when settling what a term means, writing or editing a GLOSSARY.md, or recording or editing a decision (ADR).
---

# Factory Glossary

Build and sharpen the domain model as you design: challenge terms, invent edge-case scenarios, and write the glossary and decisions down the moment they crystallise. Reading the glossary for vocabulary needs no skill; this one is for changing the model.

## Where things go

Settle this before the first write. The repo is the one the conversation is about, which may not be the folder you are in. Its doc, `knowledge/repos/<repo>.md` in the workspace, gives its `footprint`:

| The model belongs to | Glossary | Decisions (Backlog.md board) |
|---|---|---|
| the workspace itself | `GLOSSARY.md` at the workspace root | the workspace's |
| a repo at `none` | `targets/<repo>/GLOSSARY.md` in the workspace | the repo's, in `targets/<repo>/` in the workspace |
| a repo at `specs` | `GLOSSARY.md` in the repo | the repo's, in `targets/<repo>/` in the workspace |
| a repo at `full` | `GLOSSARY.md` in the repo | the repo's, in the repo |

In the repo, a root `GLOSSARY-MAP.md` means several contexts, each with its own glossary: use the one the topic belongs to, and ask when that is unclear.

A repo no workspace registers has no factory board: use its root `GLOSSARY.md`, and for decisions [ADR-FORMAT.md](ADR-FORMAT.md).

## During the session

**Challenge against the glossary.** When a term conflicts with the glossary, say so at once: "Your glossary defines 'cancellation' as X, but you seem to mean Y. Which is it?"

**Sharpen fuzzy language.** For a vague or overloaded term, propose one canonical term: "You're saying 'account': the Customer or the User?"

**Probe with scenarios.** Stress-test relationships between concepts with specific edge cases that force a precise boundary.

**Cross-reference with code.** When the person says how something works, check that the code agrees, and surface a contradiction: "Your code cancels entire Orders, but you just said partial cancellation is possible. Which is right?"

**Write each term as it settles**, in the glossary file from the table, following the layout the file already has and the rules in [GLOSSARY-FORMAT.md](GLOSSARY-FORMAT.md). The glossary holds what terms mean; how they are built belongs in specs and decisions.

## Decisions

Offer to record a decision only when all three hold:

1. **Hard to reverse**: changing your mind later costs something real.
2. **Surprising without context**: a future reader will wonder why it was done this way.
3. **A real trade-off**: there were genuine alternatives, and one was picked for specific reasons.

Once the person agrees, create it from the folder that holds the board:

```sh
backlog decision create "<the decision, as a sentence>" -s accepted \
  --context "<why it came up, then the Related list>" \
  --decision "<what was decided>" \
  --consequences "<what follows from it>" \
  --alternatives "<each rejected option, and why>"
```

Use `-s proposed` while it waits for someone else's agreement. Multi-line values need real newlines. End the context with a `### Related` heading and one bullet per item the decision rests on or affects (`- TASK-31: <note>`, `- change:<name>`, `- knowledge/research/<doc>.md`). A decision about code a team shares is also published through that team's own channel: tell the person which one.

To change a recorded decision, read it with `backlog decision view <id> --plain`, then `backlog decision edit <id>`: each option replaces its whole section, so pass the full text. A decision that reverses another gets its own record, and the old one `-s superseded --superseded-by <new id>`.

## Finish

Run `factory index` in the workspace and fix what it reports about what you wrote. You are done when every term and decision settled in the session is in its file or on its board, and the index reports nothing about them. A repo no workspace registers has no index to run.
