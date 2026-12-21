# model-tiers Specification

## Purpose

Factory text asks for a model tier, never a model. Each adapter maps tiers to its tool's models, and a workspace may change that mapping.

## Requirements

### Requirement: Tier key
A factory skill or subagent definition MAY ask for a tier with the frontmatter key `tier`: `fast`, `default` or `deep`. Leaving it out SHALL mean `default`, the session's own model. Factory definitions SHALL NOT have a `model` key in the toolkit.

#### Scenario: Shipped skills
- **WHEN** the toolkit's `skills/` is read
- **THEN** no definition has a `model` key, and every `tier` is one of the three

### Requirement: Adapter maps tiers to models
`factory adapter claude-code` SHALL write the model mapped to a definition's tier into the release's copy of it, for a subagent definition and for a skill that runs in a subagent (`context: fork`). It SHALL write no model for `default`, and running it again SHALL leave one model per definition. `--remove` SHALL take the models out.

#### Scenario: Subagent asking for fast
- **WHEN** the release holds a subagent definition with `tier: fast` and a person runs `factory adapter claude-code`
- **THEN** the release's copy has the adapter's model for `fast`, and the command names the definition and the model

#### Scenario: Default tier
- **WHEN** a definition says `tier: default` or has no `tier`
- **THEN** its copy has no model and it runs on the session's

#### Scenario: Removed
- **WHEN** the person runs `factory adapter claude-code --remove`
- **THEN** the definitions are as the toolkit ships them

### Requirement: Session model never overridden
The adapter SHALL NOT write a model into a skill that runs in the person's own session, or into the settings. It SHALL name each such skill that asks for `fast` or `deep`, and succeed. A tier it does not know SHALL be named and treated as `default`.

#### Scenario: Skill in the session
- **WHEN** a skill without `context: fork` says `tier: deep`
- **THEN** its copy has no model, the adapter says it runs on the session model, and the command succeeds

#### Scenario: Unknown tier
- **WHEN** a definition says `tier: turbo`
- **THEN** the adapter warns, writes no model, and succeeds

### Requirement: Workspace override
`tiers:` in `factory.yml` MAY map `fast` and `deep` to models, per AI tool. The adapter SHALL use the default workspace's map, and its own for a tier the map leaves out. It SHALL refuse a map with another tier or a value that is not a model name, before it changes anything. It SHALL warn about another listed workspace whose mapping differs.

#### Scenario: One tier overridden
- **WHEN** the default workspace's `factory.yml` maps `fast` for `claude-code` to another model
- **THEN** `fast` definitions get that model and `deep` ones keep the adapter's

#### Scenario: Default cannot be mapped
- **WHEN** the map has an entry for `default`
- **THEN** the adapter fails, names the file and the entry, and leaves the settings and definitions unchanged

#### Scenario: Second workspace
- **WHEN** a workspace that is not the default one maps tiers differently
- **THEN** the adapter warns that its mapping is not used

### Requirement: Bench runs at a tier
The reference-task bench SHALL run its tasks at a tier given with `--tier`, with the model from the adapter's mapping, or from the agent config when that names one. Given two tiers it SHALL compare them by pass^k and median cost. Between two tiers, a run over its task's cost cap SHALL be reported but not fail for it. Task definitions SHALL name no model.

#### Scenario: Two tiers compared
- **WHEN** a person runs the bench with `--tier default --tier fast`
- **THEN** each task runs on both models at the same toolkit ref, and the verdict per task says whether `fast` was cheaper and as good

#### Scenario: Tier with no model
- **WHEN** the tier has no model in the mapping or the agent config
- **THEN** the bench stops before any session and names both places
