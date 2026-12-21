# bridges Specification

## Purpose

Read an issue or pull request in a team's own tracker by its URL, so agents see the state the tracker owns without keeping a copy of it (docs/conventions.md §2.6).

Code: `groma:issuecommand`, `groma:githubbridge`.

## Requirements

### Requirement: One contract for every tracker
`factory issue <url>` SHALL read the item through the bridge whose tool the URL belongs to and SHALL print one JSON object with `schemaVersion`, `kind`, `url`, `title` and `state`, in the values `docs/bridges.md` lists, whatever words the tool uses. `schemaVersion` SHALL change when a field is renamed or removed.

#### Scenario: State in the contract's words
- **WHEN** a tool reports a state in its own words, such as `OPEN`
- **THEN** the bridge prints the contract's value, `open`

### Requirement: Issue read
For an issue's URL, a bridge SHALL print `kind: issue`, its title, its `state` (`open` or `closed`) and the names of its `labels`.

#### Scenario: Open issue
- **WHEN** an agent runs `factory issue` on the URL of an open issue labelled `bug` and `ready-for-agent`
- **THEN** it prints the issue's title, `"state":"open"` and `"labels":["bug","ready-for-agent"]`

### Requirement: Pull request read
For a pull request's URL, a bridge SHALL print `kind: pull-request`, its title, its `state` (`open`, `merged` or `closed`), its `review` (`approved`, `changes-requested`, `required` or `none`) and, as `issues`, the URL of each issue that merging it closes.

#### Scenario: Merged and approved
- **WHEN** an agent runs `factory issue` on a merged, approved pull request whose text says `Fixes #12`
- **THEN** it prints `"state":"merged"`, `"review":"approved"` and the URL of issue 12 in `issues`

#### Scenario: Pull request behind an issue URL
- **WHEN** the number in a GitHub issue URL is a pull request's, since the two share one number space
- **THEN** the bridge prints it as a pull request

### Requirement: Only reads, and only the named tracker
A bridge SHALL change nothing in the tracker, SHALL pass the URL to no shell, and SHALL refuse, before it contacts any host, a URL that is not an issue or pull request of its tool. The GitHub bridge SHALL accept only `github.com` and the host in `GH_HOST`.

#### Scenario: Shell characters in a URL
- **WHEN** the argument is `https://github.com/acme/api/issues/1;touch x`
- **THEN** the bridge refuses it, runs nothing and creates no file

#### Scenario: Another host
- **WHEN** the URL names a host that is neither `github.com` nor `GH_HOST`
- **THEN** the bridge refuses it without running `gh`

### Requirement: Clear errors
On failure a bridge SHALL print nothing on standard output, SHALL say on standard error what failed, with the tool's own message when it has one, and SHALL exit non-zero. It SHALL stop waiting for a tool that does not answer within a minute.

#### Scenario: gh missing
- **WHEN** `gh` is not installed
- **THEN** the bridge says so and where to get it, and runs no `gh` from the current folder

#### Scenario: No access
- **WHEN** `gh` answers that the issue cannot be found or the person is not logged in
- **THEN** the bridge passes on that message and exits non-zero
