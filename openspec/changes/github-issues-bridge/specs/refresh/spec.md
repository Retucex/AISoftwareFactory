## ADDED Requirements

### Requirement: Tracker doc follows the repo doc
Refresh SHALL render each repo's tracker doc from the template of the tool its repo doc names as `tracker:`, with the project in `tracker_project:`, and from the Backlog.md one when it names none. When the toolkit has no template for that tool, or the project is missing or malformed, refresh SHALL fail naming the repo doc, before it changes any file.

#### Scenario: GitHub repo refreshed
- **WHEN** a repo registered with `--tracker github` is refreshed
- **THEN** its tracker doc stays the GitHub one

#### Scenario: Repo registered before trackers
- **WHEN** a repo doc has no `tracker:`
- **THEN** its tracker doc is rendered from the Backlog.md template, as before

#### Scenario: Unknown tool
- **WHEN** a repo doc says `tracker: trello` and a person runs `factory refresh`
- **THEN** refresh fails, names that repo doc and the tools it knows, and changes nothing
