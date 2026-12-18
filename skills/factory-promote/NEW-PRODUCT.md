# Creating the repo for a new product

1. **Agree with the person** on the repo's name, its folder on this machine, and its remote. A new repo takes footprint `full`: its specs, tasks and map live in it. Creating a remote publishes outside this machine, so do it only on their explicit yes, with their host's own tool; a repo with no remote yet is fine.
2. **Check the folder is free.** If it exists and holds anything, stop and ask.
3. **Create it:** `git init <folder>`, a `README.md` with the product's name and one paragraph from the idea, then a first commit. Language, framework and licence wait for the change that decides them. Add the remote if there is one: `git -C <folder> remote add origin <url>`.
4. **Register it:** `factory register --workspace <workspace> --footprint full <folder>`. It adds `openspec/`, `GLOSSARY.md`, `backlog/` and the agent docs to the repo, and the repo doc to the workspace. Without a remote it warns that `resource:` is empty: until that is set, sessions started in the repo do not find the workspace. Tell the person.
5. **Fill in** the repo doc's *What it is* from the idea, and add the repo's name to the idea's `repos:`.
6. **Commit** the registration files in the new repo, so the change starts from a clean tree.

Done when `factory links <repo>` finds the repo and `openspec list` runs in its folder.
