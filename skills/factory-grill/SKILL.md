---
name: factory-grill
description: Grill an idea until its requirements are settled, and write them to its idea doc.
argument-hint: "<idea doc or topic>"
disable-model-invocation: true
---

# Factory Grill

Run a design-tree interview on an idea, starting from what is already required, and leave the result in the idea doc. Promotion reads that doc, never this conversation.

Work in the factory workspace: the folder with `factory.yml`, or the one the session's start context names. Templates are in the toolkit folder the workspace's `CLAUDE.md` names.

## 1. Open the idea doc

Find the idea through `knowledge/index.md`. If it has no doc yet, write `knowledge/ideas/<kebab-name>.md` from the toolkit's `templates/idea.md`: the problem, the idea and why now, in the person's terms, with the repos it targets in `repos:`.

Set `status: exploring` and `stage: requirements` in its frontmatter. Done when the doc exists with both set.

## 2. Read what is already required

- **Specs:** `openspec list --specs`, then `openspec show <spec> --type spec` for each one the idea touches. For a repo at footprint `none` add `--store <repo>`; at `specs` or `full`, run them in the repo.
- **Changes in flight:** `openspec list`, in the same place. One that touches the same specs is a constraint on this idea, or the idea already under way.
- **Glossary and decisions** for the repo, and the knowledge docs whose index line bears on the idea.

Done when you can name each living requirement the idea would change, or say that none covers it. Tell the person which, in a few lines, before the first question.

## 3. Grill

Call the Skill tool twice: with `grilling` for the interview (under the name your skill list gives it, such as `mattpocock-skills:grilling`), and with `factory-glossary` to keep terms and decisions current as they settle. Follow both. If either did not load, say so and stop here.

Bring step 2 into the interview: where an answer contradicts a living requirement, ask whether the requirement changes.

Write each round's settled answers to the idea doc's **Requirements** section before asking the next round, so an interrupted session loses at most one round.

## 4. Settle the idea doc

Bring **Requirements** to its final shape:

- what must be true when this is built, each item observable from outside;
- the living requirements it changes, by spec;
- the decisions taken, each with its reason, linking the ones recorded on the board;
- what is out of scope;
- open questions, if any.

A claim nobody checked against code, docs or a measurement gets a `> [!question] Guess` callout.

Then run `factory index` and fix what it reports about the doc. Finally read the idea doc back from disk. You are done when every settled branch of the design tree is in its Requirements section, `status` and `stage` are as set in step 1, and the index passes.

End by naming the next step: `/factory-promote <idea>` once the person accepts the idea. If the idea changes no requirement, it needs one task on the fast lane instead.
