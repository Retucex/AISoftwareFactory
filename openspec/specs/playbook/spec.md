# playbook Specification

## Purpose

The operator's playbook: their own description of what the factory does in test, release and operate, where it lives, how agents follow it, and `/factory-playbook`, the opt-in wizard that writes one.

## Requirements

### Requirement: Free text with anything linked
A playbook SHALL be a markdown file, `playbook.md`, that says in the operator's own words what the factory does in test, release and operate. It MAY link skills, scripts, CI jobs and docs, and MAY name tools and vendors. The toolkit SHALL require no structure in it, and no factory command SHALL fail because of what it holds.

#### Scenario: One sentence
- **WHEN** a repo's playbook holds only "The platform team releases. File production bugs as tasks."
- **THEN** it is a complete playbook, and agents follow it

#### Scenario: Linked script and skill
- **WHEN** a playbook says "to release, run `scripts/release.sh`, then use the `release-notes` skill" and the person asks for a release
- **THEN** the agent uses that script and that skill, in that order

### Requirement: Place follows the footprint
A repo's playbook SHALL live beside the skills' config for that repo: in `targets/<repo>/agents/` of the workspace at footprint `none`, and in the repo's `docs/agents/` at `specs` and `full`. A `playbook.md` at the workspace root SHALL be the default for all its repos. Where the two differ on a point, the repo's SHALL win.

#### Scenario: Footprint none
- **WHEN** a playbook is written for a repo at `none`
- **THEN** it is in the workspace's `targets/<repo>/agents/`, and `git status` in the repo shows nothing new

#### Scenario: Both exist
- **WHEN** the workspace's playbook says "tests run in CI only" and "publish a version for each change", and the repo's says "merging is the release"
- **THEN** in that repo tests run in CI only and merging is the release

### Requirement: Playbook sets the freedom per action
An agent SHALL take an irreversible or outward-facing action without asking only when the playbook clearly allows that action. An action the playbook does not mention SHALL keep the ask-first rule. A playbook SHALL NOT widen a repo's footprint or override its team's rules.

#### Scenario: Allowed and not mentioned
- **WHEN** the playbook says "deploy to staging freely" and the work also needs a production deploy
- **THEN** the agent deploys to staging without asking, and asks before production

#### Scenario: Against the team's rules
- **WHEN** the playbook says "push to main" and the team's rules require a pull request
- **THEN** the agent opens a pull request and names the conflict

### Requirement: Default without a playbook
With no playbook, or for a stage it leaves out, agents SHALL follow the toolkit's default: tests as the change's specs ask, archiving the change at release, and production work entering as tasks. They SHALL NOT deploy or set up monitoring by default, and SHALL NOT require a playbook. Where the playbook is silent on something the work needs, the agent SHALL ask, and offer to add the answer.

#### Scenario: No playbook
- **WHEN** the last slice of a change is merged in a repo with no playbook
- **THEN** the agent goes on to archive the change, deploys nothing, and does not stop to ask for a playbook

#### Scenario: Silent on a needed point
- **WHEN** the playbook says to publish a version but not how it is numbered
- **THEN** the agent asks, and offers to add the answer to the playbook

### Requirement: Repeated steps offered as tools
When an agent notices it is repeating the same playbook steps, it SHALL offer to turn them into a script or skill linked from the playbook, and SHALL write one only when the person says yes.

#### Scenario: Offer declined
- **WHEN** the agent offers to script the release steps and the person declines
- **THEN** no script is written and the playbook is unchanged

### Requirement: Opt-in wizard
`/factory-playbook` SHALL guide the operator to a playbook for one repo or for the workspace. It SHALL be user-only. `/factory-register` SHALL offer it once, and registration SHALL be complete whether or not the person takes it. A playbook written by hand SHALL be followed the same way.

#### Scenario: Declined at registration
- **WHEN** the person declines the offer in `/factory-register`
- **THEN** the repo is registered, no playbook is written, and nothing is reported as missing

### Requirement: Wizard starts from what the repo has
Before asking, `/factory-playbook` SHALL read the repo's CI, deploy scripts and contributing guide, and say how the repo seems to test and release. For each of the three stages it SHALL then offer common flows, the one that fits best first, and always "describe it yourself" and "skip". A flow SHALL describe steps and name no tool or vendor; the wizard fills in those the repo has.

#### Scenario: Repo with a release job
- **WHEN** the repo's CI publishes a version on each tag
- **THEN** the wizard says so, and offers the flow that tags and publishes first

#### Scenario: Nothing found
- **WHEN** the repo has no CI, deploy script or contributing guide
- **THEN** the wizard says it found none, and still offers the flows

#### Scenario: Stage skipped
- **WHEN** the person skips operate
- **THEN** the playbook says nothing about operate, and the default applies there

### Requirement: Wizard writes only what was shown
`/factory-playbook` SHALL show the playbook and write it only once the person agrees. When a playbook exists, it SHALL start from it and keep the text the person did not ask to change.

#### Scenario: Run again
- **WHEN** a person with a hand-written playbook runs the wizard and changes only the release stage
- **THEN** the test and operate text stays as it was
