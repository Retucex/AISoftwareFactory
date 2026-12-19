## MODIFIED Requirements

### Requirement: A list per doc type
`factory view` SHALL list each type of knowledge doc as a list of its own, at the same level as tasks, decisions, changes, specs and notices, with no list of all docs. The top bar SHALL always name the lists that have a number key, with or without docs, and SHALL name the list of any other doc type when it has docs. Each list SHALL keep its own filters and sort. Following a link to a doc SHALL show it in its type's list.

#### Scenario: Only research
- **WHEN** a person opens the research list
- **THEN** it holds only docs of type `research`

#### Scenario: Follow a link to an idea
- **WHEN** a person follows a task's link to an idea
- **THEN** the view shows the ideas list with that idea selected

#### Scenario: A numbered list with no docs
- **WHEN** a workspace has no questions and a person opens the view
- **THEN** the top bar shows `6 questions`
