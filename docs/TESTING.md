# In-game checks

The owner or a tester runs one short checklist per playable build. Keep detailed checks here for regression testing and record
the owner's results in `CLAUDE.md`'s Status. See the build sequence in [PLAN.md](PLAN.md).

Setup: HalfGripTools 1.0.6, `SantasWorkshop/` in `<game>\BepInEx\HalfGripMods\`, `Debug.VerboseLog=true` in the mod's cfg. The log is
`BepInEx\LogOutput.log`.

## Short P1 chase

The 0.0.2 playtest logs `Loaded Santa's Workshop 0.0.2`.

- [ ] Select Santa's Workshop from the Multiplayer map picker as the only human, equip a gun and start. Follow the truck
      around the short course. Check that it eases off when the pack falls behind.
- [ ] Dodge both marked lanes. At pixelization 4, look for the high overhand wind-up, the low rolling release and the Yeti's
      face and coat through the left opening. Confirm the barrels clear the trailer with the right door shut.
- [ ] Shoot the exposed Yeti and watch the health drop. Check that shots into the shut half deal no damage. At zero health,
      the door shuts and the truck sprints away. Finish the lap and check that the game reports `CHASE CLEARED`. If you
      reach the exit or run down the clock with health left, finish the lap and check for `YETI ESCAPED`.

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
