# task-template Specification

## Purpose

The shape of a Backlog.md task, so that tasks written by different agents and people hold what the next reader needs.

## Requirements

### Requirement: Task template
The toolkit SHALL hold `templates/task.md`, which says what a task's title, description and acceptance criteria hold, and when to set its labels, docs, references, dependencies and priority. A task written from it SHALL need only the `backlog` CLI, with no hand edit of the task file.

#### Scenario: Task asked for in passing
- **WHEN** a person says "add a task for that" and the agent follows the template
- **THEN** one `backlog task create` command makes a task whose description gives the need and whose criteria a reviewer can check without the conversation

### Requirement: Solid description and criteria
The template SHALL require every task to have a description that gives the need and the context a reader cannot look up, and at least one acceptance criterion that states an observable result a reviewer can check. It SHALL show a weak and a solid example of each.

#### Scenario: Vague criterion
- **WHEN** an agent drafts the criterion "search works well"
- **THEN** the template's rule and examples lead it to one a reviewer can check, such as "search returns tasks whose title or description holds the words"

#### Scenario: Need not known
- **WHEN** the request does not say why the task is needed and the repo does not show it
- **THEN** the agent asks the person or marks its reading with a `> [!question] Guess` callout, instead of inventing a reason

### Requirement: Slices and fast-lane tasks
The template SHALL cover both a slice of an OpenSpec change, which carries the change's label and links each delta spec it builds, and a fast-lane task, which says in its description that it changes no requirement. It SHALL say which fields a small task leaves out.

#### Scenario: Slice
- **WHEN** an agent writes a slice of change `search` from the template
- **THEN** the task has the label `search` and links the delta spec under `openspec/changes/search/specs/`

#### Scenario: Small fix
- **WHEN** an agent writes a task for a one-line fix that restores specified behaviour
- **THEN** the task has a title, a description naming the fast lane, one criterion and the labels its board requires, and no empty or filler fields

### Requirement: One source for the task shape
`/factory-slice` SHALL point to the template for a task's fields instead of describing them itself.

#### Scenario: Slices published
- **WHEN** a person runs `/factory-slice search` and approves the slices
- **THEN** the agent reads the template before creating the tasks, and each task follows it
