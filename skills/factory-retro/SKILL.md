---
name: factory-retro
description: Retrospective of the current session. Use when the person asks to look back on how the work went, or what could be improved in it.
---

# Factory Retro

Look back on the session you are in and leave a **retrospective**: each gap it showed, and what follows from it. The person's request starts it; other work never does.

Work in the factory workspace: the folder with `factory.yml`, or the one the session's start context names. The toolkit folder is the one the workspace's `CLAUDE.md` names; in the toolkit's own checkout it is the root.

## 1. Collect the gaps

Go back over the whole transcript first, from the first message. A **gap** is a place where the work lacked something, and each has **evidence** in the transcript:

- a check or command that failed, and what it took to pass;
- an earlier artifact copied because nothing said how to do the step;
- a step the workflow asks for that was skipped, or done only loosely;
- something looked up by hand, or asked of the person, that a doc should have said;
- a correction from the person.

Then read the record of what was done (`git log` since the session began, the tasks, changes and decisions it touched) and fix any gap the record contradicts. If an earlier part of the session was summarised away, say so: the record is all you have for it.

Ask the person what felt slow or wrong, in one question, and add what they say. Done when every failed check and every correction in the transcript is on your list or knowingly left off.

## 2. Keep the findings

A gap becomes a **finding** when both hold:

- It would recur in another session, or the person was not told of it at the time.
- This workspace can act on it. A gap in the toolkit itself (its skills, templates, docs or `factory` commands) is a finding only in the toolkit's own workspace. Anywhere else it gets one line of chat after the findings, with no number and no follow-up, and stays out of the doc.

With no finding left, say so, skip to step 5, and write no doc.

## 3. Agree the follow-ups

Search the board for each finding (`backlog search "<words>" --plain`): an open task may cover it. Show the person the findings step 2 kept as a numbered list, each with its evidence and one proposed follow-up:

- **a task**, new or existing, for work to do;
- **a decision**, for a choice that is hard to reverse, surprising without context and a real trade-off;
- **no action**, with the reason.

Wait for their answer. What they decline becomes `no action: <their reason>`.

## 4. Write it down

The doc is `knowledge/retros/<YYYY-MM-DD>-<topic>.md`, dated today.

1. Create what was agreed, and only that: each task with `backlog task create`, as the toolkit's `templates/task.md` says, with `--ref <the doc's path>`; each decision with `backlog decision create`, citing the same path in its Context. Add the path to an existing task with `backlog task edit <id> --add-ref <path>`.
2. Write the doc from the toolkit's `templates/retrospective.md`: one row per finding the person saw numbered in step 3, and one bullet per finding under Follow-ups with the ID the command printed. Set `status: closed` once every finding has its follow-up.

## 5. Move what memory holds

Your tool may keep a memory of its own, on this machine and outside the workspace, which no other machine or person sees. List what this session saved there, and ask the person whether it saved anything else that later sessions need. For each such memory, propose the workspace file that should carry it: the workspace's `CLAUDE.md` for a rule, the repo's `knowledge/repos/` doc for a fact about one repo, a decision for a choice. After the person's yes, write it there, then delete the memory. A memory about the person alone stays where it is.

## 6. Check

Run `factory index` and fix what it reports about the doc. You are done when it passes and every finding has a follow-up. End with the doc's path and the IDs created.
