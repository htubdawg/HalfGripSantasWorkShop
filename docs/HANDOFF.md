# Handoff

Overwrite this file when you stop: where things stand, what you were in the middle of, the next step.

## Where things stand (2026-12-03)

- The design is agreed and written in `docs/PLAN.md`. The owner's answers to the first round of open questions are in it.
- The repo is set up as the pack's other mods are: `SantasWorkshop/` (mod.json 0.0.1, an empty `Mod.cs`), `tools/check.sh`, the
  HalfGripTools stand-in, the release workflow, `CLAUDE.md`, `AGENTS.md`.
- Compiles against the game 0.419 with the stand-in (0 errors). Nothing has been run in the game. No release.

## Next: milestone 1, the scaffold

Goal: a race on this track starts and finishes, with six cars on the grid.

1. **Map entry.** Read Open World's `MapEntry.cs` and `Patches.cs` (track index, kept out of normal run map draws, laps). Add the
   track to `RunConfig.maps` as a copy of an existing entry with its own track index (pick one Open World doesn't use; it uses 30). One
   lap. **Six cars with AI** (Open World patches the solo AI out; this track wants it: check how the game fills the grid, in the
   decompile). Which scene to build in doesn't matter (owner). Pick the simplest one to clear and build in, and write the choice in
   `docs/PLAN.md`.
2. **Test road.** A flat strip a few km long built in code (Open World's `RoadMesh` and HalfGripMods' Highway mod as references), the
   start grid, the finish, checkpoints if the game's lap logic needs them.
3. **Config `Map.TestMode`** (as Open World's): every race starts on this track, for trying it out.
4. Compile with `tools/check.sh`. Add the in-game checks to `docs/TESTING.md`. Update `CLAUDE.md` (layout table, Status, game facts
   learned) and this file. PR.

Then milestone 2, the first playable test (`docs/PLAN.md`, Milestones).

## Things to know

- Open World is cloned read-only for reference. Copy from it, with where it came from. Never make this mod need it installed.
- The sleigh assets are on Open World's `gpt-christmas-branch`, not `main`.
- Claudeinoid (the Yeti's sculpting workflow) is given by the owner when the Yeti work starts.
