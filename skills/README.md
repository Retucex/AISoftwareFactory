# Factory skills

The factory's own skills, one `factory-<verb>/SKILL.md` each (frontmatter `name: factory-<verb>`), with its `agents/openai.yaml` ([distribution.md](../docs/distribution.md) §6, [decision-17](../backlog/decisions/decision-17%20-%20The-factory-owns-the-skills-that-carry-its-flow-forking-upstream-where-one-fits-skills-use-the-CLI-first-and-may-write-freeform.md)).

`factory install` copies this folder into the release (`toolkit/skills/`); the skills carry the toolkit's version and have no pin of their own.

> [!note] Claude Code specific
> `.claude-plugin/marketplace.json` and `.claude-plugin/plugin.json` make this folder a Claude Code marketplace with one plugin, `factory`. Other tools ignore them. `factory adapter claude-code` registers the release's copy; `claude --plugin-dir skills` tries a checkout's copy.
