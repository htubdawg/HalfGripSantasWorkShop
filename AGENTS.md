# Agents

**Read `CLAUDE.md` first and follow it.** It is the guide for every agent working in this repo (Claude, GPT/Codex or another), not
only for Claude. Then read `docs/HANDOFF.md` (where things stand) and `docs/PLAN.md` (the design and the owner's decisions).

Points easy to miss:

- **Don't reopen the owner's decisions** in `docs/PLAN.md`. Ask if one seems not to work.
- **No dependency on Open World or any other mod.** Copy code and assets in, with a note saying where each came from (repo, path,
  commit).
- **HalfGripTools 1.0.6, C# 10, netstandard2.1.** Compile with `tools/check.sh` (zero errors) before every push. The commands are in
  `CLAUDE.md`, "Checking changes".
- **Update `CLAUDE.md`'s Status and `docs/HANDOFF.md` in the same commit as the change**, and push every finished step.
- Work on a branch, open the pull request yourself, never push to `main`.
- Nothing can be run in the game from an agent's session. Say so, and add the in-game checks to `docs/TESTING.md`.
- Render and look at every model or sprite change before handing it over.
