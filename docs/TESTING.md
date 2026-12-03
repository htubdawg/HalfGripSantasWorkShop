# In-game checks

What the owner (or a tester) checks in the game for each release. Agents can't run the game: add an item for every change that needs
checking there, and move the results into the release's notes in `CLAUDE.md`'s Status when the owner reports them.

Setup: HalfGripTools 1.0.6, `SantasWorkshop/` in `<game>\BepInEx\HalfGripMods\`, `Debug.VerboseLog=true` in the mod's cfg. The log is
`BepInEx\LogOutput.log`.

## 0.0.1

- [ ] The log has `Loaded Santa's Workshop 0.0.1` and no `does not compile` line for it.

### Test course scaffold

The owner tested the 0.95 km loop in-game and reported that it looked good.

- [ ] With `[Map] TestMode = true`, start a new solo run. The run map shows Santa's Workshop and the objective is “Just drive.”
- [ ] Start a race. The view shows the snowy test course, the start lights are visible and the grid has the player and five AI cars.
      The log has `Built Santa's Workshop test loop` with about 3,125 game units and six grid slots.
- [ ] Follow the loop through both turns. Check that the road supports the car, the AI follows the course and holding reset returns
      the car to the road.
- [ ] Verify the first crossing starts the lap and the next forward crossing ends the race after one lap. Verify the results load.
- [ ] Start an ordinary run with TestMode off and check that its course, grid and lap count behave as usual.

### Yeti coat

- [ ] Once the Yeti is in the trailer, check the coat with pixelization at the authored setting (4). From approach distance,
      check that the lighter chest, darker arms and face stay distinct against the snowy track and that fur stays continuous at
      the UV seams in close views.

### Trailer rear bay

- [ ] Once the rear assembly is installed on the van in-game, follow it while the doors open and close. Check that both leaves
      swing out from the rear posts, clear the van sides and meet at the center when shut.
- [ ] With the doors open, check the blacked-out bay from the center and the adjacent lanes. The platform, door interiors and
      Yeti should read from a following car with pixelization at 4. Check that the rigged Yeti clears the header and doors.
