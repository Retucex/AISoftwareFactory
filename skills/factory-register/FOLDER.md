# A folder of repos

1. Run `factory register --all <folder>`. In your shell it only lists the unregistered git repos below the folder, with their origins.
2. Show the list and ask which ones to register, in which workspace, and whether to leave out the maps ([SKILL.md](SKILL.md) step 2, *Map*). Recommend only repos that look like the person's own or their team's: such a folder also holds other people's projects. A team that forbids AI-assisted work keeps its repo out, and an employer's repo belongs in the workspace step 2 gives it.
3. Register each chosen repo by itself: `factory register --workspace <workspace> [--no-map] <repo>`, at `none`. Use `factory register --all --yes --workspace <workspace> [--no-map] <folder>` only when the person chose every repo listed. When a name is taken, ask for another and pass `--name`; when a short is taken, pass `--prefix`.
4. Complete each repo doc and check each repo as SKILL.md steps 3 and 4 say. A repo that needs another footprint or a team tracker goes through SKILL.md steps 1 to 4 by itself.

You are done when every chosen repo is registered or named with the reason it was not. For a long list the person can run `factory register --all <folder>` in their own terminal, where it is a checklist.
