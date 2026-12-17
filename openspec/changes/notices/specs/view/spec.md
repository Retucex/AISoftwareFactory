## ADDED Requirements

### Requirement: Notices in the view
`factory view` SHALL list notices with their effective status and, when inactive, the reason. It SHALL activate and deactivate a notice by running `factory notices activate|deactivate <id>`, and SHALL show the refusal when `activate` refuses.

#### Scenario: Deactivate from the view
- **WHEN** a person deactivates an active notice in the view
- **THEN** the view runs `factory notices deactivate <id>` and shows the notice as inactive, switched off
