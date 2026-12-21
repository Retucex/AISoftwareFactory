---
name: factory-playbook
description: Write or change the playbook that says how a repo, or every repo in a workspace, is tested, released and operated.
argument-hint: "[<repo> | workspace]"
disable-model-invocation: true
---

# Factory Playbook

Guide the operator to a `playbook.md`: what the factory does in test, release and operate, in their own words, linking the scripts, CI jobs, skills and docs they want used. The playbook has no required structure; one sentence is a complete one. This skill is opt-in: a playbook written by hand is followed the same way.

## 1. Pick the playbook

Find the workspace: the folder with `factory.yml` here or above, or the one the session's start context names. Then settle which playbook, from the argument or by asking:

| For | File |
|---|---|
| A repo at footprint `none` | `targets/<repo>/agents/playbook.md` in the workspace |
| A repo at `specs` or `full` | `docs/agents/playbook.md` in the repo's checkout |
| Every repo in the workspace (the default) | `playbook.md` at the workspace root |

The repo's footprint is in `knowledge/repos/<repo>.md`. In a registered repo with no argument, offer that repo's playbook and name the workspace default as the other choice. A repo's playbook wins over the workspace's point by point, so read both when both exist.

Done when you have the file's path and the playbooks that already exist.

## 2. Read the repo

For a repo, read its checkout; for the workspace default, read each registered repo the person names, or none. Look at:

- CI config: what runs on pull requests, on pushes to the main branch, on tags, on a schedule.
- Deploy and release scripts, the release targets of the repo's task runner, a changelog, a version field.
- The contributing guide and any release, deploy, on-call or incident docs.
- How bugs arrive: the tracker in the repo doc, issue templates.

Then say, before asking anything, how the repo seems to test, release and operate, naming the files each point comes from. When you found none of these, say so in one line.

Done when the person has seen what you found, or that you found nothing.

## 3. Ask stage by stage

Read [flows.md](flows.md). For test, then release, then operate:

1. If a playbook exists, quote what it says on this stage and offer "keep it" first.
2. Offer the flows for the stage, the one whose **Fits when** best matches step 2 first (when none matches, in the order `flows.md` lists them), each filled in with what the repo has (the job's name, the script's path). Then always "describe it yourself" and "skip".
3. Take the person's choice and their words. Ask what the playbook needs and does not yet say: what an agent may do without asking, and what it must ask first. Anything not mentioned keeps the ask-first rule, so leave it out rather than writing "ask first" for every action.

A skipped stage gets no text: with nothing written, the default applies there. A stage kept stays as it was, word for word.

Done when each stage has the person's choice.

## 4. Show, then write

Write the playbook in the person's words, short, a line or a few per stage, linking each script, job, skill and doc by its path or URL. A playbook names the tools the operator uses; that is its job. When one existed, change only the stages the person changed and keep the rest of its text and order as they were.

Show the whole file and write it only on a yes. Where the person's choice conflicts with the team's rules or the repo's footprint (pushing to main where the team requires pull requests), say so: the playbook cannot override them.

After writing:

- At `none`, `git -C <repo> status --short` shows nothing new.
- Name the files to commit: in the workspace, or at `specs` and `full` in the repo, through the team's normal review.

You are done when the file is written with what the person agreed, or they declined and nothing was written.
