## ADDED Requirements

### Requirement: Fast-lane test in the tracker doc
The Backlog.md tracker doc that register writes SHALL tell the agent, where it fetches a ticket to build, to apply the fast-lane test before building, as the workspace instructions do.

#### Scenario: Implement fetches a ticket
- **WHEN** `/implement` reads the tracker doc to fetch a ticket that changes a requirement and has no change-name label
- **THEN** the doc tells it to ask with a `Q:` comment and `needs-info` instead of building
