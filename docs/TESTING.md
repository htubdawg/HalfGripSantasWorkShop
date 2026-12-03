# In-game checks

What the owner (or a tester) checks in the game for each release. Agents can't run the game: add an item for every change that needs
checking there, and move the results into the release's notes in `CLAUDE.md`'s Status when the owner reports them.

Setup: HalfGripTools 1.0.6, `SantasWorkshop/` in `<game>\BepInEx\HalfGripMods\`, `Debug.VerboseLog=true` in the mod's cfg. The log is
`BepInEx\LogOutput.log`.

## 0.0.1

- [ ] The log has `Loaded Santa's Workshop 0.0.1` and no `does not compile` line for it.
