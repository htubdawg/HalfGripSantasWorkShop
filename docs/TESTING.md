# In-game checks

The owner or a tester runs one short checklist per playable build. Keep detailed checks here for regression testing and record
the owner's results in `CLAUDE.md`'s Status. See the build sequence in [PLAN.md](PLAN.md).

Setup: HalfGripTools 1.0.6, `SantasWorkshop/` in `<game>\BepInEx\HalfGripMods\`, `Debug.VerboseLog=true` in the mod's cfg. The log is
`BepInEx\LogOutput.log`.

## Next playable build: Short P1 chase

Run these checks together once the integrated build is handed over.

- [ ] Select Santa's Workshop from the Multiplayer map picker as the only human. Start cleanly and follow the truck around
      the short course. It should ease off if the pack falls behind.
- [ ] Read and dodge both barrel attacks. With pixelization at 4, check that the two wind-ups and the Yeti's face and coat are
      visible through the left opening. The barrel should release into the marked lane clear of the trailer, with the right door shut.
- [ ] Shoot the exposed rear and watch the shared health drop. Confirm the phase gate shuts the door, damage stops, and the truck
      sprints to the end of the test.

## 0.0.1 regression notes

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

- [ ] Leave `[Map] TestMode = false`, select Santa's Workshop in multiplayer, and pull onto the snowy right shoulder by the starting straight. The parked
      truck should show the WARP livery and roof, cab and wheels. With verbose logging, look for `Parked the Santa's Workshop boss truck`.
- [ ] Observe a full cycle. The left door starts closed, holds for six seconds, swings open in one second, holds for six seconds,
      then closes in one second. The right door stays closed throughout.
- [ ] Check the bay directly behind the truck and off-center. The Yeti's face and shoulder should read beside the closed door with
      pixelization at 4. Check that his face disappears when the moving door closes and his model clears the trailer walls.

### P1 throws (once wired into the chase)

- [ ] Follow the truck as the left door opens. With pixelization at 4, distinguish the raised arm of the overhand wind-up from
      the low sweep of the underhand roll. Check both against the [pose preview](yeti-throws-preview.jpg).
- [ ] Confirm the barrel appears at release and clears the fixed frame and closed right door. Watch the Yeti return to the
      guarded pose before the next attack and confirm his feet stay on the platform while the truck moves.
