# In-game checks

The owner or a tester runs these. Record the owner's results in `CLAUDE.md`'s Status and in [HANDOFF.md](HANDOFF.md). Older
per-build checklists (0.0.100-dev back to 0.0.1) are in [archive/testing-log.md](archive/testing-log.md).

Setup: HalfGripTools 1.0.6, `SantasWorkshop/` in `<game>\BepInEx\HalfGripMods\`, `Debug.VerboseLog=true` in the mod's cfg. The log is
`BepInEx\LogOutput.log`. In a room, every player needs the same build (the Multiplayer mod refuses a player whose mods differ).

## Factory front collision

The owner's next test. The roadside walls along Village Streets and Frozen Lake are known to collide. The factory front on the
Toy Works road (the red building the road runs through) uses the building's own mesh for collision. Up to 0.0.110 that mesh was
locked before its collider read it, so the building most likely had no collision at all. 0.0.111-dev keeps that one mesh readable.

- [ ] On the Toy Works road, drive slowly into the front wall on each side of the opening, then into the loading wing. The car
  should stop against the building, not pass through it.
- [ ] Drive through the opening at speed. Check that nothing invisible blocks or snags the car.
- [ ] If a car passes through, say where, and look in the log for a `MeshCollider` or "not readable" error.

## Late attacks on a guest (0.0.111-dev)

- [ ] In a room, as the guest, watch for snow clouds, ice slicks, frost bolts and ice walls on a laggy connection (or while the
  guest's frame rate dips). Every warning on the road should be followed by its attack. Before this build an attack whose message
  reached the guest after its throw showed the warning and never landed.

## Audit fixes (0.0.109-dev)

Use matching builds in a room (protocol 40). Save both logs with `Debug.VerboseLog=true`.

- [ ] **Ammo barrel, one taker.** As the guest, with empty rack slots, drive through an ammo barrel with blue bands. The rack should
  fill a moment later (the host answers), and the guest's log has `Host gave ammo barrel … to this car`. Then have the host and the
  guest reach the same barrel together: only one of them refills. If the guest lost, its log says the barrel went to another car.
- [ ] **Red barrel damage on the guest.** Let a red barrel go off next to the guest's car, then next to the host's. Both should lose
  about the same health. Before this build the guest took half, at the default PvP setting. Repeat with an AI car close by.
- [ ] **Village barrel pairs.** In Village Streets, the second barrel of a pair leaves about half a second after the first. Check on
  both screens that they come out in the same order and lanes.
- [ ] **Whiteout at the finish.** Get caught by a snow cloud or frost bolt, then cross the finish (or have the race end) within three
  seconds. The white screen should lift at once.

## Smooth tows for guests (0.0.110-dev)

- [ ] In a room, watch the host's car and the AI being towed between zones and on the final tow from the guest's seat. They and
  their reindeer should move smoothly, not in jumps. Check the host's view of the guest too. With `Debug.VerboseLog=true` the log
  has `RaceSync.SendState sends the reindeer tow's velocity` (and `SendAi` on the host).

## Truck freeze, reindeer tow and ammo icon (0.0.108-dev)

- [ ] In a matching room, pass the cab as the guest during a Yeti phase and again after the roof Yeti falls. Hold a lead
  through the warning to check frost, braking and thaw. Repeat while braking out during the warning. Try a pass at a lap
  seam and with the two cars a lap apart. Save both logs with `Debug.VerboseLog=true` if the guest can pass without warning.
- [ ] Destroy the truck with the cars close together, then repeat with one driver well back. Compare the flight from pickup
  to Arctic touchdown. Check both the guest cockpit and the host's view of the guest for jitter during flight and landing.
  Also check a between-zone tow on the way there.
- [ ] Approach an ammo barrel from the cockpit and watch it roll. Check that the gold cartridge stencil reads beside the blue
  bands, remains visible through the fuse flash, and appears only on the ammo barrel.

## Multiplayer barrels and freeze

Use a two-human room on matching builds. Take turns as the affected driver. Capture both logs with `Debug.VerboseLog=true`
and use the same attack sequence and barrel slot when comparing the two screens.

For the next freeze and ice test, use matching builds with the planned multiplayer logging. Save the guest's
`BepInEx\LogOutput.log` and the host's log if available so events can be paired by race time and sequence.

The owner confirmed as guest that the ammo barrel with blue bands was visible. The color sync report is closed.

- [ ] For a gameplay check, leave empty ammo slots and verify the guest's rack fills after picking up an ammo barrel with
  blue bands. Check the ice-barrel spill as part of the Yeti attack checks below.
- [ ] Run each Yeti attack against both drivers. The snow cloud should obscure the affected driver's view, the slick and the
  ice-barrel spill should reduce grip within their visible bounds, the frost bolt should frost the view and reduce grip,
  and contact with the ice wall should shatter it and slow the car. Check warning, world position, effect, and recovery.
- [ ] Repeat the snow cloud, Yeti slick, frost bolt, and ice wall with a cue arriving after release while the attack is still
  active. Verify the guest sees and experiences it once at the host's location and timing. Also check the ice spill when
  its burst arrives before the guest has the matching barrel.
- [ ] Pass the truck as host and guest. Compare target selection or cancellation on the host against warning, frost, braking,
  and thaw on the targeted machine. Include an active cue first seen while the guest is temporarily ineligible. Check the
  driver who stays behind retains control.

## Repeating Santa drops (0.0.107-dev)

- [ ] Keep the final truck alive for two laps. Check that Santa drops one ammo present per lane at the ¼ and ¾ marks of each lap.
- [ ] Collect a present on the first lap and a fresh one in the same lane the next lap. Repeat as the guest in a matching room
  and check the host sees both pickups. Destroy the truck and confirm that drops stop.

## Tow tachometer and final truck (0.0.106-dev)

- [ ] In the cockpit during a tow, accelerate in gear, upshift, coast in neutral, rev in neutral, then brake in gear.
  Check that RPM follows wheelspin and gearing, and returns to normal at touchdown. Repeat with a CVT and in reverse.
- [ ] Check that the truck's separate health bar takes more damage to empty after the roof Yeti falls. The old 24 base
  damage should leave about one-third of its new bar. Use the same field size and health scale when comparing.
- [ ] Keep the truck alive past the three quarter-lap marks. Watch Santa drop one ammo present in each lane per wave.
  Try a full rack, then collect a landed present with room for ammo. Compare placement and pickup in a room, and verify
  that further waves stop when the truck is destroyed.

## Village barrels, HUD and results (0.0.105-dev)

- [ ] In Village Streets, watch the two barrels leave on the same wind-up and roll into separate lanes. Check a mixed pair
  and a matching pair, and compare the pair and its effects in a room. Collect one blue barrel while its partner keeps rolling.
  Watch for single barrels in the other phases.
- [ ] In the North Pole tow, check that the zone, `REINDEER TOW`, health blocks and timer fit inside the dash board.
  Check the other zone names and the Workshop drive status. At green the clock should read `CHASE 6:30`. Let it reach zero.
- [ ] Let bots deal most of the damage, then compare their result rows with the credited hits in the verbose log. Check a
  shot that crosses a phase gate or finishes the truck. The host and guest should see the same bot totals.

## Combat timer, roof barrier, and ammo blast (0.0.104-dev)

- [ ] Check that the timer starts at green (6:30 since 0.0.105-dev), pauses during transfers and the Workshop drive, and triggers the
  escape at zero.
- [ ] At half the roof Yeti's own HP, watch the blue orb charge in its hand and the snow burst reveal the ice. Fire
  through the cast and confirm that health stays at the half-health mark. After the cast, hit the exposed Yeti and
  check that the slab still blocks shots through it. Repeat with another driver in a matching room.
- [ ] With a full ammo rack, let a blue barrel expire near the car and verify that HP falls once. Repeat just outside
  the ring and then with a depleted rack, claiming it before detonation. In a matching room, repeat from both the host
  and guest seats. Check that nearby AI take damage.
- [ ] Keep the final truck fight going for at least a minute. Check that the trail starts at half its original width
  and reaches roughly two-thirds of the road. Follow it through bends, junctions and a swerve near roadside props.
  Check on the host and guest that only the visible ice affects grip, all the way to the asphalt edge.

## Ammo barrel pickup (0.0.103-dev)

- [ ] Drive through the rolling blue barrel. With a depleted rack it should refill ammo without an impact. With a full rack,
  it should stay on course and the car should pass through without a shove. Repeat as a guest and watch a low-ammo bot collect one.
- [ ] Claim a barrel with gunfire and let a different one time out. Check the unclaimed barrel's explosion and verify that a heavy
  offensive barrel still shoves cars.

## Ice wall and friendly traffic (0.0.102-dev)

- [ ] Drive into one of the roof Yeti's deployable ice walls at speed. It should shatter and leave the car rolling at about
  60% of its approach speed. Try a glancing pass, then pass safely in the adjacent lane. Repeat as a guest.
- [ ] Brake ahead of a bot and change lanes alongside one. Check that it yields. Make deliberate contact and verify normal
  collision response and damage. Repeat in a room, with the host and guest taking turns and after a respawn.
## Full fight playthrough

The whole run as it plays now. Start Santa's Workshop solo or from the Multiplayer map picker as the only human, with a gun
equipped. See the [layout](chase-layout.png).

- [ ] At green the truck comes from behind, bursts through the ice wall and drives off. The AI pull out of their grid lanes.
- [ ] **Arctic Glacier (P1).** Lap the loop. Read each barrel's lane warning and the Yeti's wind-up, dodge the heavy barrels, drive
  through the ammo barrel with blue bands to refill, and shoot the Yeti through the open left door. Tailgate for a while: the Yeti
  answers with a barrel dropped off the back.
- [ ] **Phase change.** At the health gate the doors shut and the truck sprints off. The reindeer lift the whole pack, fly it over the
  map and set it down behind the truck in the next zone. Repeat at each gate.
- [ ] **North Pole Crossing (P2).** Explosive, ice and heavy barrels. Shoot the bright brace on a roadside gift pile and watch it spill.
- [ ] **Village Streets (P3).** Barrels come in pairs. Snow clouds, ice slicks, brake-checks and trailer side swipes.
- [ ] **Toy Works road (P4).** No fighting. The truck crawls through the hall while the Yeti grabs a present, runs out past the far end
  and leaps onto the trailer roof.
- [ ] **Frozen Lake (P5), two Yetis.** The roof Yeti is the one to hit. He throws frost bolts and raises ice walls, and at half his
  health raises an ice barrier after a cast. The bay Yeti can't be hurt and only cracks the door to drop a barrel.
- [ ] **Truck fight (P6).** When the roof Yeti falls, the truck gets its own health bar. Santa drops three ammo presents at the ¼ and ¾
  marks of each lap. The truck rams and leaves an ice trail. At zero health it crashes and explodes.
- [ ] **Arctic exit (P7).** The reindeer tow everyone round the rest of their lap and release them before the exit turnoff. Drive
  the exit: Santa makes low passes, the train runs in and stops at the station. Cross the finish for the results with each car's
  damage, dodges, respawns and time.
- [ ] Pass the truck during combat. The warning comes first, then the view frosts and the brakes slow the car until the trailer is
  past. The truck tries one ram.
- [ ] Let the car wreck. The reindeer put it back behind the pack.
- [ ] The `CHASE` clock at the top right starts at 6:30 and runs only in combat. Run it out on another try: the Yeti escapes.
- [ ] Say how long the whole run took and whether any part dragged.
