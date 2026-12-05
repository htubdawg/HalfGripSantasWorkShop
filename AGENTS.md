# Agents

**Read `CLAUDE.md` first and follow it.** It is the guide for every agent working in this repo (Claude, GPT/Codex or another), not
only for Claude. Then read `docs/HANDOFF.md` (where things stand) and `docs/PLAN.md` (the design and the owner's decisions).

Points easy to miss:

- **Don't reopen the owner's decisions** in `docs/PLAN.md`. Ask if one seems not to work.
- **No dependency on Open World or any other mod.** Copy code and assets in, with a note saying where each came from (repo, path,
  commit).
- **HalfGripTools 1.0.6, C# 10, netstandard2.1.** Compile with `tools/check.sh` (zero errors) before pushing code or build changes.
  For notes-only and documentation-only changes, review the diff and skip compilation. See `CLAUDE.md`, "Checking changes".
- **Update `CLAUDE.md`'s Status and `docs/HANDOFF.md` in the same commit as the change**, and push every finished step.
- Push current track work to `gpt-branch-two`. Wait for the owner to request pull requests before opening any, regardless of the milestone workflow in `CLAUDE.md` or `docs/PLAN.md`. Never push to `main`.
- Verify intermediate changes offline and keep in-game notes in `docs/TESTING.md`. Ask the owner to test only when a playable build
  in `docs/PLAN.md` is ready. Link the mod folder at the checked GitHub commit and give them a short checklist.
- Render and look at every model or sprite change before handing it over.
