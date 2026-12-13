# In-game checks

The owner or a tester runs one short checklist per playable build. Keep detailed checks here for regression testing and record
the owner's results in `CLAUDE.md`'s Status. See the build sequence in [PLAN.md](PLAN.md).

Setup: HalfGripTools 1.0.6, `SantasWorkshop/` in `<game>\BepInEx\HalfGripMods\`, `Debug.VerboseLog=true` in the mod's cfg. The log is
`BepInEx\LogOutput.log`.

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

- [ ] Check that the timer starts at 6:15 at green, pauses during transfers and the Workshop drive, and triggers the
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

## Frozen Lake waterfront (0.0.100-dev)

- [ ] Drive Frozen Lake from the cockpit. Check the open sightlines across the ice, the far-shore buildings, and the near-side
  rail, lanterns and piers. Check that the lodge and skate shops read as a different setting from Village Streets at night.
- [ ] Brush the lake-side curb and rail through a bend and take the open exit. Check contact and confirm that road gameplay
  and the roadside gift stacks still work.

## Christmas village frontage (0.0.99-dev)

- [ ] Drive Village Streets and Frozen Lake from the cockpit, including the bends, forks, and merges. Check for a continuous
  Christmas shop row, with short walled and fenced courtyards between some buildings. Check signs, windows, and trim in
  the game's night lighting.
- [ ] Brush the foot of the storefronts and courtyards on each side at driving speed. Confirm the car can recover and that
  the open fork, merge, and roadside gift stacks remain usable. Check frame pacing through both streets.

## Roof and ice wall frame pacing (0.0.98-dev)

- [ ] During the finale, watch frame pacing when the roof barrier appears, while the Yeti remains crouched, and when an ice
  wall rises across the road. Use `Debug.VerboseLog=true`. The `Workshop slow roof frame` line records frames of at least 50 ms
  along with the roof cover, road wall count, ice cloud and active attack.
- [ ] Confirm bots still hit during exposed casts, the slab blocks low shots, and repeated one- and two-lane ice walls still
  rise, shatter on contact, and disappear cleanly between casts.

## Six playtest fixes (0.0.97-dev)

Use matching room builds (protocol 36).

- [ ] Match the trailer's speed on either side during the opening Arctic fight. Over several separate approaches, expect
  some swipes and some passes. Hold position after a pass and check it does not reroll. On a swipe, check the cab and trailer
  move over at road speed and that contact comes from the trailer when alongside it.
- [ ] Graze the snowdrifts, fences, wrapped presents and shopfront sections on both sides of Village Streets. Drive across the
  transitions and through its junctions and check for smooth contact and room to steer away.
- [ ] Take a frost bolt or snow cloud and check the larger cloud envelope, added layers, and that it clears on the affected client.
- [ ] Let the AI engage the roof Yeti. Check the hit log and shared health before and after the ice barrier appears. Watch for
  shots during a cast and check that a ray through the slab still gets blocked.
- [ ] Fall just under and then over half a combat loop behind. Check the pickup and the release behind the pack, including as a guest.
- [ ] Pull ahead of the cab. Brake during the warning on one pass and stay ahead on another. Check that the first pass can
  escape the freeze and the second builds frost and braking while the cab lines up, in solo and as a guest.

## Coordinated truck side swipe (0.0.96-dev)

Use matching builds in rooms (protocol 35).

- [ ] Pull alongside each side of the trailer on a straight and through a bend. Watch the cab brake and briefly steer away
  while advancing, then return to its line as the trailer swings into the adjacent lane and makes contact.
- [ ] Repeat as a guest and watch the same attack from the host. Confirm both see the cab's lead-in and the trailer's strike.

## Village decorations and catch-up tows (0.0.95-dev)

Use matching builds in rooms (protocol 34).

- [ ] Drive Village Streets past the snowdrifts and oversized ornaments. Graze them on a straight and in a bend, and drive
  through both junctions. Check that contact follows the visible slopes and the road stays open.
- [ ] During combat, slow down and let the boss gain more than three-quarters of the loop. Check that reindeer lift the car
  from where it is, return it behind the pack, then release it in a clear lane with its current damage. Repeat as a room guest
  and confirm that the host sees the pickup and the correct lap after release.
- [ ] Go through a loop fork just ahead of the cab and confirm the front-pass frost uses the real lead across the lap seam.
  Leave another driver on a different lap and confirm that sharing the same physical stretch does not trigger their freeze.

## Village Streets and truck attacks (0.0.94-dev)

Use matching builds in a two-player room (protocol 33).

- [ ] From the cockpit on Village Streets, follow the decorated shopfronts around bends and take both paths at the fork and
  merge. Brush each side at speed and check that the car slides along the railing and stays clear of the houses and lamps.
- [ ] Drive alongside each side of the trailer on a straight and in a bend. At the swipe warning, watch the cab stay pointed
  down the road and the trailer swing into the neighboring lane. Check that the trailer delivers the collision and then returns
  to its normal path.
- [ ] Pass the cab during combat in solo and as a guest. Check for frost and braking, then for normal control once the trailer
  clears the car. In the room, confirm the other driver keeps control and a clear view. If the rig touches the frozen car,
  check that it reacts through the usual vehicle collision.

## Gifts, village walls and Reset (0.0.93-dev)

- [ ] Shoot the top, side and lowest boxes of intact roadside stacks from different angles. Check that the brace also
  works and that each stack spills once. In a room, have the guest take the shot and confirm the host sees the spill.
- [ ] Graze either wall on Village Streets and Frozen Lake at driving speed. Try the straights, bends, and both ends
  of each junction. Check that the car can recover, stays clear of houses and lamps, and can take the open exit.
- [ ] Use Reset next to and directly behind the tractor trailer on a straight and through a bend. Confirm the entire
  car lands clear of the rig, faces along the active lap, and can drive away. Repeat with the trailer doors open,
  near the wreck, and as a guest.

## Workshop playtest follow-up (0.0.92-dev)

Use matching builds in a two-player room, then check the grid again with one human.

- [ ] Set room AI to zero and select Santa's Workshop. Count four armed AI with two humans and five with one. Confirm the
  host's bot logs say Hardcore and Like a Run with 36 upgrade points. Launch a stock map and confirm it uses the lobby settings.
- [ ] Watch several bots shoot on a clear straight. Check the log for turns from different bots, shots beyond 105 game units,
  misses at longer range and a reasonable time to finish the fight.
- [ ] Take a snow cloud or frost bolt. Watch the road fade through the inner layers into the opaque outer shell. The other
  player should keep a clear view. Check that both the clouds and close fog clear after the hit.
- [ ] On Frozen Lake, take the roof Yeti to half of its own health (15% on the chase board). Confirm both players see the
  ice barrier form. Shoot the ice while the Yeti ducks, then hit the Yeti when it rises to cast. If using the RPG mod,
  check that a rocket on the rear of the ice leaves its health unchanged.
- [ ] During a phase pickup, look for `REINDEER TOW TO THE NEXT PHASE`. After destroying the truck, check that the final
  pickup reads `TRUCK DESTROYED, TOWING TO EXIT` for both drivers.

## Layered blizzard (0.0.91-dev)

- [ ] From the cockpit and mirror, check that nearby track details show through the inner cloud and traffic becomes
  harder to see as it moves behind more layers. Confirm the shells rotate over each other and clear when the attack expires.
- [ ] Check the same hit at normal driving speed in a room. Verify that only the affected driver sees the cloud layers
  and that the fog and snowfall clear together.

## Short-range blizzard fog (0.0.90-dev)

- [ ] Catch both a frost bolt and a snow cloud in the cockpit. Watch the road and other cars fade into close fog while
  the shell rotates and snow falls in front. Check that usual visibility returns as soon as the hit expires.
- [ ] In a room, let one player take the hit while the other follows outside it. Verify the view stays clear for the second
  player. Repeat during a phase transition and check that the fog clears with the attack.

## Rotating blizzard (0.0.89-dev)

- [ ] Catch a snow cloud and a frost bolt at driving speed. From the cockpit, check that the 126-unit shell follows the car,
  rotates visibly, and fills the foreground with diagonal snow right from the hit. Check that the particles clear when the effect ends.
- [ ] In a two-player room, have the second player watch from outside the attack. Check that only the affected driver's view
  fills with the blizzard.

## Ice attacks, truck swipes and wreck clearance (0.0.88-dev)

- [ ] In a two-player room, place one car in a snow cloud or frost-bolt impact and the other outside it. Confirm the affected
  driver gets an opaque snowy whiteout for three seconds and the other driver can still see the road.
- [ ] Hit an ice barrel and drive over a ground-pound slick. Look for a splattered outline and check that grip returns at its edge.
  Clip a heavy rolling barrel and compare the contact with a lighter timed barrel.
- [ ] Drive near the blast ring for a red barrel and let an ammo barrel time out. Compare the visible explosion, warning and
  damage at the edge. Check the bigger explosion when the truck goes down.
- [ ] Approach on either side of the truck, including on a bend. Watch it brake, then sweep toward the car alongside. Pull
  away or hang back to check the dodge and recovery. Check the same maneuver from the host and guest.
- [ ] Destroy the truck on the exit approach with cars behind it. Watch the cab and trailer stay overturned while the
  reindeer and cars clear them. Check both the tow and the release into the Arctic exit in solo and in a two-player room.
- [ ] Listen to the opening ice wall crack and fragment landings from the grid and from behind the truck.

## Truck movement and vehicle contact (0.0.87-dev)

- [ ] At green, watch the truck pass between the grid columns. Repeat at chase speed with a side ram, a front ram and a
  brake check. For each maneuver, compare a clear dodge with a real collision. Check the truck's steering, speed and trailer motion.
- [ ] In solo and on a two-player guest, pass the truck and keep driving. Check that it briefly accelerates toward the passing
  lane while the driver stays in control. Dodge by changing lanes or pulling away.
- [ ] Clip a rolling barrel and hit an ice wall. Compare the response with an ordinary stock collision. Check that a timed
  barrel still bursts on contact or at its fuse and that a wheel or rear plow hit still scores boss damage.

## Arctic exit from Toy Works (0.0.86-dev)

- [ ] In a two-player room, let the truck run extra Frozen Lake laps while one driver waits on the Toy Works connector. Destroy
  the truck. Watch the tow follow the connector from that driver's pickup point, join smoothly at the merge, and take the next exit.
- [ ] Compare both screens at release and drive both cars across the finish. Check both drivers' times in the results.

## Arctic exit after lapping (0.0.85-dev)

- [ ] In a two-player room, let the truck lap one driver on Frozen Lake before destroying it. Both cars should be picked up
  where they are and carried along the rest of their current laps. Watch for the lapped driver to reach the next exit without
  being carried through another circuit.
- [ ] Drive both cars down the Arctic exit road. On both screens, confirm both finish through the stripe and appear in the results.

## Reindeer flight and wheelspin (0.0.84-dev)

- [ ] Follow a tight North Pole transfer and the Arctic exit tow from the cockpit. Watch for a gradual climb and descent as
  the pair clears nearby cars. Confirm the pair stays together and in view.
- [ ] Check that the car pitches with its climb and descent, banks into turns, and levels off before the tires touch down.
  Check the traces stay at the bumper and the car faces along the road when control returns.
- [ ] During a tow, accelerate in gear, shift to neutral, then brake. The driven wheels should spin, coast and slow. The cockpit
  speed displays should follow wheel speed and return to road speed on release. Repeat in a room and watch the other player's tow.

## Gameplay follow-up (0.0.83-dev)

Use matching builds for the two-player room. Replay the same sections solo to compare handling and results.

- [ ] In Toy Works, watch the truck pull slightly farther ahead and the Yeti reach the roof sooner. Check that the takeoff, landing
  and gift stay lined up while following at normal speed.
- [ ] Steer across a barrel spill and the truck's ice. Compare grip in each patch and as the tires return to dry road.
- [ ] Let a side ram land and check the truck's steering and the collision. On a brake check, watch the rig brake sharply after the warning. Try
  steering clear, then try rear-ending the rig to check the game's normal collision response.
- [ ] Leave the truck alive through the first full Frozen Lake lap of the truck fight. Count three ammo presents across the lanes
  at each quarter mark through three-quarters. Confirm pickups and wave timing agree on both screens.
- [ ] Finish the truck once at cruising speed and once during a brake check. Check that the explosion starts at the truck, the
  truck rolls and slides to a stop, and the slower wreck travels less far. Compare both screens in the room.
- [ ] Let the final tow pick up drivers at different points. Check that the tow moves slower through the lap and that the cars
  roll out smoothly before the Arctic exit turn.
- [ ] Compare assigned AI names with their solo and room results rows, including on the guest's screen.

## Truck cornering (0.0.81-dev)

- With `[Truck] CruiseSpeed = 158`, watch the truck approach a tight North Pole bend. It should brake before turning, then
  accelerate back to cruise. The host's `Workshop combat pace` entry shows `cruise`, the geometry-limited `road` speed,
  the selected `target` after attack overrides, and `actual` in game units/s.
- Watch a phase sprint through a bend and the Workshop boarding approach. Check that the pack tow still releases on time in a room.

## Configured truck cruise (0.0.80-dev)

- With `[Truck] CruiseSpeed = 158`, check the host's `Workshop combat pace` log on a straight and a bend. `cruise` should read
  87.8 units/s. During a brake check, `target` should drop while `cruise` keeps the configured value.
- Start a new chase with `CruiseSpeed = 172` and check for 95.6 game units/s. In a room, set a different value on the follower
  and compare truck movement on both screens. Use matching builds. Check the phase sprint and the Workshop boarding crawl.

## Reindeer cockpit visibility (0.0.79-dev)

- In a tight North Pole tow, watch the reindeer from the driver's seat. Both should stay ahead and visible as another car
  crosses their path. Check the traces stay attached and shorten again after traffic clears.
- Repeat in a two-driver room. Check pickups, the Arctic exit release and fly-off, and a wreck recovery. Watch for sharp rises
  in a stacked crossing and clipping against a nearby car.

## Native results (0.0.78-dev)

- In solo play, finish a Workshop victory and an escape. Check the normal race summary after returning from the track. Verify
  driver, damage, dodges, respawns, finish time and medal. A driver who never crosses the finish shows DNF. Medals are awarded
  only on victory. If the race ends the overall run, check the Workshop table in the run recap and dismiss it normally.
- In a matching-build room, finish with two humans and AI. Open the ordinary results screen, compare times and AI rows on
  both machines, and check that late rows fill in. Check Back to Lobby and Leave Room as host and follower.
- Race another map in the same room. Confirm the original results headers and scoring return, including tournament totals
  when playing a tournament.

## Trailer and Yeti gun hits (0.0.77-dev)

- Shoot through the open half from behind and from both rear angles. Visible limbs, head and chest should register during the
  damage window. Shots through an empty gap should continue to the liner or deck. Shoot the door edge and frame while it opens.
- Put another car between you and the door and check that it still intercepts the shot. Check ammo barrel and gift brace shots.
- In Frozen Lake, check shots against the roof Yeti's outline and the final truck target. In a room, check that a follower's Yeti
  hit gets feedback after the host accepts it.

## Larger hazards (0.0.76-dev)

- Compare the heavy, explosive and ice barrels to the smaller blue ammo barrel. Check that the larger barrels clear the bay
  and the ammo barrel still responds to contact and gunfire. Let one ammo fuse expire and compare the blast to its ring.
- Shoot the orange brace on both sides of the road. Check the eight boxes fall onto that side, the truck clears pieces on
  contact, and the opposite half stays driveable.
- At Frozen Lake, dodge the larger frost bolt and drive around an ice wall. Check that the warning matches the hazard's
  footprint and that two adjacent wall blocks leave a route around them. Use matching 0.0.76-dev builds in rooms (protocol 26).

## Combat tuning and Arctic exit (0.0.75-dev)

- In solo or on the host, find `Workshop combat pace` lines in the log. Compare `road` (field estimate), `target` (after
  scripted speed changes), and `actual` (current truck speed). Check a straight, a bend, a brake-check and the final truck fight.
- Check the damage from a heavy barrel, an ice wall and a truck ram against the prior build with the same car and loadout.
- At the Arctic exit fork after the final tow, watch nearby and trailing AI. Confirm each takes the open exit on reaching it
  and crosses the stripe. Check the runoff if any AI finish before you.

## Attack warnings (0.0.74-dev)

- During an attack wind-up, confirm the cockpit has only the stock money and targeting lights beside the shifter. Read the
  Yeti's barrel wind-ups and the lane markings, then check the truck's flashing brake lamps on a brake-check or swerve.
- On Frozen Lake, look for the frost-bolt and ice-wall road warnings. In a matching two-driver room, check the cues from
  both cars during the same attack.

## Ending audio and paired reindeer (0.0.73-dev)

- Keep the normal music and engine levels. Listen to the opening wall crack and ice landings from the grid, then to the
  train's chuff, bell and whistle on the Arctic exit. Check that all cues are audible without drowning out the cockpit mix.
- Clear a phase with another car crossing one buck's path. Check that both reindeer climb and descend together with their
  traces attached. Repeat during departure and from both views in a matching two-driver room.

## Reindeer clearance (0.0.72-dev)

- Clear a phase with cars bunched and one facing away. Watch both when a buck moves toward a car and when a car closes
  on a buck. The buck should climb clear and settle back into position with its harness still attached.
- Repeat into North Pole Crossing in a matching two-human room. Check both views during pickup, crossing, touchdown and
  fly-off. Include a driver approaching the departing team and check that both drivers regain control behind the trailer.

## North Pole ammo cadence (0.0.71-dev)

- In Phase 2, follow just behind the trailer for 45–60 seconds and watch the barrel releases. An ammo barrel should follow
  at most two hazard drops when the truck keeps attacking. Repeat farther back within attack range and compare the release
  timing on both machines in a matching two-driver room.

## Ally spacing and ammo barrels (0.0.70-dev)

- Approach the same ammo barrel as an ally at close range with a depleted rack. Repeat as the joining driver in a matching
  two-human room. The ally should yield and the human pickup should clear the barrel for the room.
- Let several bots run low on ammo, then let an unreserved barrel roll toward them. Check that one bot goes for it and the
  others keep driving. Compare an ammo barrel with a sky-blue ice barrel at speed during the night chase.
- Run alongside an ally and then close from behind during pursuit, hazard dodges and ammo approaches. Check that the ally
  holds a clear line and leaves braking distance behind a human. Include a narrow bend and repeat as the joining driver.

## Phase tow direction and clearance (0.0.69-dev)

- Clear a phase with the cars bunched and one car sliding or facing away. Check that the team lifts along each car's motion,
  turns gradually and accelerates after the turn. Watch the paths where cars cross.
- In a two-human room on matching builds, repeat with one driver far behind and one near the trailer. Check that both arrive
  together and gain control rolling behind the trailer. Repeat at North Pole Crossing and on the approach to Toy Works.

## Low phase tows (0.0.68-dev)

- Clear a phase under throttle, then repeat with a car far back and another beside or ahead of the truck. Watch the pickup
  and flight for low, continuous motion and scenery clearance, especially around North Pole Crossing and the Toy Works approach.
- In a two-human room on matching builds, check that the cars form up on the road and both drivers regain control together
  with forward speed and room behind the trailer. Try one transfer with the cars tightly bunched.
- Win the final fight and check the Arctic reward tow and the three Santa passes.

## Trailer suspension recovery (0.0.66-dev)

- Follow the trailer through fast left and right bends on Arctic Glacier and Frozen Lake, then watch all tandem tires
  on the following straight. The body should move in the bend and settle toward level on the straight without burying a tire.
- Repeat after a side contact and observe the follower view in a two-driver room.


## Santa's Arctic flyovers (0.0.65-dev)

- Win the chase and drive out onto the Arctic road. Check that Santa approaches from ahead and passes low overhead three
  times. Repeat from a slower speed and a different lane.
- Follow the sleigh as it joins the moving train and accompanies it to the station. Check that the bells are audible, the
  sleigh clears scenery, and the same route after an escape does not show the reward. Check P6 resupply in the same playthrough.


## Barrel colors and roadside presents (0.0.64-dev)

- From the cockpit at night, distinguish the sky-blue ice barrel from the deeper blue ammo barrel through the wind-up, rollout
  and contact. Check that the sky-blue road warning matches the ice hazard.
- Approach the oversized gift piles on both shoulders, shoot the bright brace, and check that the three gifts spill onto the
  near side with a clear lane left. Check that truck contact removes individual presents and the rest clear within 15 seconds.


## AI loop driving and roof shots (0.0.63-dev)

- Let all five teammates run with you for at least one extra lap in each combat zone, then take its exit. Pay particular
  attention to North Pole Crossing, both tight Village turns and the merge after a tow. If a teammate stops or falls behind,
  record the zone, lap, location and whether it overshot, turned the wrong way or queued behind another car.
- In P5 follow the teammates as they catch the truck. Watch for shots that reach the roof Yeti around the trailer and check
  their damage credit on the results card. With verbose logging on, compare the roof-shot lines to the moments shots land.


## Side rams and P6 swerves (0.0.62-dev)

- Gain alongside the rig on both sides, including on a bend. Check that the directional warning comes before lateral movement
  and that the truck follows through if you hold your lane. Repeat while lifting or moving away during the warning to check the dodge.
- Stay behind the rig in P6. Watch for consecutive left and right swerves with enough room to stay clear. After a swerve, check
  that the rig returns to its running line and the trailer follows.
- In a room with matching builds, approach on opposite sides at different closing speeds. Check that both drivers see the same
  direction and the truck hits each car at most once in a sweep.


## Targeted brake checks (0.0.61-dev)

- [ ] In P3, P5 and P6, drive close behind the center of the trailer at chase speed. Watch for flashing brake lamps followed
  by a short, sustained brake check. Repeat from a full lane to the side, from farther back and while falling behind.
- [ ] On one check, steer out from behind the trailer as the lamps start flashing. Compare it with staying in the trailer's
  path and closing during braking. Check that the truck pulls away after the braking window.
- [ ] In a two-human room on matching builds, place one driver ahead and one directly behind the trailer. Compare brake lamps
  and truck motion on both machines. Swap driver roles and check that the driver behind is the one who sees the brake-check text.

## Timed offensive barrels (0.0.60-dev)

- [ ] In solo P2, hit a red explosive barrel before its fuse expires and let another expire untouched. Repeat for the ice
  barrel. Check for one blast or one slick at the barrel's position, including when an AI car makes first contact.
- [ ] Repeat in a two-human room on matching builds. Let the follower hit a barrel first, then aim toward the next barrel
  and steer away just before impact to let its fuse expire. Check the effect position on both screens and verify that blast
  damage is applied once. Repeat with both cars converging on the same barrel.

## Roof Yeti ice attacks and escape timer (0.0.59-dev)

- [ ] Enter P5 and watch ice walls spawn on a straight and a bend. Compare every block's base to its amber outline.
  In a two-human room on matching builds, check that both drivers see the same one- or two-block layout.
- [ ] Watch for the early frost breath and the amber frost-bolt outline. Stay in the marked area through one impact,
  then dodge a second bolt after it leaves the Yeti's hand. The first should frost the car and the dodge should keep the view clear.
- [ ] Keep the fight active past six minutes of combat. Verify that the clock starts at 7:00, pauses during transfers and the
  Workshop drive, and triggers the escape when it reaches zero.

## Pending playtest changes

Run each check when its change has landed in the [playtest plan](PLAN.md#pending-playtest-changes-2026-12-05).

- [ ] Clear an outdoor phase with players far apart. In a two-human room, watch both paths from pickup through landing.
  Check for smooth turns and speed changes, clearance between carried cars, and control returning to both players together.
- [ ] Follow the truck through the Glacier sweep and the Pole hairpin and onto the following straights. Watch the trailer
  settle and both sides of the tandem return to the road surface. Repeat after side contact.
- [ ] Compare a regular phase tow with the post-crash tow into the Arctic exit (0.0.58-dev). The last tow should feel
  slightly slower. In a two-human room on matching builds, check that both drivers land and regain control together.
- [ ] Listen to the opening ice wall and the arriving train from the cockpit with engines and music playing (0.0.57-dev).
  Check that the crack, fragment thuds, train chuff, bell and whistle are a little quieter and still audible.
- [ ] On a win, watch several low sleigh passes directly overhead as the pack exits. After the last pass, watch Santa join
  the incoming train and follow it toward the station.

## Phase tow facing (0.0.56-dev)

- Clear Arctic Glacier and North Pole Crossing on bends with cars spread out. Watch each pair face its travel as the pack
  assembles, turns across the map and lines up with the road for release.
- Repeat with a trailing follower in a two-human room. Check the tow facing from both cars through landing, then check the
  handoff into normal driving at Toy Works.

## Rear trailer wheels on the road (0.0.55-dev)

- Follow the truck around the Arctic Glacier bend while combat is still active. Watch both rear wheels at the bend entry,
  apex and exit. They should stay inside the road edge.
- Repeat the Pole hairpin during a sprint and make side contact in the Village. The trailer should stay pointed along the
  road, rock on its suspension and still contact the car. Repeat with two players on matching builds.

## Trailer tracking through turns (0.0.54-dev)

- Follow the truck through the Glacier sweep and the Pole hairpin before clearing a gate. Watch the tandem track inside
  the cab's line in both directions and straighten once the cab is back on the straight.
- Ram the trailer from the side as it exits a bend. Check the trailer's response and recovery, and verify a wheel hit still
  registers. Repeat through a Village corner and watch for a sudden swing or wheel snag.
- Watch a sprint enter a corner and slow into the next fight. Repeat in a two-human room and check that the trailer's motion
  and bumper follow the same path on both clients.

## Over-map phase transfers (0.0.53-dev)

- Clear an outdoor phase late in a lap. Watch the reindeer pick up the cars, climb, cross over the scenery and land the pack
  together with the truck already ahead. Clear another phase just after the fork has committed to another lap.
- Watch the trailer through the sprint bends and the handoff into the next fight. At Toy Works, drive into the hall after
  landing and check the trailer's roof clearance and the Yeti's boarding scene.
- Repeat in a two-human room on matching builds, with the follower trailing when the gate clears. Check synchronized release,
  lap progress and normal driving after touchdown.

## Trailer roll and route guidance (0.0.52-dev)

- Hit the trailer from either side on the Glacier and follow it through a fast bend. Watch for body roll and settling behind
  the cab. Continue through Toy Works and check that the trailer clears the roof beams.
- With no car ahead, reset near the Pole crossing and again by a fork. Check that the car faces down its current lap and that
  the arrow and fork instruction lead back to the chase. Wreck and check the first turn after the reindeer release, too.
- Drive up to a closed turn-off and check that the striped barricade stops the car while the loop remains clear. Clear the
  phase and check that the exit opens and the arrow follows the new route. Repeat with two matching builds and one driver
  trailing the pack.

## Heavier trailer (0.0.51-dev)

- Ram the trailer from either side on a straight and then near a bend exit. Check how far the rear swings and watch it settle
  behind the cab.
- Follow the truck through consecutive turns, a cutoff and Toy Works. Check whether the trailer recovers smoothly after contact
  and stays clear of the hall.

## Level pack tow and trailer (0.0.50-dev)

- Clear a phase with cars switching lanes. Watch a crossing car lift briefly and settle back into the two-wide pack. Follow the
  rest of the connector and check that the pack cruises at one low height behind the trailer.
- Clear a phase with the cars already in rows. Check that the pack stays level through pickup. Repeat the crossing case in a
  two-human room with 0.0.50-dev on both machines.
- Follow the trailer through opposing bends and a cutoff. Hit the trailer as it exits a bend and watch it settle behind the
  cab. Check Toy Works clearance and confirm a clean outer-tyre hit still scores.

## Tows behind the trailer (0.0.49-dev)

- Clear a phase with a fast driver behind the truck and a second driver already ahead. Confirm both are placed behind the trailer
  at pickup and stay there through the rolling release.
- Clear a phase on a bend in a two-human room. Compare the trailer-to-pack gap during flight and as all six slots land.
- Wreck ahead of the truck and check that the recovery tow lets go behind the trailer. After destroying the truck, check that the
  Arctic reward tow reaches its grid.

## Trailer yaw guide (0.0.48-dev)

- Follow the rig through consecutive left and right bends and onto the next straight. Watch the rear wheels track through the
  bends and the trailer settle behind the cab.
- Strike either side of the trailer near a bend exit. Check that it returns smoothly without whipping back across the road.
  Repeat during a cutoff and check that a clean outer-tyre ram still scores.
- Follow the rig through Toy Works, then repeat in a two-human room. Compare trailer clearance and recovery on host and follower.

## Moving reindeer pickup (0.0.47-dev)

- Clear the first gate while driving at speed. Check that the reindeer hook the car without a stop and turn it gradually toward
  formation. Repeat beside another car or while changing lanes.
- Clear a gate with some cars slow or stopped and others still driving. Watch the faster cars carry their momentum while the
  slow cars get moving and join the pack. Check the descent and rolling release.
- Run 0.0.47-dev on both machines and have the follower clear a gate while moving. Compare pickup motion and the shared release,
  including the Arctic reward tow.

## Final truck fight (0.0.46-dev)

- Play through Toy Works and the two-Yeti fight. At zero roof HP, watch the roof Yeti fall, check that the bay stays shut, and
  shoot or ram the truck to reduce its separate bar. Confirm that no more Yeti attacks start.
- Watch Santa fly in with runner sparkles and drop three waves of ammo. Drive through a present with room in the gun rack.
  Check that it disappears and only the available ammo slots refill.
- Drive near the truck during a cutoff or brake check. Take one hit and dodge the next. Cross the wheel-width ice strip and
  check that grip returns after leaving it or after it melts.
- Finish the truck. Watch for one crash and explosion, the shared Arctic tow, the train and the results. On a second run, let
  the combat clock expire and check the escape finish without the train.
- Run 0.0.46-dev on both machines. Have the follower land the last roof shot, claim a present and finish the truck. Compare the
  target, cleared presents, ice strip, crash and tow timing on both screens.

## Sleigh trail and roof Yeti (0.0.45-dev)

- While driving at night, look for two golden sparkle trails from the sleigh's runners during the flyover. Watch them from
  the cockpit as Santa passes overhead.
- Shoot the bay Yeti when exposed and the roof Yeti during P5. Check for a red puff on accepted bullets and the stock puff on
  the trailer. On the last roof hit, watch him tumble clear and check that roof attacks stop.
- Use the same build on both machines and have the follower land the last roof shot. Check the red puff, cleared target and
  tumble on the two views.

## Pack tow and nitro (0.0.44-dev)

- Clear a gate with six cars close together, then clear another with the pack split across lanes and spread along the road.
  Watch the truck's brief blue exhaust and the reindeer rising before crossing paths. Check clearance as the cars descend.
- Hold throttle through release. Check that the initial rollout is moving and steering responds immediately after the reindeer
  leave. Repeat with an AI car that was wrecked as the gate cleared.
- Use 0.0.44-dev or later on both machines. Check the same truck boost and common release from host and follower views, including
  the Toy Works approach and the Arctic exit.

## Loaded trailer (0.0.43-dev)

- Watch the trailer through a tight bend and both directions of the truck's cutoff. Hit its side at speed and watch how much
  the trailer swings and how quickly it settles. Confirm a clean hit on an outer tyre still scores.
- Follow the truck through Toy Works and across a reindeer transfer. Watch for a visible hitch gap, contact with the hall roof,
  or jumps in the trailer pose as it swings back.
- Run the same build on two machines. Compare the host's trailer swing under contact with the pose and wheel contact visible
  to the follower.

## Gift ramps (0.0.42-dev)

- In the North Pole, Village or Frozen Lake, shoot the bright brace from behind the ramp. Check that the gifts tumble into
  one side of the road, a car can knock a gift aside, and there's room to pass on the other side.
- Shoot a brace just ahead of the truck. Watch for the pieces it touches to break and the truck to slow briefly during combat.
  Leave another spill alone and check that any surviving gifts disappear within 15 seconds of the shot.
- In a two-human room with 0.0.42-dev on both machines, have the follower shoot first. Compare the start and expiry of the
  spill, and check that the pieces the host's truck hits disappear on both machines. Check solid contact for the follower too.

## Truck cutoff (0.0.41-dev)

- During combat, gain alongside the truck in the left lane and then the right. Check for the flashing truck lamps,
  followed by a swerve toward your lane and a return to center. Stay close on one pass to feel the shove, and back off on the other
  as soon as the warning appears. Check the trailer swing through a bend.
- With 0.0.41-dev on both machines, have the follower attempt the pass. Compare the warning, lane and steering on both clients.
  Drive in the opposite lane while your teammate gets cut off and check that your car stays clear of the shove.

## Physical trailer hitch (0.0.40-dev)

- Watch the full rig at green, around a left and a right bend, and through a phase transfer. The trailer should follow and swing
  at the hitch without separating, crossing the cab, or rocking over. Hit the trailer hard from each side and watch it settle.
- Follow it through Toy Works. Check for clearance under the hall, the Yeti's leap onto the moving roof, and barrels clearing the
  door. Ram a rear tyre on a bend and check that contact matches the visible wheel.
- Use 0.0.40-dev on both machines. Compare the trailer swing, doors, and wheel positions when it brakes, turns, or takes a side hit
  on the host. The follower should see the same swing with a short playback delay.

## Combat wheel rams (0.0.39-dev)

- With a plain bumper, strike an outer tyre with the trailer doors shut. Look for `WHEEL RAM` and a drop in the shared bar.
  Try a shallow scrape along the shell and a slow bump. Compare clean hits of similar speed at the rear axle and near the cab.
- Repeat with a plow and with a spike. Check that a clean hit does more damage than a plain bumper. Clear a phase with a wheel ram
  and check that the bar stops at the gate and the usual tow starts.
- Use 0.0.39-dev on both machines. Have the follower ram the wheels and confirm both boards show the resulting health.

## Ice barrels and larger red blasts (0.0.38-dev)

- In the North Pole and Village, let a green barrel finish rolling, then hit another on contact. Check that each leaves irregular
  ice, that the car slides inside the visible edge, and that normal grip returns promptly when it leaves.
- Follow a red barrel aimed at the middle and dodge through the clear outer lane. Compare the warning ring with the blast and
  try a red barrel near either edge. When a roof wall follows green ice, verify the spill clears in time.
- Repeat with both clients on 0.0.38-dev and compare where the ice forms when either driver hits a green barrel.

## Phase tows (0.0.37-dev)

- Clear a gate with cars spread across the loop. Check that reindeer take each car, including the tail of the pack. Watch for
  teams traveling at different speeds and releasing on the same beat in separate grid spots. Healthy cars keep their damage.
- In a room with both players on 0.0.37-dev, repeat with one driver well behind. Compare the release, the next attack, and when
  steering returns. Check that the host's AI and both humans make it to the new start.
- Drive through Toy Works after the tow. The finale starts as the first car exits the hall and the roof Yeti is aboard. Confirm
  roof hits count during a truck ram, bay hits do no damage and the bay door starts to close as the barrel leaves.
- Beat the finale and confirm the Arctic exit tow releases the pack before the train arrives. Finish the run.

## Short P1 chase

These are historical checks for the pinned 0.0.2 prototype.

Use the [checked 0.0.2 mod folder](https://github.com/htubdawg/HalfGripSantasWorkShop/tree/0a97d31609e961ed570f39653cff3a504114089a/SantasWorkshop).
The playtest logs `Loaded Santa's Workshop 0.0.2`.

- [ ] Select Santa's Workshop from the Multiplayer map picker as the only human, equip a gun and start. Follow the truck
      around the short course. Check that it eases off when the pack falls behind.
- [ ] Dodge both marked lanes. At pixelization 4, look for the high overhand wind-up, the low rolling release and the Yeti's
      face and coat through the left opening. Confirm the barrels clear the trailer with the right door shut.
- [ ] Shoot the exposed Yeti and watch the health drop. Check that shots into the shut half deal no damage. At zero health,
      the door shuts and the truck sprints away. Finish the lap and check that the game reports `CHASE CLEARED`. If you
      reach the exit or run down the clock with health left, finish the lap and check for `YETI ESCAPED`.

## Full fight playthrough

Install the 0.0.19-dev build and start Santa's Workshop solo or as the only human in a Multiplayer room. Equip a gun.

0.0.19-dev, loop per zone (see the [layout](chase-layout.png)):

- The grid road merges into the Arctic Glacier loop. Keep lapping it while the Yeti has P1 health; the board says ARCTIC GLACIER.
- Clear the gate: the doors shut, the board says FOLLOW THE TRUCK OUT, and the truck takes the fork onto the Glacier road ahead
  of you without stopping. If it had just passed the fork, it leads one more quiet lap first.
- The fight reopens as soon as the first car reaches the North Pole loop. Drive the figure eight through the crossing at the Pole
  (watch for cars on the other diagonal), then the Village blocks, the Toy Works hall and the Frozen Lake hairpin.
- After the last gate, the truck leads out onto the exit road and drives off; cross the finish for results. The AI follow.
- Watch the minimap, the AI in the loops (corner speed in the Village and the Lake hairpin), and whether the six-car fight ends
  before the five-minute escape.
- (0.0.23-dev) The escape clock only counts while fighting: the `CHASE Ns` counter at the top right should stop while you follow
  the truck between loops and along the Toy Works road, and run again when the fight reopens. The Yeti should now still be there
  to fight at the Frozen Lake. Say how long the whole run takes and whether the fight drags.

0.0.18-dev changes to look for (owner's playtest answers, 2026-12-04):

- A blue ammo barrel flashes and explodes about 1.5 seconds after release; a red explosive still gives its longer warning.
- After a phase clears, the truck starts fighting again as soon as the first car (you or an AI) reaches the next zone,
  instead of waiting for most of the pack. It still drives ahead and waits on the road until then (the hidden route is not built).
- With six cars, a hit removes about a quarter as much of the bar as in 0.0.17-dev. With `Debug.VerboseLog` on, the log has
  `Workshop field: 6 cars, Yeti health scale 4`. Note whether the fight now gets to the snow, ice, brake-check and PIT attacks,
  and whether it ends before the five-minute escape.

- Hold your spot at green. Watch the truck come through the center from behind as the AI pull away, then follow the pack.
- Follow the five AI through the first three phases. Read the lane warnings and Yeti wind-ups, claim a blue ammo barrel and fire
  through the open rear. Let a car wreck and watch the reindeer return it to driving behind the pack.
- Pass the truck during combat. Check that the view frosts over and the brakes bring you to a stop. The ram should move your
  car, and you should regain the throttle and clear view once the trailer passes.
- Look through the right-side openings in the Workshop for the conveyor and present grab. Keep driving and meet the truck
  for the finale.
- Clear the last health gate and drive through the Arctic finish for `CHASE CLEARED`. Try another run with health left
  for `YETI ESCAPED`.

### Truck livery and accessories

- The truck shows the red Santa's Workshop paint with claw marks, cab flames, stacks, roof horns, plow and trailer bulbs.
- The bulbs and lettering read at night under pixelization.
- At green the plowed truck passes between the grid columns without touching a car; the plow pushes cars in the front-pass ram.

## Full fight development checks

Collect these with the full fight playthrough. The current six-zone prototype logs `Loaded Santa's Workshop 0.0.17-dev`.

- [ ] From behind the open left door, look for the low blue-barrel rollout, red overhead lift, green sap toss, frost breath
      during the chest beat, and the two-hand ice pound. Check that each cue comes before the lane effect. The brake lamps
      should flash with the doors closing for a truck attack.
- [ ] Follow the truck after a phase clear and through the workshop. Check that it stays visible, follows the road and
      slows into the next phase. With verbose logging on, the log includes the distance at each phase transition.
- [ ] In the North Pole, let a red explosive barrel and a blue ammo barrel detonate. Check that the warning ring spans
      1.5 lanes and gives way to a pale shock ring and a brief warm light on the road. Look for fire, sparks and smoke,
      listen for one wreck sound per barrel, and check that the road stays readable through the blast.
- [ ] Drive through a green sap patch and check that the sap briefly reduces grip.
- [ ] In the Village, try staying in and then leaving the marked lane before a snow or ice attack. Check that fog and grip
      recover. Test the brake-check straight behind the trailer and the side swipe beside it.

- [ ] Shoot a blue-banded barrel near its rollout with exactly one free slot in the gun's ammo rack. Check that one clip or
      loose shell appears in the rack and the barrel vanishes without exploding. Drive into a second blue barrel with an empty
      rack and confirm it refills. Check that a full rack leaves the barrel armed.
- [ ] Clip a red barrel from the side and hit another head-on. Check that the barrel deflects or tumbles and the car reacts
      to the impact. Try jumping or changing lanes to clear one.
- [ ] Try hitting a blue barrel from farther back, then watch an unclaimed barrel flash amber and explode as its fuse expires.
      Drive around the marked area. Restart to see a different mix of short ammo rolls and long underhand rolls.
- [ ] Catch and pass the truck during combat. With a plow or spike, strike its open rear frame at speed and verify the boss
      health drops. Repeat against a shut door or from the side and check the hit does no damage.
- [ ] Pull clear of the cab and hold the throttle. Check that the icy view persists and the brakes bring you to a full stop.
      Take a hit and check for one shove with damage. Check that the brakes hold after the shove until the trailer clears.
      Overtake again from behind the trailer. Check that a missed ram also keeps the brakes on until the trailer clears,
      and that passing during the Workshop is safe.
- [ ] Brush the tractor's nose, each side of the trailer and the rear bumper in a bend and on a straight. Check that the car
      reacts at the visible surface, that it can still pass, and that the open bay still admits gunshots.
- [ ] Follow the five AI through a bend and a phase gate. Look for their tracers entering the open rear and lowering the shared
      bar. Check that they give the closed trailer room, avoid marked lanes and hold fire when a teammate blocks the shot.
- [ ] Let the AI fire for a while. When an AI with low ammo has a clear path to a blue barrel, check that it moves into the lane
      and collects the barrel before it explodes. Approach another blue barrel yourself and check that you can still claim it.
- [ ] In the North Pole, shoot a gift stack shortly before the truck reaches it. One clear hit should scatter the gifts into
      its path and briefly slow the truck when it crosses them. Shoot a second stack with the truck already past it and check
      that it keeps driving at its normal pace. Check that a car blocking the shot shields the stack.
- [ ] Repeat the same opening hit at `[Yeti] HealthScale = 1.0` and `2.0` in a new solo run or one-human room. At `2.0` it
      should remove about half as much of the bar. Both runs should switch phases at the same health marker.
- [ ] Wreck in a solo run and in a one-human room. Check that the stage clock keeps running, the reindeer appear in front
      of the car and the traces stay attached through a bend. Check that health returns and steering resumes when the bucks
      fly away. Let a teammate wreck and confirm the same car returns to the formation and can shoot again.
- [ ] Wreck near the Arctic finish. Check that the tow lets the car go before the stripe and that driving over it opens the
      results. Wreck twice in the same run to check that the fire, tow and controls reset each time.

- [ ] At green, stay behind the back row. The truck should already be rolling between the two AI columns, with its door shut.
      The AI should advance in their grid lanes and regroup behind the truck once it clears. Crossing the start stripe should
      leave the chase running. Follow the truck and AI
      through the bends and look for amber shoulder stripes at each zone entrance on the [point-to-point route](chase-layout.png).
- [ ] Drive forward through the separate finish stripe at the Arctic exit once. Check that results open and that the AI cars
      brake in the runoff. In another run, cross the finish from the side in the snow or backwards and verify the chase continues.
- [ ] With HalfGripMiniMap 1.2.6 installed, look at the GPS and the screen minimap. The Workshop start and finish should appear
      as separate ends. Load a regular circuit and verify its map still draws all the way around.
- [ ] Clear P1 early and confirm the health stops at its marker and the door shuts. Follow the truck into the North Pole and
      confirm it resumes combat when most of the pack arrives. Check a late clear too.
- [ ] Enter the Workshop at race speed and at pixelization 4. Check that the overhead sign, lane edges and window openings
      stay readable. Look for the wrapping station and toy racks behind the conveyor. Keep left and right on separate runs
      and confirm the scenery leaves both outer lanes and the truck clear.
- [ ] After clearing the Village phase, drive through the Workshop and look through the openings on the right. Check that
      wrapped gifts move on the conveyor and that the Yeti picks one up and runs into the loading passage. Follow the truck
      through the hall, check that steering stays available and the phase has no attacks, and check that the Yeti returns
      to the trailer for the finale. In a late clear, verify that driving through before the phase changes still lets the run
      advance after the pack regroups.
- [ ] Destroy the truck and finish the quiet Arctic section for `CHASE CLEARED`. For an escape run, let the combat clock
      expire with the boss alive and check for `YETI ESCAPED`.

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

## Village dressing checks after placement

0.0.20-dev places the dressing ([renders](route-dressing.jpg)). Also check:

- [ ] Frame rate on each loop, especially the North Pole figure eight and the Village blocks (the densest), and on the overview
      of a loop from the far side.
- [ ] Nothing stands on the asphalt or blocks the view of a fork or merge; the North Pole crossing stays readable.
- [ ] Sliding off the road into a building, fir or ice formation stops the car like a wall; presents don't.
- [ ] The Toy Works road runs cleanly through the Santa's Workshop front into the hall, truck included.
- [ ] The railway and platform sit beside the exit straight past the finish.

- [ ] Drive past the storefronts and homes at game pixelization 4. Check that snowy silhouettes, warm windows,
      signs and candy stripes remain distinct in the village lighting.
- [ ] Approach the North Pole and square tree from the route and check that each is readable as a separate landmark.
- [ ] Pass through the Santa's Workshop portal in both outer lanes and follow the truck through the hall. Check that the
      portal clears the truck, the drivable shoulders and the existing interior geometry.
- [ ] Restart and leave the course. Check that scenery rebuilds once and clears with the course.

## Owner's list (0.0.36-dev)

- [ ] With the RPG mod: fire a rocket into the open door half. It bursts at the doors, DIRECT HIT, and the Yeti's health drops; into
  the closed leaf or with both doors shut, a burst but no damage. The verbose log's `Workshop RPG:` line gives the shotgun and RPG loads
  and the scale.
- [ ] Sit right behind the trailer (within about five car lengths) for two seconds. Watch for a barrel with a lane mark.
  In the Village and on the Frozen Lake every other close attack is a brake-check. Hang back to see the ordinary attacks.
- [ ] Barrels and the AI: an AI car that drives into a red barrel sets it off at once; into a green one, a sap splash; the heavy
  rolling barrel knocks it about and damages it. Hang back from a blue barrel: an AI teammate goes for it and takes it (the verbose log
  says `collected an ammo barrel` or `drove into an ammo barrel`). A red barrel nobody touches blows after about a second.
- [ ] Follow the truck closely at speed and through bends: it moves smoothly, no shimmer or stutter against the road and scenery.
- [ ] Workshop: the Yeti with the present runs out and leaps onto the trailer's **roof**, and stands there through the Frozen Lake.
- [ ] Frozen Lake (two Yetis): shots into the doors do nothing, shots at the roof Yeti hurt him. The doors only open a crack, now and
  then, to push a barrel out. The roof Yeti throws glowing frost bolts at your lane (lane mark): staying in it frosts the
  screen and makes the car slide for about 3 s. Ice walls pop up across one or two lanes behind the truck: hitting one shatters it,
  hurts and slows you; the AI steer round them.
- [ ] The Toy Works hall ([preview](workshop-hall.jpg)): a timber barn inside, snowy gable roof outside, garlands with coloured bulbs
  along both walls, pennants over the road, moonlit windows on the left. Nothing touches the truck, the factory windows still show the
  Yeti's grab, the frame rate holds.
- [ ] Cross the finish: about 4 s later a results card on the left ([mock](results-card.png)) lists you, any other players and the
  Elves with damage, dodges, respawns, time and a medal (only if the Yeti was beaten). It stays about 40 s, filling in as others finish.
  Say whether the game's own results screen covers it or cuts it short.

## Respawns, barrels, grip, start, ice sound (0.0.32-dev)

- [ ] Wreck on purpose (a solo run from the multiplayer map picker counts as a room). After about a second the reindeer lift the car
  and tow it to the back of the pack, healed. No RESPAWN IN countdown, no snap back to the wreck spot afterwards. If there is a
  second human: on their screen your car just follows the reindeer, with no WRECKED message.
- [ ] (0.0.34-dev) Two humans: every barrel rolls the same way on both screens; the second player can drive into a barrel and knock it
  (it moves at once, no passing through, and both screens show it moving off the same way); touching or shooting a blue one refills
  their gun and clears it on both screens; the host's AI leave it to them when they can reach it.
- [ ] The roads grip noticeably better than 0.0.31 (about 22%) in the corners; the snow beside the road still slides.
- [ ] Hang back at the end of a phase (more than about 120 m behind the pack). REINDEER TO THE RESCUE: the reindeer lift you and drop
  you at the back of the pack, without healing. Not again for about 12 s.
- [ ] At green, drift into the middle of the road in front of the truck: it passes through you instead of ramming you. Later, get
  in front of its plow: within about half a second you are pushed aside and let go, never carried along.
- [ ] The ice wall's break: a dull crack, a deep whump and crunching chunks, no glassy ringing.

## North Pole Crossing redrawn (0.0.31-dev)

- [ ] Drive a few laps of the North Pole loop ([layout](chase-layout.png), [renders](pole-crossing.jpg)). East of the Pole: a right off
  the fork, then a left the other way, a fast run south and a long straight back to the crossing. West: a climb north, a tight
  hairpin and a long straight home. Say whether it still feels like driving in circles, and whether the AI take the hairpin and the
  left-hander without piling up.

## Ice wall sounds (0.0.30-dev)

- [ ] (Redone in 0.0.32-dev, the first version was glassy.) From the grid at green: a crack as the truck bursts the wall behind you, then a few low thuds
  as the pieces land behind the back row (about 0.4 to 1.2 s later). Say whether it is too loud or quiet against the engines
  and music, and whether it sounds like ice.

## Street lamps (0.0.29-dev)

- [ ] Drive the North Pole and Village loops at night, pixelization 4: lamps with wreaths and warm bulbs stand in the gaps between
  the shopfronts on both kerbs, wreaths toward you. Say whether there are too few, too many or too dim.
- [ ] Clip a lamp post: it stops the car like a post, the wreath and lantern overhead don't.
- [ ] Frame rate on the two town loops compared with 0.0.28-dev.

## Workshop boarding, physics barrels (0.0.28-dev)

- [ ] After the Village gate the truck pulls well away from you on the Toy Works road and is crawling through the Workshop hall
  as you reach it. Through the windows the Yeti grabs a present, runs alongside, comes out past the far end of the hall and
  leaps into the truck's open rear. Say whether you saw the leap, and whether you caught or passed the crawling truck first.
- [ ] Every barrel (blue, red, explosive, green) is bigger and rolls as a real object: shove one with the car, watch where it
  stops. A blue barrel blows after 1 s; a shoved explosive blows where it ends up.
- [ ] The board's CHASE counter starts at 360.

## Truck never waits (0.0.27-dev)

- [ ] Drop back or stop on purpose in a fight: the truck keeps driving and pulls away; catch it up again flat out.
- [ ] Wreck and ride the reindeer tow: the truck and the AI don't crawl while you are towed.
- [ ] After a phase gate, stop for a while: the truck drives out of the loop without you, laps the next loop, and the fight opens
  there when the first car arrives. Say whether waiting for the truck to come round on the next loop feels too long.

## Truck pace (0.0.25-dev)

- [ ] In combat, drive flat out: you catch and pass the truck on straights and through bends, but only near full speed. At part
  throttle (third gear) it pulls away. Say whether it feels about 10% slower than your car, too slow or too fast in the bends.
- [ ] With `[Debug] VerboseLog`, the log's `Workshop pace:` lines give your car's top speed and grip and the truck's limits; send them
  with the report.

## Two-human room (0.0.24-dev, `BossRoom`)

Needs a host and one other player in a room (one machine loading slower is enough). Turn on `[Debug] VerboseLog` on both and keep
both `BepInEx\LogOutput.log` files.

- [ ] Both reach the grid and the race starts. The other player's log says `Built the Santa's Workshop Yeti chase as Follower` and
  `Workshop room: following the host's chase`; the host's says `as Host` and `sent the chase to ...`.
- [ ] Both see one truck burst through the ice wall at green and drive the same road (the same laps and exits at the forks).
  Say whether the truck moves smoothly on the other player's screen or jumps.
- [ ] The board shows the same zone, health and `CHASE` time on both screens. Shots and rams from either player lower it.
- [ ] Attacks: both see the same wind-up, the same marked lane and the barrel at the same time. The Yeti aims at either player in
  turn. (0.0.35-dev) With both in reach the Yeti never aims at the same player twice running; the one who has done more damage
  lately gets noticeably more of the attacks (the host's log names each target: `Workshop threat: attack N aimed at ...`).
  A blue barrel taken by one player disappears for both; an unclaimed one blasts once (the other player's car is hurt by
  the host's blast only, not twice).
- [ ] A gift stack shot by either player breaks on both screens.
- [ ] Compare phase clears, the Workshop drive and the truck crash. Both clients should see Santa's P6 resupply and the Arctic train.
- [ ] The other player passes the truck: they get the frost and brakes, and the truck swerves and rams them on both screens (0.0.36-dev).
  While it rams them, the host's car is not braked.
- [ ] The other player wrecks: their reindeer tow brings them back.
- [ ] (0.0.26-dev) The host crosses the line first with the Yeti still standing: the host sees `THE PACK FIGHTS ON`, and the other
  player's truck keeps fighting (it doesn't freeze or coast off). Once the other player finishes, both see the same ending
  (`CHASE CLEARED` or `YETI ESCAPED`). The host's log says `the host finished; its chase carries on` and `every player is done`.
- [ ] (0.0.26-dev) When the truck brakes hard (a brake check, a gate clear) the other player sees it slow at the same moment, not
  slide on and snap back.

## Arctic and finale checks after placement

- [ ] (0.0.22-dev) On the grid before green, look in the mirror: an ice wall stands across the road behind the back row and
  hides the truck. At green the truck bursts through it within a fifth of a second: the middle pieces fly up and aside over the
  cab, the outer ones tumble into the snow, all land behind the back row and sink out of sight about eight seconds later. Check
  the pieces read as ice at pixelization 4 and that no piece hangs in front of the truck. (There is no ice sound yet.)
- [ ] (0.0.22-dev) Look ahead and to the left from the grid: the green aurora curtain hangs above the horizon. It stays over the
  Arctic Glacier and fades out on the Glacier road; it comes back over the Frozen Lake and the exit. Check it isn't hidden by fog,
  doesn't flicker or show seams, and doesn't wash out the road or the truck. Say whether it is too bright or too high.
- [ ] Enter the North Pole. Check that the placed striped pole reads through the ambient snow.
- [ ] On a cleared run (0.0.21-dev), drive the exit road. Once past the Frozen Lake turn-off, the train's headlamp should come
  toward you from the east on the rail to the right of the straight, and the train stand at the station (locomotive by the
  finish stripe, middle coach at the platform) a moment before you cross. Check wheels on the rails, rods following their pins,
  headlamp visibility, steam and the bell, whistle and chuff mix.
- [ ] During the truck fight, watch Santa pass overhead before the crash. Check the five bucks face the way it flies, the
  harness, the red nose and its glow, and the sleigh bells.
- [ ] Say whether the results screen leaves time to see the train after the finish, and whether the train arrives too
  early or late at your speed.
- [ ] After an escape (let the clock run out), drive to the finish: there should be no train.
