# repo-lookup Specification

## Purpose

Say how commands and hooks find the registered repo a folder is in, with or without an `origin` (decision-5, decision-23).

Code: `groma:repos`, `groma:machine`.

## Requirements

### Requirement: Repo with an origin
A folder in a git repo with an `origin` remote SHALL be in the registered repo whose repo doc has that URL as its `resource:`, in the workspaces listed on the machine. The SSH and HTTPS forms of a URL SHALL count as equal.

#### Scenario: Other form of the URL
- **WHEN** `origin` is `git@github.com:acme/app.git` and a repo doc has `resource: https://github.com/acme/app`
- **THEN** the folder is in that repo

### Requirement: Repo with no origin
A folder in a git repo with no `origin` SHALL be in the registered repo whose recorded checkout on this machine is that repo or, for a worktree, the repo it is a worktree of. The hooks, the guard and every command that looks for the repo a folder is in SHALL find it so.

#### Scenario: Local repo
- **WHEN** `notes`, with no `origin`, is registered at `none` and a session starts in it
- **THEN** the session gets the workspace's context, `factory next` lists its tasks, and the guard refuses a new `openspec/` file in it

#### Scenario: Worktree
- **WHEN** a session starts in a worktree of `notes`
- **THEN** it gets the same context

### Requirement: Moved repo named
When a command finds no registered repo for a git repo with no `origin`, and a listed workspace has a repo registered with no URL whose checkout is not where it was recorded, its message SHALL also name that repo and `factory register <path> --name <repo>`.

#### Scenario: Folder moved
- **WHEN** the folder of `notes` is moved and a person runs `factory next` in it
- **THEN** next exits non-zero and names `factory register <path> --name notes`
