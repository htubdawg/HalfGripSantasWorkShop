# Handoff log (archived)

`docs/HANDOFF.md` up to 0.0.108-dev (2026-12-16), kept as it was written. History only: the current handoff is
[HANDOFF.md](../HANDOFF.md). Branch names in it were right at the time; the owner names the work branch in the chat.

## Next session (2026-12-08, `gpt-branch-two`)

For notes-only and documentation-only changes, review the diff and skip compilation, per the owner. See [AGENTS.md](../../AGENTS.md).

The owner joined as guest and confirmed the barrels were visible, including the ammo barrel with blue bands. The first
report was a misunderstanding of “blue barrel.” Close the barrel color investigation. Guest ammo pickup remains a
gameplay check.

Next step is to add focused multiplayer logs for the truck's front-pass freeze and the Yeti's snow and ice effects,
including ice-barrel spills. Source review found a late-cue release gap for snow, slicks, bolts, and walls. The truck uses
a separate snapshot path. Both still need guest verification. See the [plan](../PLAN.md#multiplayer-playtest-follow-up)
and [two-human checklist](../TESTING.md#multiplayer-barrels-and-freeze). Compare guest and host logs if both are available.

0.0.108-dev handles front-pass freeze in both combat phases and compares the physical gap on a repeated loop.
An active guest cue can wait for driver eligibility. The Arctic reward tow uses the formation's start distance with a
shorter minimum cruise. Towed bodies interpolate and the guest eases tow clock corrections. The ammo barrel has a
gold cartridge stencil. See the [preview](../ammo-barrel-icon.jpg) and
[live checklist](../TESTING.md#truck-freeze-reindeer-tow-and-ammo-icon-00108-dev). Both 0.419 compiles and the boss simulator passed. Room protocol stays 39.

0.0.107-dev drops three ammo presents at the ¼ and ¾ marks of every lap in the final truck fight. Wave-specific
pickup IDs and host snapshots keep claims separate across laps. Both 0.419 compiles and the boss sim passed. Use
matching room builds (protocol 39). Next is the [live checklist](../TESTING.md#repeating-santa-drops-00107-dev).

0.0.106-dev uses free wheel speed for in-gear RPM and CVT ratio during reindeer tows. The final truck has 36 base HP,
up from 24. The sim verified its new durability and Santa's ¼, ½ and ¾ wave triggers and room state. Both 0.419 compiles
and the boss sim passed. Room protocol stays 38. Next is the [live checklist](../TESTING.md#tow-tachometer-and-final-truck-00106-dev).

0.0.105-dev pairs Village Streets barrel throws, fits the dashboard text to the stock board width, starts the combat
clock at 6:30 and credits results with actual damage before boss health gates and the truck's wreck. Both 0.419 compiles,
the boss sim, and routecheck passed. Use matching room builds (protocol 38). Next is the [live checklist](../TESTING.md#village-barrels-hud-and-results-00105-dev).

0.0.104-dev sets the escape clock to 6:15 of combat. The roof Yeti casts a blue orb and a burst of snow at half health and
is immune throughout the cast. The host confirms ammo detonations so guests can apply damage locally. The final truck ice
strip starts at 4.4 units across and grows to two-thirds of the road in 60 seconds. The visual ice and grip are clipped to the
same pavement triangles. Both 0.419 compiles, the boss sim, and routecheck passed. Reviewed the
[offline trail preview](../truck-ice-preview.jpg). Use matching room builds (protocol 37) for the
[live checklist](../TESTING.md#combat-timer-roof-barrier-and-ammo-blast-00104-dev).

0.0.103-dev makes the blue ammo barrel a drive-through pickup. It rolls along the road with the collider disabled. Players
and bots can collect it while it rolls, gun claims still work, and the timed blast still fires if it goes unclaimed. Offensive
barrels use normal physics. Room protocol stays 36. Both compiles and the boss simulation passed. Next is the
[live ammo barrel check](../TESTING.md#ammo-barrel-pickup-00103-dev).

0.0.102-dev restores normal bot–player vehicle contact and damage at the owner's request. Bots retain earlier braking
and wider avoidance. The deployable road wall shatters and slows cars. The potential solo campaign Finale is noted in
[PLAN.md](../PLAN.md#how-it-will-be-built), pending a true solo playthrough and recap check. Room protocol stays 36.
Both compiles and the boss simulation passed. Next is the [live ice wall and traffic check](../TESTING.md#ice-wall-and-friendly-traffic-00102-dev).

0.0.100-dev opens Frozen Lake into a waterfront. The land side uses joined lodges and shops. A low rail and curb with
lanterns and occasional timber piers frames the inner shore. Decorative ice sits off the racing surface. Both Half Grip
0.419 compiles, boss sim, and route check passed. Reviewed the [offline render](../frozen-lake-waterfront.jpg), which uses
approximate night lighting. Room protocol stays 36. Next is the [live check](testing-log.md#frozen-lake-waterfront-00100-dev).

0.0.99-dev builds both Village Streets and Frozen Lake as joined Christmas shop rows. Short walled and fenced courtyards
appear between selected shops. New procedural assets follow the clipped road boundary, with one smooth road-facing collision
mesh per zone. Both Half Grip 0.419 compiles, boss sim, and route check passed. Reviewed the [road-level render](../christmas-village-frontage.jpg),
which uses approximate night lighting. Room protocol stays 36. Next is the [live check](testing-log.md#christmas-village-frontage-0099-dev).

0.0.98-dev addresses a frame spike reported around the finale ice effects. The roof slab skips shadow casting, the roof rig
keeps the baked shot mesh when its pose settles, and AI roof-shot retries are spread across physics steps. Road ice blocks
are prebuilt and reused. The source log had no frame timings. The new verbose slow-frame line records which ice effects
are active when a frame takes at least 50 ms. Both 0.419 compiles, the boss sim and route check passed. Room protocol stays 36. See the
[live checklist](testing-log.md#roof-and-ice-wall-frame-pacing-0098-dev).

0.0.97-dev covers the six playtest items. The road-speed swipe uses one 50% roll per alongside encounter and works in the
opening Arctic fight. The front freeze has a braking grace period before it ramps up. Catch-up begins at half a loop. Allies
reload at roof phase and ice cover entry, aim from farther behind the roof edge, and check multiple posed targets. Village
roadside transitions between snowdrifts, fencing, parcels and shopfronts. The larger frost cloud uses eight unevenly spaced
shells. Both 0.419 compiles, boss sim and route check passed. Reviewed the two offline renders. Use matching room builds
(protocol 36). Next is the [live checklist](testing-log.md#six-playtest-fixes-0097-dev).

0.0.96-dev gives the cab a small countersteer away from the target before the trailer side swipe. The cab keeps advancing
and straightens as the fifth wheel directs the trailer toward the target. The host's attack cue plays the same steering
sequence on guests. Both Half Grip 0.419 compiles, boss sim and route check passed. Use matching builds (protocol 35) for the
[live checklist](testing-log.md#coordinated-truck-side-swipe-0096-dev) covering both sides, bends and room playback.

0.0.95-dev uses rounded snowdrifts and oversized baubles for Village Streets contact. The pack can drive past them at the
open junctions. Reindeer now collect healthy human drivers once the boss is more than three-quarters of its current loop
ahead on the unrolled route. Catch-up pickups start at the car's actual position and hand off behind the pack or the truck if
the pack is absent. The room receives a release distance that preserves the lap. The front-pass freeze still uses the running
route lead, including completed loops. Both Half Grip 0.419 compiles, the boss sim and the route check passed. Reviewed the
[offline preview](../village-snow-gardens.jpg). Use matching builds (protocol 34). Next is the
[solo and guest playtest](testing-log.md#village-decorations-and-catch-up-tows-0095-dev).

0.0.94-dev implements the [Village Streets and truck corrections](plan-history.md#playtest-corrections-for-village-streets-and-truck-attacks-2026-12-06).
The shopfront railing carries garlands and Christmas lights over the existing smooth road-facing collision surface.
The fifth wheel angles the trailer into the side swipe while the cab tracks forward. The host still picks one passing driver
at a time. Frost and braking run on that driver's machine until the trailer clears, with a 4.5 s limit. Vehicle impacts use
the normal collision bodies. Both 0.419 compiles, boss sim and route check passed. Reviewed the [offline railing preview](../village-shopfront-railing.jpg).
Use matching builds (protocol 33). Next is the
[solo and guest playtest](testing-log.md#village-streets-and-truck-attacks-0094-dev).

0.0.93-dev implements the [gift, wall and Reset follow-up](plan-history.md#playtest-follow-up-on-gifts-village-walls-and-reset-2026-12-06).
Each posed gift box and its brace can trigger the existing spill. Village Streets has masonry walls and Frozen Lake has ice
banks with smooth road-facing collision. The off-road scenery sits behind the walls. Reset reserves the full chassis footprint
against the physical tractor and trailer for every candidate, including the stock fallback. Room protocol is 32.
Both Half Grip 0.419 compiles, the boss sim and route check passed. The route check covered joined wall sections, open forks
and merges, and reset clearance around an angled trailer. The [offline wall preview](../village-course-walls.jpg) was inspected.
Next is the [live playtest](testing-log.md#gifts-village-walls-and-reset-0093-dev).

0.0.92-dev implements all five [playtest changes](plan-history.md#next-playtest-changes-2026-12-06). The final tow has its own message.
The outer blizzard sphere writes depth and the four inner shells remain translucent. The roof ice blocks incoming shots and
blasts across the slab. At half its own health the Yeti ducks behind it during gaps and rises to cast. The host deals each
empty Workshop seat to an armed Late Run Hardcore AI. AI range is 175 units, with accuracy declining from 100% at 80 units
to 35% at the limit. Both 0.419 compiles, the boss sim and route check passed. The rules and patch targets were checked against
compiled Multiplayer 1.1.1. Reviewed the
[roof cover](../roof-cover-preview.jpg) and [blizzard](../opaque-blizzard-preview.jpg) offline previews. Use matching room builds
(protocol 32). Next is the [live playtest](testing-log.md#workshop-playtest-follow-up-0092-dev), including grid and fight pacing.

0.0.91-dev uses five half-opaque, counter-rotating blizzard shells. The fog and wind-driven flakes still run during the
hit. Both Half Grip 0.419 compiles, the boss sim and the route check passed. Reviewed the
[offline comparison](../layered-blizzard-preview.jpg). The [live check](testing-log.md#layered-blizzard-0091-dev) is pending.
Room protocol is 31.

0.0.90-dev combines the old distance fog with the rotating shell and snowfall. The shell is 102 units across and the
fog obscures the road within 24–32 units. It is local to the affected client and restores the prior settings afterward.
Both 0.419 compiles, the boss sim and the route check passed. Reviewed the [offline comparison](../blizzard-fog-preview.jpg).
The [live check](testing-log.md#short-range-blizzard-fog-0090-dev) is pending. Room protocol is 31.

0.0.89-dev enlarges the local blizzard shell from 36 to 126 units across and adds rotating clouds with wind-driven snow.
Both 0.419 compiles, the boss sim and the route check passed. Reviewed the [offline animation](../blizzard-preview.gif).
The [live check](testing-log.md#rotating-blizzard-0089-dev) is pending. Room protocol is 31.

0.0.88-dev implements the seven 2026-12-06 playtest requests. The opaque snow cloud and frost-bolt shell exist only on the
affected driver's machine. Both ice puddles share their visual outline with the grip check. The barrel blast radii doubled,
heavy rolls use 1,100 mass units, and opening wall gains fell 25%. The host ranks cars for the brake-and-swipe. The overturned
truck remains on Frozen Lake, and the Arctic tow clears both parts of the rig. Both 0.419 compiles, the boss sim and the route
check passed. The [offline preview](../snow-and-ice-preview.jpg) uses the puddle mesh outline and approximates the snow texture.
The [live checks](testing-log.md#ice-attacks-truck-swipes-and-wreck-clearance-0088-dev) are pending. Use matching builds (protocol 31).

0.0.87-dev applies the owner's truck movement clarification. The truck follows its steering and speed through front rams,
side rams and brake checks. The game handles contacts with cars, rolling barrels and ice walls. Both 0.419 compiles, the boss
sim and the route check passed. Use matching builds in rooms (protocol 30). The
[live checks](testing-log.md#truck-movement-and-vehicle-contact-0087-dev) cover the grid and the maneuvers in solo and multiplayer.

0.0.86-dev covers cars picked up before Frozen Lake. Their final tow follows the Toy Works connector to the merge, then takes
the next Arctic exit. Both 0.419 compiles, the boss sim and the route check passed. The
[live check](testing-log.md#arctic-exit-from-toy-works-0086-dev) covers the merge, shared release and guest finish.

0.0.85-dev fixes the Arctic exit tow for cars the truck lapped on Frozen Lake. The tow plans from the car's actual pickup point
on the final copy of the loop, and multiplayer stand-ins resume tracking on the exit lap. Both Half Grip 0.419 compiles,
the boss sim and the route check passed. The
[live check](testing-log.md#arctic-exit-after-lapping-0085-dev) covers both the tow and the guest's finish.

0.0.84-dev smooths the reindeer pair's clearance movement and tilts the carried cars through phase flights. Local player
wheelspin and the cockpit speedometer follow a free-spin estimate during the tow. Both 0.419 compiles, the boss sim and route
check passed. The [live checks](testing-log.md#reindeer-flight-and-wheelspin-0084-dev) cover climbs, cockpit view, wheel response,
room playback and the release back to driving.

0.0.83-dev removes the brake check's special case from the general truck contact code. The maneuver slows the truck and the
game handles any collision. See the [live check](testing-log.md#gameplay-follow-up-0083-dev).

0.0.82-dev implements all eight [2026-12-06 playtest items](plan-history.md#pending-playtest-follow-up-2026-12-06).
The Arctic tow and release are slower, ice grip is lower, both results screens show assigned driver names, and the truck's
brake checks rely on contact while its rams push harder. The Workshop boarding sequence is shorter with a larger approach
lead. Santa's quarters and the wreck's starting velocity are shared with room followers. Use matching builds (protocol 29).
Both Half Grip 0.419 compiles, the boss sim and the route check passed. The next step is the
[in-game playthrough](testing-log.md#gameplay-follow-up-0083-dev) in solo and in a two-player room.

0.0.81-dev uses `[Truck] CruiseSpeed` as the straight-line combat ceiling, with advance braking and recovery based on the road
radius. The truck still uses its own speed during phase sprints, with a faster cornering profile and the same calculation in
the tow forecast. Both compiles, boss sim and route check passed. [In-game cornering](testing-log.md#truck-cornering-0081-dev) is pending.

0.0.80-dev sets the truck's normal cruise from `[Truck] CruiseSpeed`, default 158 on the stock speedometer or 87.8 game units/s.
The host reads it at chase setup. The truck no longer uses field car estimates, and the room no longer sends them. AI cornering
still uses local AI car stats. Both compiles, boss sim and route check passed. See the [configured cruise checklist](testing-log.md#configured-truck-cruise-0080-dev).
Use matching builds in rooms (protocol 28).

0.0.79-dev finishes the nine-item playtest pass with forward placement of the reindeer pair. The rendering clearance check
compares forward offsets and chooses a shared lift. North Pole's worst measured center angle fell from 49.9° to 20.8° with
140 ms car playback delay, and the Arctic exit proxy peaked at 26.6°. The samples cleared nearby cars through fly-off. Rapid
climbs are still possible on a tight crossing. Both compiles, boss sim and route check passed. Reviewed the
[cockpit comparison](../reindeer-tow-visibility.jpg). The [in-game checks](testing-log.md#reindeer-cockpit-visibility-0079-dev) are pending.

0.0.78-dev fills Half Grip 0.419's `ItemUnlockPopup` race summary for solo play and `LobbyScreen.RefreshResults` in rooms,
verified against HalfGripRefs and Multiplayer `47d3bab`. The old overlay is gone. The stock lap leaderboard supplies finish
times, the host supplies AI stats and the outcome, and a race-tagged results inbox takes late rows after the track closes.
Both compiles, boss sim and route check passed. Offline checks also verified the target methods and types in the game and compiled
Multiplayer assemblies, and exercised the six-driver solo table. [In-game checks](testing-log.md#native-results-0078-dev) are pending.
Rooms use protocol 27.

0.0.77-dev replaces the rear-plane gun test and the Yeti's spherical targets with the rendered trailer and posed Yeti meshes.
The stock gun keeps its terrain, vehicle, tire and destructible hit ordering. The test skips the broad trailer proxies only for a
rear shot against a Yeti phase. The offline route check reproduced a ray that used to stop 0.49 units before the visible liner
and covered the closed, ajar and open swing, frame and shorter reach. Both compiles, boss sim and route check passed.
The [in-game checks](testing-log.md#trailer-and-yeti-gun-hits-0077-dev) remain open.

The [latest playtest pass](plan-history.md#latest-playtest-follow-up-2026-12-05) in 0.0.76-dev changes barrel sizes and ammo blast
radius, builds taller eight-box gift piles, and enlarges both roof attacks. Both Half Grip 0.419 compiles, the boss sim and
route check passed. The gift spill snapshot now uses all eight bits of the existing clear mask (room protocol 26). Reviewed
the [offline renders](../larger-hazards.jpg) and checked the gifts' heights and landing footprints. The
[live checks](testing-log.md#larger-hazards-0076-dev) remain open.

Work began on the nine findings in 0.0.75-dev. Existing
damaging attacks are 10% stronger, the verbose combat pace line records the field estimate, selected target and actual speed,
and AI steer on the live route through the Arctic finish. Both Half Grip 0.419 compiles, the boss sim and route check passed.
The [live checks](testing-log.md#combat-tuning-and-arctic-exit-0075-dev) are pending.

In 0.0.74-dev, the mod's cockpit attack indicator column is gone by owner decision. Both Half Grip 0.419 compiles, the boss
sim and the route check passed. Check the cockpit, Yeti wind-ups, truck lamps and road warnings in the
[playtest](testing-log.md#attack-warnings-0074-dev).

In 0.0.73-dev, the train chuff, bell and whistle and the opening ice wall crack and fragment thuds use half their prior
source gains. Each reindeer pair shares its traffic clearance lift. Both Half Grip 0.419 compiles, the boss sim and the route
check passed. The tight North Pole route check covers both bucks through departure, including 140 ms of stand-in playback
delay. The [live checks](testing-log.md#ending-audio-and-paired-reindeer-0073-dev) are pending.

Continue the [playtest follow-up](plan-history.md#ending-audio-and-tow-playtest-follow-up-0072-dev). The final tow still needs to
follow each player's remaining lap from their pickup point and release before the Arctic exit fork. The pair's clearance
correction can still make a sharp climb, and the car's alignment through a climb and descent needs work. In Half Grip 0.419,
`CarControllerNew.UpdateWheelSpin` derives visual spin from rolling speed and tire force. `SpeedDashboard.Update` reads
the chassis's forward speed. A tow keeps the car body kinematic, so player-driven wheelspin and a matching dashboard
reading need a separate check of how to represent airborne driven-wheel speed.

In 0.0.72-dev, phase-tow reindeer now clear the displayed local and remote cars.
Each buck anticipates nearby chassis and adjusts its height while the car follows its synchronized path. Both Half Grip 0.419
compiles, the boss sim and the route check passed. The route check reproduced the tight North Pole overlap and tested the
adjusted poses through fly-off, both with and without simulated stand-in lag. The largest immediate correction in that
proxy run was 5.28 game units in one step. Check that climb visually in the [live checklist](testing-log.md#reindeer-clearance-0072-dev)
in a solo run and a room on matching builds.

In 0.0.71-dev at the North Pole, tailgate drops count toward the two-hazard
limit before an ammo drop. The boss sim reproduced 65 seconds without ammo before the fix and recorded a longest interval
of 10.0 s at close range afterward. Both Half Grip 0.419 compiles, the boss sim and route check passed.
The [in-game check](testing-log.md#north-pole-ammo-cadence-0071-dev) is pending.

In 0.0.70-dev the [playtest follow-up](plan-history.md#transition-and-co-op-playtest-follow-up-2026-12-05)
now gives human drivers priority on ammo barrels, reserves any spare barrel for one low-ammo ally, checks room drivers when
allies change lanes and restores the original ammo blue. Both Half Grip 0.419 compiles, the boss sim and route check passed.
The [material preview](../restored-ammo-blue.jpg) was inspected. [In-game checks](testing-log.md#ally-spacing-and-ammo-barrels-0070-dev)
remain pending.

In 0.0.69-dev, phase flights start at the car's position and along its current
motion. Each path slows its turning portion and eases into the crossing speed needed for the common arrival. The host's
pickup plan lets each machine check crossing clearance, and the descent and handoff wait for room behind the physical
trailer. Use matching builds in rooms (protocol 25). Both mod compiles, the boss sim and the route check passed.
[Live checks](testing-log.md#phase-tow-direction-and-clearance-0069-dev) are pending.

In 0.0.66-dev, the tandem probes reach through the allowed roll, pitch and pin
stretch, and the grounded trailer damps and recenters pitch and roll. Both mod compiles, the boss sim and route check passed.
The complete physics response is still pending in [TESTING.md](testing-log.md#trailer-suspension-recovery-0066-dev).

In 0.0.65-dev, the win ending gives the local driver three low Santa passes, then the
sleigh joins the train before it stops. Both mod compiles, the boss sim and the route check passed. See
[TESTING.md](testing-log.md#santas-arctic-flyovers-0065-dev) for the live sequence.

In 0.0.64-dev, ice barrel bands, wind-up and warnings are sky blue, with deeper blue
for ammo. Oversized roadside piles tilt toward the road and have a wider, brighter brace. Inspected the
[barrel render](../barrel-colours.jpg) and [gift render](../gift-ramps.jpg). Both mod compiles, boss sim and route check passed.
See [TESTING.md](testing-log.md#barrel-colors-and-roadside-presents-0064-dev) for the live checks.

In 0.0.63-dev, AI drive and brake using the live route's bends, recover toward the
center and ignore off-road cars for spacing. In P5 they close up, spread out and try clear shots at the roof Yeti's head and
chest. Both mod compiles, boss sim and route check passed. No live run has located the remaining trouble spots or measured
shot frequency. See [the AI loop and roof-shot checks](testing-log.md#ai-loop-driving-and-roof-shots-0063-dev).

In 0.0.62-dev, the host predicts which driver will be alongside the rig when a side
ram reaches them. The truck warns, sweeps toward that lane and holds through the strike. P6 also alternates left and right about
every five seconds with no close target required. Both mod compiles, the boss sim and the route check passed. The sim covered
candidate rejection, sweep timing, alternating directions and cue playback. Use matching room builds (protocol 22). See the
[side-ram and swerve live checks](testing-log.md#side-rams-and-p6-swerves-0062-dev).

In 0.0.61-dev, brake checks in P3, P5 and P6 look for a human close behind the
articulated trailer. The host projects that driver's closing gap to the end of the 0.65 s warning, sends the selected peer
with the cue and sets the braking window. Both mod compiles, the boss sim and the route check passed. In-game verification
is pending in [TESTING.md](testing-log.md#targeted-brake-checks-0061-dev). Use matching room builds (protocol 21).

In 0.0.60-dev, red explosive and ice barrels use the first contact or fuse expiry.
In rooms the host settles the current holder's first report once and publishes the position (protocol 20). The host uses its playback
position if the remote holder is silent for 0.6 s after the fuse. Both mod compiles, the boss sim and the route check passed.
The sim exercised a contact claim, a fuse settlement, and duplicate and stale reports. The route check still has its existing
unused-variable warning. Solo and room [live checks](testing-log.md#timed-offensive-barrels-0060-dev) are pending.

In 0.0.59-dev, P5 ice walls use the host's wall position for the blocks and every
warning outline. Frost breath starts earlier, the bolt flies for 0.65 s with its lane marked, and the driver can dodge until impact.
The escape clock now gives seven minutes of fighting. Both Half Grip 0.419 mod compiles, the boss sim and the route check passed.
The sim checks the clock at six and seven minutes and verifies that room messages preserve the host's wall position.
The route check still has an unused-variable warning. In-game verification is pending in
[TESTING.md](testing-log.md#roof-yeti-ice-attacks-and-escape-timer-0059-dev). Use matching builds in rooms (protocol 19).

In 0.0.58-dev, the Arctic tow spends 4.0 s in flight before the 0.9 s landing at 38 units/s. The host schedules the common handoff.
Both Half Grip 0.419 mod compiles, the boss sim
and the route check passed. The train and opening ice wall use 80% of their previous gains since 0.0.57-dev.
The cockpit mix and tow still need their [live checks](testing-log.md#pending-playtest-changes).

In 0.0.56-dev, the phase-tow reindeer now face the horizontal direction of
their slot's flight path. The route check sweeps all six slots across the three outdoor transfers and checks spacing and facing.
Both mod compiles and the boss sim passed. Live checks in Half Grip 0.419 are pending for the
[reindeer facing](testing-log.md#phase-tow-facing-0056-dev) and rear trailer wheels.

In 0.0.55-dev, the owner wanted the trailer's rear wheels kept on the road
after seeing the trailer swing across Arctic Glacier during combat. The tandem is placed on the same road as the cab at
the modeled wheelbase. An invisible fifth-wheel anchor enforces that heading on the physical trailer while the
suspension keeps its pitch and roll. The sprint and followers use the same road geometry. Both mod compiles, boss sim
and route check passed. The geometry check covered both rear tire edges on every loop and connector, including left and
right lane offsets. The [rear wheel checklist](testing-log.md#rear-trailer-wheels-on-the-road-0055-dev) still needs to be run in
Half Grip 0.419.

1. **Loaded trailer implemented.** The Half Grip 0.419 Tokyo dump has the player and all five AI at mass 1,000. The old trailer
   was 12. It now scales to about 19,286 with that player mass, and uses Open World's explicit loaded-van inertia and tandem load
   model. Both compiles, the boss sim and the route check passed. Run the
   [loaded trailer checks](testing-log.md#loaded-trailer-0043-dev) in the next full playthrough.
2. **Pack tow implemented.** `TowRules.TransferPose` blends incoming momentum into the low, two-wide formation. The last
   0.9 seconds run at 44 units/s before a 50 units/s release. The truck shows blue exhaust while its short speed boost fades.
   Both compiles, the boss sim and the route check passed. The [tow checklist](testing-log.md#pack-tow-and-nitro-0044-dev) covers the
   live driving handoff, clearance and follower playback.
3. **Sleigh trail and roof Yeti defeat implemented.** `SleighRig` uses the shipped `runner-spark.png` in world-space emitters
   and accepted gun hits use the Open World red puff. The roof Yeti falls and loses his hit target at P5 completion.
   See the [playtest checklist](testing-log.md#sleigh-trail-and-roof-yeti-0045-dev).
4. **Final truck fight implemented.** `BossBrain` keeps the fight on Frozen Lake with the bay sealed and a separate truck bar.
   `TruckFinaleScene` flies Santa over the road with three waves of ammo gifts and draws the wheel-width ice using host samples.
   Room version 13 coordinates gift collection, gun and wheel claims, and the new target. At zero HP the truck slides to a stop
   and explodes once, then a timed Arctic tow leads to the train and results. The boss sim covers the phase sequence, the new
   snapshot payload and the escape path. See the [offline gift render](../resupply-preview.png) and the
   [full-build checklist](testing-log.md#final-truck-fight-0046-dev).

Next is a full Half Grip 0.419 playthrough on HalfGripTools 1.0.6, solo and in a two-human room on matching builds. Include the
gift ramp checks. Gun shot credit now waits for the host in a room. Wheel and rear ram credit and dodge attribution remain part
of the earlier results audit.

## Playable baseline (2026-12-05, 0.0.42-dev)

- Roadside gift ramps are built. The bright brace releases three solid gifts onto one side of the road. Truck contact clears
  individual pieces and slows the rig briefly in combat. The rest expire within 15 seconds of the shot. Room version 10 shares
  the host's trigger time and cleared pieces. The rigidbodies run locally on each client, so their poses can diverge after contact.
  Both compiles, the boss sim and route check passed. The [offline preview](../gift-ramps.jpg) was reviewed.
- Keep the [gift ramp checks](testing-log.md#gift-ramps-0042-dev) in the full fight and two-human room. The bay Yeti swipe and
  turn-responsive roof poses remain optional.

- In combat, gaining alongside the rig can trigger a warned cutoff toward the passing lane. The host picks the side and sends the
  timing. The crossing cab and articulated trailer can shove cars out of that lane, with a five-second cooldown between cutoffs.
  Both compiles, the boss sim and route check passed. Use 0.0.41-dev on both machines (room version 9). Check the contact and dodge
  windows, the hitch on a bend and room playback using [TESTING.md](testing-log.md#truck-cutoff-0041-dev).

- The trailer now rides a physical fifth wheel behind the scripted tractor, with raycast tandem grip and correction for kingpin
  stretch. The hitch moved back 0.8 m and allows ±75° yaw, ±2° roll and ±0.5° pitch. The geometry sweep found at least 0.39 game
  units at the upper cab and 0.12 under the hall in the sampled poses before allowing for pin stretch. Host angles drive room
  followers' solid trailers (room version 8). Both compiles, boss sim and route check passed. The route checker still has its
  existing unused-variable warning. Check live handling, collisions and room playback using [TESTING.md](testing-log.md#physical-trailer-hitch-0040-dev).

- Combat wheel rams are built. The truck's outer wheels have dedicated contact surfaces. A clean bumper hit works with the doors
  shut, and plows and spikes add damage. The axle bonus grows to 15% toward the cab. Followers show `WHEEL RAM` immediately and
  send a zone-tagged claim for the host to settle. Both clients need this build (room version 7). Both compiles, boss sim and route
  check passed. Unity contact, damage feel and online play still need the [in-game checks](testing-log.md#combat-wheel-rams-0039-dev).

- Green ice barrels and two-lane red blasts are built. The spill mesh and grip use the same irregular outline. Grip inside is 24%,
  with four seconds of life. The holder sends the spill position to the room. Red barrels aimed down the middle land between
  lanes to leave a way out. Both compiles, boss sim and route check passed, and the [plan view](../ice-barrel-preview.png) was checked.
  Both players should use 0.0.38-dev because the message version changed.

- Reindeer now tow the whole pack after each combat clear. Each car travels from its own position to its slot at the next start,
  with one host-scheduled release for players and AI. The Arctic exit gets a tow after victory. Drivers still play the Workshop
  interior and trigger the finale as they emerge. Both compiles, boss sim and route check passed. The [playtest](testing-log.md#phase-tows-0037-dev)
  covers motion, release and the two-human room.

- The two-Yeti fight now starts at the Workshop interior exit (once the roof Yeti is aboard). The roof remains exposed during truck
  rams and the bay door starts closing on each barrel drop. Both compiles, the boss sim and route check passed. In-game checks are
  in TESTING.md.
- The owner confirmed that tire rams score during active combat and reindeer handle transfers. The current build already follows
  this rule. The boss sim checks that a ram stops at the health gate and further ram hits cannot score during the tow.
- The owner confirmed ordinary bumper hits count, with stronger plow/spike hits, and trailer physics runs throughout the race.
- `TruckHitch.cs` adapts Open World's [`TruckBody.cs` at `008ce305`](https://github.com/htubdawg/HalfGripOpenWorld/blob/008ce305da0c8991e85a5bee0bd0cc6b51bfc48e/OpenWorld/src/TruckBody.cs)
  to the flat course and kinematic tractor. Watch the tight Toy Works clearance and hard side contacts when the owner drives it.
- The earlier rear-frame plow/spike hit still damages the exposed bay Yeti, with `RAM HIT` feedback during combat.
- Results audit at `eaa81df`, queued behind the gameplay priorities: a follower credits its hit claim before the host accepts it;
  the dodge check uses proximity to the target distance rather than the target's identity, so a nearby driver can be credited.
  The mod compiled against Half Grip 0.419 and HalfGripTools 1.0.6 with zero warnings and errors. Boss sim and route checks passed
  (one unused-variable warning in the route checker). Results scoring and the card still need in-game verification.

## Previous development build (`claude-branch-one` at `eaa81df`)

- Owner's list, "do all of these immediately", in order: RPG rockets (done), tailgating attacks (done), smooth truck (done), room ram
  cue (done, CLAUDE.md Status "Room ram cue"), two Yetis with the roof Yeti's ice magic (done, Status "Two Yetis"; the owner's rule:
  the bay Yeti hides, can't be hurt and cracks the doors for fewer barrels),
  the Workshop building rework (done, Status "Workshop hall rework", [sheet](../workshop-hall.jpg)), per-car results (done, Status
  "Per-car results", [mock](../results-card.png)). **The whole list is built.** Next: the owner's playtest of 0.0.36-dev (checklist in
  TESTING.md "Owner's list (0.0.36-dev)"); no new feature work without the owner.
- Unseen: the roof Yeti, frost bolt and ice wall weren't rendered (no Blender; plain boxes for the ice). Look at them in the first
  playtest.
- Owner on barrels: the fuse is too long and the bots drive right through them. Built (CLAUDE.md Status "Barrels act on touch, AI take
  ammo"): contact sets every barrel off for any car, explosive fuse 1 s, AI pick an ammo collector during the wind-up.

## Earlier (0.0.35-dev)

- **0.0.35-dev, threat targeting** (owner: continue the plan): the PLAN's threat rule for whom each attack aims at, built in `Threat.cs`
  (pure) and `BossChase.StartAttack` (candidates: local driver, then stand-ins in reach; `Human.Peer` from `RemoteCar.PeerId` via
  `PeerOf`; `ApplyHit(damage, who)` records accepted human hits: `LocalHuman` for this machine's shots and rams, `from` for claims,
  `NoHuman` for the AI). Solo is unchanged. Checked: both compiles (stand-in, real HalfGripTools 1.0.6), `tools/bosssim`
  (`CheckThreat`), `tools/routecheck`. Not run in game. One line in [TESTING.md](testing-log.md#two-human-room-0024-dev-bossroom).
- Unbuilt plan items left that don't wait on the owner: per-car results (damage, dodges, respawns, a medal: the stock results screen
  would need patching, unseen in the cloud) and the RPG mod's explosives on the Yeti (needs the RPG mod's source: ask the owner for it
  before starting). Waiting on the owner's go-ahead as before: tailgating attacks, smooth truck motion, the two-Yeti pickup (needs
  Blender), the Workshop building rework, the room ram cue.
- Next step: the owner's two-human run of 0.0.34/0.0.35-dev.

## Earlier (0.0.34-dev)

- **0.0.34-dev, barrel taken on contact** (owner: the copy must collide, "the parked cars have collision detectors"): Open World's whole
  pattern now. `BossRoom.BarrelHold` (holder, takes, first-come `Settle`), `Msg.Take`/`Msg.Holder`, `ChaseBarrel` `Room`/`Holding`/
  `SyncHolding`/`FromRemote`/`ToRemote`/`AboutToTouch`/`TakeHere`/`SettleTake`/`SetHolder`, `BossChase.TakeBarrelIfTouching`, `SendBarrel`
  from the holder, `BarrelRules.Sweeps` (copied). Checked: both compiles, `tools/bosssim` (take race, sweeps, playback), `tools/routecheck`.
- Next step: the owner's two-human run of 0.0.34-dev.

## Earlier (0.0.33-dev)

- **0.0.33-dev, room barrels the Open World way** (owner: "we literally have this problem solved in the open world"): the host holds the
  barrel's body and sends it 15 a second (`BossRoom.Msg.Barrel`); followers play it back (`BodyPlayback`, copied from Open World's
  `TrafficRoom.Playback`) as a kinematic copy with no collider (`ChaseBarrel.Echo`, `TakeState`, `PlayBack`; host side `BodyState`,
  `BossChase.SendBarrel`). The 0.0.32 stand-in ghosting on barrels is gone. Checked: both compiles, `tools/bosssim` (new `CheckBarrelPlayback`),
  `tools/routecheck` (both csproj files now compile `BodyPlayback.cs`). Not run in game, no two-human room yet. Rule for next time
  (CLAUDE.md Game facts): look for Open World's room pattern before inventing one.
- Next step: the owner's run of 0.0.33-dev (two humans for the barrels).

## Earlier (0.0.32-dev)

- **0.0.32-dev, the owner's six-point report** (respawns, barrels in rooms, slippery roads, fetch a straggler, start ram, glassy ice):
  built (CLAUDE.md Status "Owner report" for the causes, "Respawns, barrels, grip, start, ice sound" for the fixes). New
  `RoomWrecks.cs`; `WorkshopRescue` (room rules, `CatchUp`, `PackTail`, `Hook`), `TowRules.PackTail`/`NeedsCatchUp`/`CatchUpGap`,
  `BossTruck.Contact`/`SettleGhosts`, `BossChase.LetCarsGo`/`HumansNearby`/`CurrentStandIns`, `ChaseBarrel.StandIns`,
  `WorkshopAllies.CollectAmmo(humans)`, `Track.RoadGrip`, `tools/arctic/effects.py` (`lowpass`, `grain`, new `ice_crack`/`ice_thud`).
  Checked: both compiles, `tools/bosssim`, `tools/routecheck`, the [sound plot](../ice-wall-sounds.png) (plotted with matplotlib from
  the WAVs; the script isn't kept, it is a few lines of `specgram`/`rfft`). Checklist in
  [TESTING.md](testing-log.md#respawns-barrels-grip-start-ice-sound-0032-dev). Not run in game.
- Watch for: whether 1.2 road grip is too much or too little (one constant, `Track.RoadGrip`; the truck pace follows it); the host's
  AI wrecked in a room now follow the room's wreck rule (with "spectate" they stay out); a ghosted car passing visibly through the
  truck at the launch; a fetch while the pack itself is slow (tow at least 55 units/s); the room patch failing if the Multiplayer
  mod renames `RaceSync.WatchWreck` (a warning in the log, and its own respawn takes over).
- Next step: the owner's run of 0.0.32-dev. Waiting on the owner's go-ahead as before: tailgating attacks, smooth truck motion, the
  two-Yeti pickup (needs Blender), the Workshop building rework, the room ram cue.

## Earlier (0.0.31-dev)

- **0.0.31-dev, North Pole Crossing redrawn** (owner: "exactly what I don't want, it's just a basic circle"): built (CLAUDE.md Status
  "North Pole Crossing redrawn"). Only `CourseLayout.PoleCorners` (and the merge lookup) changed; dressing, lamps and gift stacks
  follow the new road by themselves. Checked: stand-in compile (0/0), `tools/routecheck`, `tools/bosssim` (transfer deadline 80 s),
  layout and dressing renders ([layout](../chase-layout.png), [sheet](../pole-crossing.jpg) from `tools/dressing/views-pole.json`, rendered
  with the lamp file as in the street-lamp command). Checklist in
  [TESTING.md](testing-log.md#north-pole-crossing-redrawn-0031-dev). If the owner wants more, the other loops may get the same
  complaint: the Arctic Glacier is mostly one direction of turn too.

- **0.0.30-dev, ice wall sounds** (owner: continue the plan, stay on `claude-branch-one`): built (CLAUDE.md Status "Ice wall
  sounds"). `tools/arctic/effects.py` (`ice_crack`, `ice_thud`, `fade_ends`) writes `SantasWorkshop/arctic/ice-crack.wav` and
  `ice-thud.wav`; `ArcticStart.BuildSounds` plays the crack at the break and each fragment's thud at `IceWallPlan.LandTime`.
  Checked: stand-in compile (0/0), `tools/routecheck` (thud timing against the sampled flight), `tools/bosssim`, the
  [waveform plot](../ice-wall-sounds.png). Not listened to; not run in game. Checklist line in [TESTING.md](testing-log.md#ice-wall-sounds-0030-dev).
- The plan's house lights need nothing more: the Village kit's facades and cottages already have eaves bulbs (`tools/village/build.py`
  `bulbs`). The plan's own sky and weather copy is not needed while the owner is happy with Mountain Night's snowy night profile
  (`MountainSnowyNightProfile`); don't start it unasked.
- **0.0.29-dev, street lamps** and **0.0.28-dev, Workshop boarding and physics barrels**: unchanged, still awaiting the owner's run
  ([lamps](testing-log.md#street-lamps-0029-dev), [boarding](testing-log.md#workshop-boarding-physics-barrels-0028-dev)).
- Next step: the owner's run of 0.0.28–0.0.30. Every plan item that doesn't wait on the owner is now built. Waiting on the owner's
  go-ahead: tailgating attacks, smooth truck motion, the two-Yeti pickup (needs Blender), the Workshop building rework, the room
  ram cue (after a two-human room test, or sooner if asked), and a two-human room test itself.

## Earlier (0.0.27-dev)

- **0.0.27-dev, truck never waits** (owner's answer to "why is the truck still waiting"): built (CLAUDE.md Status "Truck never
  waits"). `BossBrain`: `Cruise()`, `DriveOn`, `WantsExit` only until the next loop, finale flee at 165; no gap control, no median.
  Checked: stand-in compile, `tools/bosssim` (gap checks rewritten for the new rule), `tools/routecheck`. Three lines in
  [TESTING.md](testing-log.md#truck-never-waits-0027-dev). Not run in game. Watch for: run length (sim 325–446 s), a pack a lap behind
  after a long wreck (it drives the laps the truck committed), the truck physically behind slow cars on a loop when it laps first.
- Next step: the owner's run of 0.0.27-dev. Else resume, paused for this: Open World's decorated street lamps (`StreetLampMesh` at `gpt-christmas-branch` `e3abf22`) along the Pole and
  Village loops' kerbs, a new `Scenery.StreetLamp` placed after the rows with a small pad, batched meshes with glowing bulbs, capsule
  colliders. Nothing written yet.

- **0.0.26-dev, room fixes (owner: "continue plan"):** built (CLAUDE.md Status "Room fixes"). `BossChase`: `localDone`/`carriedOn`,
  `OthersRacing`, `EndRoomFight` and the `Outcome` patch keep the host's chase running past the host's own finish while another player
  still drives; `BossBrain.Follow`/`FollowTick` carry the truck's acceleration between states. Checked with both compiles (stand-in
  and real HalfGripTools 1.0.6), `tools/bosssim` (room replay 7.0 units, 0.47 a step) and `tools/routecheck`. Two new lines in
  [TESTING.md](testing-log.md#two-human-room-0024-dev-bossroom). Not run in game.
- Room gaps left: the host's front-ram swerve isn't sent (followers see the host's truck go straight during a ram) and a follower's
  front pass gets no ram. Both need the ram to become a cue from the host aimed at a chosen player; do it after the first real room
  test unless the owner asks sooner.
- Next step: the owner's report (solo on 0.0.25/0.0.26: truck pace; or a two-human room). Fight tuning (tailgating attacks, smooth truck
  motion, the two-Yeti pickup) waits on the owner's go-ahead, as before.

- **0.0.25-dev, truck pace (owner: "fix the truck speed immediately"):** built (CLAUDE.md Status "Truck pace"). `TruckPace.cs`
  (pure) + `BossChase` "the truck's pace" section (reads each car's stats; followers send theirs as `BossRoom.Msg.Car`).
  Checked with both compiles, `tools/bosssim` (new `CheckTruckPace`) and `tools/routecheck`. Not run in game. Ask the owner whether
  the truck now feels right; if it's still slow or too fast in bends, scale `TruckPace` (Margin 0.9, CornerBraking 40, the 22-unit
  line room) from their report and the verbose log's `Workshop pace:` lines.
- Still unbuilt from the 2026-12-05 answers: tailgating attacks, smooth truck motion (per-frame pose), the two-Yeti pickup (needs
  Blender: ask how).

- **0.0.24-dev, `BossRoom` (priority 2 below), built:** a room's other machines now follow the host's fight instead of having none
  (CLAUDE.md Status "BossRoom"). `BossRoom.cs` is the pure message layer (state, attack cue, hit, prop, ammo, Hello; inbox held
  across the network thread like Open World's `DeerRoom`); `BossChase` has a Solo/Host/Follower role; `BossBrain.Capture`,
  `Follow`, `BeginAttack`, `FollowTick` and `LoopCourse.Decide`/`Decisions` carry the host's state to a follower. Checked: both
  compiles (stand-in, and the real HalfGripTools 1.0.6 built from `v1.0.6` in a scratch clone), `tools/bosssim` with the new room
  replay, `tools/routecheck`. Nothing run in game, no two-human room ever tried.
- **Waiting on the owner:** a two-human room for the [checklist](testing-log.md#two-human-room-0024-dev-bossroom) (ask who the second
  player can be, plan priority 3), and their solo run of 0.0.23-dev/0.0.24-dev (solo should behave exactly as 0.0.23-dev).
- **Known gaps to fix after the room test:** the follower's truck coasts on its last state if the host finishes or leaves first;
  the host's front-ram swerve isn't sent; a follower's front pass gets frost and brakes but no ram; the follower's truck lags up to
  ~9 units during the host's hard braking (states carry speed, not acceleration).
- Next step: the owner's room or solo report; else, if the owner gives the go-ahead, the fight-tuning notes below.

- **Owner feedback, fight tuning** (CLAUDE.md Status, "Owner feedback 2026-12-05"): tailgating is safe, the truck is jittery and
  slow, and a second Yeti should board from the Workshop onto the trailer roof with ice magic. Causes and the owner's answers
  (close-range attacks, truck about 10% under the slowest car's track pace, frost bolts and ice walls from the roof Yeti) are
  recorded in Status. **Notes only: the owner said not to build any of it yet.** Wait for the owner's go-ahead.

- **0.0.23-dev:** the owner's run of 0.0.22-dev ended with the Yeti driving off in the last phase: the 300 s escape clock ran out at
  six-car 4.0× health. Owner's fix, built: the clock counts only combat (`BossBrain.CombatTime`); the board counter pauses between
  zones. Checked with both compiles, `tools/bosssim` (new six-car run) and `tools/routecheck`. Next: the owner's run of 0.0.23-dev
  (does the fight reach and clear the Frozen Lake, total run length).

- 0.0.22-dev adds the Arctic start: the ice wall across the staging road behind the grid hides the parked truck and bursts when
  its bumper reaches it at green (0.11 s), and the aurora ribbon hangs over the Arctic start and again over the Frozen Lake and
  exit (CLAUDE.md Status "Arctic start", [sheet](../arctic-start.jpg)). `ArcticStart` (scene) and `IceWallPlan` (pure placement and
  fragment flight). Cosmetic, per machine. Wall and aurora fail independently, log once and leave the scene without them.
- 0.0.21-dev: Arctic finale (train and sleigh). 0.0.20-dev: set dressing. 0.0.19-dev: loop per zone. 0.0.18-dev: fuse, first-car
  resume, field health scale.
- Checked: both 0.419 compiles (stand-in), `tools/routecheck` (now with ice-wall checks: placement, break delay, debris rest
  behind the back row, clear path at 0.5 s, nothing showing at removal, dressing clearance) and `tools/bosssim`. The start preview:
  `dotnet run --project tools/routecheck -c Release -- legs.csv placements.json finale.json start.json`, then
  `node tools/dressing/render.mjs <three> legs.csv placements.json tools/dressing/views-start.json <out> - start.json`.
  Nothing run in game.
- Waiting on the owner: a solo run of 0.0.22-dev against the [full-fight checklist](../TESTING.md#full-fight-playthrough), the
  [dressing checks](testing-log.md#village-dressing-checks-after-placement) and the [Arctic and finale checks](testing-log.md#arctic-and-finale-checks-after-placement).
  Likely findings: the six-car fight at 4.0× hitting the five-minute clock, AI corner speed in the Village and Lake hairpin, frame
  rate with the dressing, the results screen cutting the finale short, train sound levels, fog over the aurora.
- Not done: an ice-crack sound for the wall (no asset); the hall interior and Workshop building beyond GPT's exterior (ask the owner
  whether the new exterior fixes "horrible" before reworking); Open World's Christmas lamps.
- Next step: fixes from the owner's run; else `BossRoom` (priority 2 below). Every cosmetic item of the plan's Arctic is now placed.

## Where things stand (2026-12-03)

- The owner wants ongoing track work pushed to `gpt-branch-one`. Pull requests are on hold until the owner requests one.
- Milestone 1 is implemented. `SantasWorkshop` is registered as track 29 and built in Stadium. The test loop is 3,125 game units
  (about 0.95 km), with stock AI, one lap, and Mountain Night weather and music. Turn on `[Map] TestMode` to try it in a solo run.
  The map is also listed for Multiplayer selection. Six-slot fill in a room is still governed by the Multiplayer mod's room settings.
- The owner confirmed the original course loaded and reported that its length put the finish out of reach for a quick test.
  The owner tested the 0.95 km loop in-game and reported that it looked good. The full Christmas route keeps the 3–5 minute design target.
- Compiled with `tools/check.sh` against the Half Grip 0.419 references and both HalfGripTools 1.0.6 and the stand-in, with zero
  errors and warnings. An offline check sampled the route with the game's Catmull–Rom method, tested the baked lanes and mesh
  winding, and ran the game's lap counter from all six slots. The [mesh and grid preview](../test-course.png) was rendered and
  inspected. See [TESTING.md](../TESTING.md) for the owner’s feedback and the detailed checklist. No release.

- The owner approved the Yeti silhouette and asked for more coat variation so Half Grip's pixelization would preserve its form.
  The same 7,000-triangle sculpt now has a painted 512×512 atlas and nearest-neighbour sampling. The updated Blender source, GLB
  and standalone PNG are in [tools/yeti](../../tools/yeti). The [preview](../yeti-preview.jpg) includes four views and a side-by-side
  Blender comparison at 64 and 32 pixels tall. The body UVs were repacked to remove overlaps in the provisional unwrap.
  The coat has yet to be seen under the game's pixelization pass.

- The [trailer rear assembly](../../tools/trailer) is modeled using Open World's 53-foot dry van dimensions. It has a fixed rear
  frame, a shallow blackout liner, a treaded platform and two separately hinged doors with modeled interior bracing. The GLB
  starts shut and includes one opening clip. The `Yeti stand` marker sets the boss 1.0 m in from the rear. The current sculpt
  fits in the neutral pose with about 12 cm of headroom. The [Blender preview](../trailer-preview.jpg) shows the same model open
  with the Yeti, open with the bay exposed, and closed. The GLB was inspected and reimported to check its animation. The mod
  still compiles against Half Grip 0.419 and HalfGripTools 1.0.6 with zero warnings and errors.

- `BossTruckPreview` places a stationary tractor trailer on the right shoulder of the Workshop course near the grid. It uses
  Open World's truck shell and WARP livery with the flat rear face clipped away, the rear assembly in its place, and the neutral
  Yeti standing in the bay. The preview is scenery-only. The owner launches from the multiplayer map picker, so it follows the Workshop scene build in
  both multiplayer and solo. Each client runs the cosmetic door loop locally. `tools/trailer/export_cs.py` regenerates the
  packaged mesh data. The change compiles against Half Grip 0.419 and HalfGripTools 1.0.6. See the [test checklist](../TESTING.md).

- The owner approved the multiplayer preview and asked for a one-door reveal. The left leaf now cycles every 14 seconds while the
  right leaf stays shut. The preview uses a baked lean which shifts the Yeti's face 40 cm toward the opening and leaves his feet
  planted. The position fits inside the bay and clears the doors. The model was rendered and the mod compiled. See the
  [preview](../trailer-preview.jpg). The owner floated choosing a side from the upcoming turn once the truck is moving.

- The painted Yeti now has a 16-bone rig and two P1 animation clips, `Overhand throw` and `Underhand roll`, in
  [YetiRig.blend and YetiRig.glb](../../tools/yeti). The clips share a guarded pose, use the left trailer opening, and mark release
  at 1.000 s and 0.958 s respectively. Both cleared the trailer offline at 96 samples per second with a 15 mm margin and planted
  feet. The exported GLB passed the same check after reimport. The [wind-ups and releases](../yeti-throws-preview.jpg) were rendered
  and reviewed. The parked preview still uses its baked pose. The mod compiled against Half Grip 0.419 and HalfGripTools 1.0.6
  with zero warnings and errors. Nothing from this step was run in the game.

## Short P1 chase build (2026-12-03)

The P1 playtest is version 0.0.2 in the
[checked mod folder](https://github.com/htubdawg/HalfGripSantasWorkShop/tree/0a97d31609e961ed570f39653cff3a504114089a/SantasWorkshop)
on `gpt-branch-one`. For each new playtest, update the mod and README version and link the checked commit.

- The 0.95 km loop now runs the short chase in solo or a room with one human. The moving truck follows the sampled road,
  adjusts its gap to the pack and swings its trailer around corners. Stock AI still drive the loop while their shots at the
  player are suppressed for this test.
- The left door opens once the chase starts. The rig alternates overhand throws and underhand rolls, with lane warnings and
  barrel impacts on the local player. Gun hits require a clear sightline through the open rear. The standings board shows
  Arctic Start and health. At zero health the truck becomes immune, shuts the door and sprints. At 65 seconds or the exit
  approach with health left, the Yeti escapes. Finish the lap for the custom outcome and the game's normal results.
- Offline checks covered the Half Grip 0.419 build with HalfGripTools 1.0.6 and the stand-in, the boss simulation, the exported
  rig and sampled barrel clearance. The [barrel](../p1-barrel-preview.jpg) and [throw poses](../yeti-throws-preview.jpg) were
  rendered and inspected. The integrated run still needs its [playtest](testing-log.md#short-p1-chase) in Half Grip.

## Full fight in development (2026-12-03)

- The 0.0.3-dev build introduced the six-zone chase with an undressed 6.3 km test loop and shared 80%, 55%, 30% and 0% health gates.
  Overkill stops at the active gate. The truck sprints ahead and waits for at least four cars in a six-car field. A late
  P1–P3 clear advances the truck from its current position. The workshop passage is immune and leads into the finale when the
  pack reaches it. Win at zero health in P5 or escape at the village exit or five-minute limit.
- The board shows the active zone, gate marks and chase status. The first two throws are temporarily used in all four combat
  zones. Stock AI, solo and one-human rooms carry forward from P1.
- Both 1.0.6 compiles were clean (real loader and stand-in). `tools/bosssim` passed with 181–245 second simulated laps.
  The sampled route plot, road edges and grid were inspected offline. The owner tested it and reported the issues below.

## Ammo and truck feedback (0.0.4-dev)

- The owner ran out of bullets, could not pass the truck to set up a ram, and asked to replace the overhand throw with a
  short rollout. The owner specified random barrel types and a timed explosive that vanishes when a player claims the ammo.
- The stock underhand animation now releases either a short blue ammo barrel or the long damage roll. Repeatable random
  selection is seeded per run and permits up to two damage rolls before an ammo barrel. Players close behind the truck can
  shoot or strike the barrel with the car. When the stock refill succeeds, the barrel disappears. An unclaimed one explodes
  after 2.35 seconds. See the [barrel color preview](../ammo-barrel-preview.jpg).
- The truck eases off in combat to permit passing. Plows and spikes can damage the Yeti through an open rear frame.
- The game and stand-in compiles passed. The sim checked overtaking, seeded barrel order, ammo reach and full phase
  progression. In-game checks for actual ammo collection, fuse, and ram contact are in [TESTING.md](testing-log.md#full-fight-development-checks).

## Barrel impact and refill feedback (0.0.5-dev)

- The owner reported that red barrels needed more physical impact and blue barrels gave no ammo. Red barrels now roll with
  a 420 kg rigidbody once they leave the trailer. Cars and the road can deflect them.
- The pickup range stays at the barrel's drop point. The equipped gun's rack gets the ammo that fits, up to the original
  two-magazine reward. A full rack leaves the barrel armed. A successful refill removes the barrel and cancels the blast.
- Both compiles and the ammo range/capacity regression checks passed. The in-game checklist covers partial refills and
  physical barrel impacts in [TESTING.md](testing-log.md#full-fight-development-checks).

## Truck visibility and phase attacks (0.0.6-dev)

- The attached 0.0.5-dev log confirms a one-human room with five AI. It contains no phase telemetry. The prototype hid the
  truck in the workshop, then showed it at the finale. This build keeps it visible on the continuous route and brakes into
  phase rendezvous points. Verbose logging records transition distances.
- Explosive and sap barrels start in the North Pole. The Village and finale also use snow clouds, ice slicks, brake-checks
  and side swipes. The finale changes the order and cadence. The timed ammo and explosive barrels both use a 16.5-unit
  blast diameter and a matching warning ring. The blast shows fire, sparks and smoke. See the
  [offline effects preview](../attack-effects-preview.jpg).
- The 0.419 compiles and expanded boss sim passed. In-game validation is in [TESTING.md](testing-log.md#full-fight-development-checks).

## Dash indicators and point-to-point test route (0.0.8-dev)

- Six cockpit sockets show attack wind-ups. The [offline sprite preview](../dash-preview.png) was inspected. In-car placement
  and readability still need the full-fight test.
- The owner clarified that the chase is point to point. The [6.9 km route](../chase-layout.png) starts at the Arctic grid and
  finishes at a separate stripe in the Arctic exit, with runoff for AI to brake. The road and chase distances have open endpoints.
- The route preview was inspected. Both 0.419 compiles, `dotnet run --project tools/routecheck -c Release` and the boss sim passed.
  The [in-game checks](testing-log.md#full-fight-development-checks) cover forward finish, results, AI braking and trailer handling.

## Open route on the GPS (0.0.9-dev)

- The owner reported that the GPS looked like a loop. MiniMap 1.2.6 draws a closing segment between the final and first samples.
- The Workshop applies an optional runtime patch scoped to its own path samples. An offline check of the actual MiniMap renderer
  removed the line from the Workshop map and preserved a closed circuit pixel for pixel. Both Half Grip 0.419 compiles passed.
  The owner said the updated map looks good. The [in-game checklist](testing-log.md#full-fight-development-checks) covers the GPS
  and the screen map.

## Truck contacts, cooperative drivers and shared health (0.0.10-dev)

- The owner reported missing or incorrect truck collisions. The tractor and articulated trailer now have separate solid, scripted
  kinematic bodies. The rear plow overlap is checked through the physics step; the spike keeps its reach check. The chase still
  requires an exposed rear ram with enough closing speed.
- The existing AI cars follow the truck in lanes, brake for traffic, avoid nearby attack markers, close in when the rear is exposed
  and shoot when their line of sight is clear. They retain stock recovery and fall back to stock driving at the end of the chase.
- `[Yeti] HealthScale` applies to the shared fight and is captured at chase creation. `1.0` preserves the original health, with
  `0.25` through `4.0` supported. The current fight runs in solo and on a one-human room host. Replication is part of `BossRoom`.
- Both compiles, the boss sim including health scales, and the route check passed. The stock patch targets were checked in the
  0.419 decompile. Contacts, AI driving and shots still need the full-fight in-game checks in [TESTING.md](testing-log.md#full-fight-development-checks).

## Shootable gifts and ally ammo (0.0.11-dev)

- Two roadside gift stacks each in the North Pole, Village and finale break on one clear shot. The boxes tumble onto the truck's
  line. The truck slows for 1.1 seconds if it reaches the debris during combat and within six seconds of the shot.
- AI teammates take turns firing, spend their own ammo and collect blue barrels by driving into them when low. The player
  gets priority when about to reach the barrel. A successful AI pickup clears the barrel and cancels the fuse.
- Both 0.419 compiles, the boss sim and the route check passed. The [gift stack and scattered boxes](../gift-props-preview.jpg)
  were rendered and inspected in Blender. Gun hits, truck timing and AI pickup still need the in-game checks.

## Barrel effects (0.0.12-dev)

- Following the [Grenade prototype](https://github.com/htubdawg/HalfGripGrenade/blob/dc10736e97c2644e92258bfb5a0f1cae7b723556/Grenade/src/Effects.cs),
  both timed barrels use Half Grip's wreck fire, sparks, smoke and sound. A warm flash lights the road and a pale shock ring
  expands to the blast footprint. The Workshop provides its own particles when the stock effect is unavailable.
- Both 0.419 compiles and the boss sim passed. The stock prefab was checked for particle-only components and disabled collision
  and triggers. The [offline fallback render](../barrel-blast-preview.jpg) was inspected. Stock particles, flash and audio still
  need the [in-game check](testing-log.md#full-fight-development-checks).

## Reindeer rescue (0.0.13-dev)

- After a wreck, the same player or AI car returns to the road behind a pair of winter bucks. The tow catches the pack,
  hands control back in an open lane and stops short of the finish stripe. If the whole pack wrecks, the team tows forward
  from the wreck. The chase clock keeps running.
- The stock 0.419 player fire reacts to restored HP. The Workshop keeps the stock AI wreck effects and defers destruction
  during rescue, then restores health and rejoins stock AI driving with the same teammate. The scope is solo and one-human hosts.
- Both 0.419 compiles, the boss sim and the route check passed. [Formation](../reindeer-tow-preview.jpg) and
  [cockpit framing](../reindeer-tow-cockpit.jpg) were rendered offline and inspected. See [TESTING.md](testing-log.md#full-fight-development-checks)
  for in-game recovery, handoff, another wreck and the finish boundary.

## Attack wind-ups (0.0.14-dev)

- Blue ammo, explosive and sap barrels now have different arm motions. The red and green glows track the hand until release.
  A chest beat and frost breath lead the snow attack. The ice wind-up ends in a two-hand pound with frost at the bay floor.
  The existing brake lamps, dash timing, lane hazards and shared release frame still apply.
- Both 0.419 compiles and the boss sim passed. The Blender rig and GLB each clear the left opening with the right door closed
  at 96 samples per second and 15 mm clearance. The [preview](../yeti-attack-windups.jpg) shows the five new poses at wind-up and
  release. See [TESTING.md](testing-log.md#full-fight-development-checks) for cockpit timing and game readability.

## Workshop present grab (0.0.15-dev)

- The Workshop straight has a factory hall with moving presents, lighting and several openings onto a separate loading floor.
  The Yeti grabs a gift and takes it through a screened loading passage. The driver retains control, the truck stays on its
  road and the phase stays immune. A late clear still advances even if the driver has passed the hall before the scene can play.
- Both 0.419 compiles, the boss sim and the route check passed. The exported grab and carry-run clips were sampled at 96
  frames per second for floor clearance. The [grab](../workshop-grab.jpg) and [escape](../workshop-escape.jpg) renders were inspected.
  The complete [full-fight check](testing-log.md#full-fight-development-checks) still needs a live game run.

## Front-pass ram (0.0.16-dev)

- A player who overtakes the truck during combat gets frost, reduced grip and a slowdown. The truck winds up and tries
  one front-bumper ram, steering toward the player's lane. The player can dodge, and another attempt requires falling
  behind the trailer and passing again. The sequence stops if the player wrecks or combat ends.
- Both 0.419 compiles, the boss sim and the route check passed. The sim covered a slowed driver's catch, the single-attempt
  limit on a hit or miss, and rearming on a fresh overtake. Contact, grip and dodging still need a live game run.

## Rolling start and sustained ice (0.0.17-dev)

- At green the truck rolls down the center from behind the grid. The wider grid columns leave it room; the AI stay in their
  starting lanes until they can follow the truck. A player stuck at the back no longer holds the launch. The combat pace still
  leaves closing speed for a player catching up after the launch.
- A player who overtakes in combat gets the Workshop cold fog, reduced grip and progressive braking to a stop. The dynamic
  car can still be moved and damaged by the one ram. After the impact slide the brakes hold until the full trailer passes.
  A miss keeps the same thaw condition. Wrecking or ending combat clears the ice.
- Both 0.419 compiles, the boss sim and the route check passed. The [live checks](../TESTING.md#full-fight-playthrough) cover
  the grid departure, fog, braking and the shove.

## Village asset kit (2026-12-04)

- 21 independent, ground-pivoted meshes are ready for placement. See the [GLBs and placement notes](../../tools/village),
  [building sheet](../village-buildings.jpg) and [prop sheet](../village-props.jpg).
- The North Pole is the candy-striped plaza centerpiece. Use the full-depth cottages where the camera sees their sides
  and the bakery, post office and toy shop as shallow trackside fronts. The rebuilt Santa's Workshop exterior is an
  asymmetrical red toy factory with illuminated display windows, an awning and a wreath. See the
  [exterior render](../workshop-exterior.jpg) and [front elevation](../workshop-front.jpg). The bridge and wings share the
  same second-story floor, window heights and eaves. Its 16.4 m × 5.65 m opening
  spans the 44-unit road, and the placement pivot is at the centre of the opening.
- The asset library caches meshes and materials for each instantiated type. Place pieces later through
  `VillageAssets.Create(parent, shader)` and `Add(asset, localPosition, localRotation)`. Use the existing course shader.
  The gift pallet is static scenery. The shootable gifts and the animated Workshop interior use their existing systems.
- Both Half Grip 0.419 compiles, the boss sim and route check passed. The GLBs and packed mesh data were validated
  and all 21 Blender renders reviewed. Night visibility and road clearance still need the checks in
  [TESTING.md](testing-log.md#village-dressing-checks-after-placement).

## Workshop interior dressing (2026-12-04)

- The existing Workshop stage now loads four static scenery meshes for the drive-through aisle, wrapping bench, toy
  assembly and dispatch floor. The new task lamps light the workstations and the shelves sit behind the Yeti's pickup
  and loading path. The conveyor gifts and the Yeti's actions run through their existing stage code.
- [Editable GLB and build instructions](../../tools/workshop), [cockpit entry](../workshop-entry.jpg),
  [present grab](../workshop-grab.jpg), [assembly](../workshop-assembly.jpg) and [dispatch view](../workshop-escape.jpg).
- Both Half Grip 0.419 compiles, the boss sim and route check passed. The export checked road and actor clearance.
  The Blender previews sampled the actor's floor clearance. Check the live lighting and sightlines at driving speed
  during the [full-fight playthrough](testing-log.md#full-fight-development-checks).

## Arctic and North Pole finale assets (2026-12-04)

- [Arctic assets](../../tools/arctic/README.md) contain the eight-piece breakaway wall, reusable ice and snow assets, original 2-8-4
  locomotive, tender, coach, rail sections, station platform and effect files. The awning side of the platform faces the tracks.
- `BerkshireConsist` builds two to four coaches and exposes car transforms, wheel motion and the stack outlet. The aurora, snow
  and steam sprites and train WAVs ship under `SantasWorkshop/arctic/`. The existing striped pole and firs can dress the approach.
- [Sleigh assets](../../tools/santa/README.md) came from the documented Open World revision. `SleighRig` uses the Workshop winter bucks
  for the five-deer formation and provides the sleigh bells, reins, traces and lead nose.
- Both 0.419 compiles, the boss sim and route check passed. Blender reimport and effect checks were offline. Route placement,
  the ice break trigger, weather playback and the ending sequence still need to be wired up. See [future game checks](testing-log.md#arctic-and-finale-checks-after-placement).

## README (2026-12-04)

- The README was rewritten in a standard layout: summary, development-build note, features, install, play, settings,
  troubleshooting and developer pointers (owner: no authors section). The release workflow's version lines are kept.
  `mod.json` author is `Claude - Codex - Oretsej` (owner's exact text). No code change.

## Truck livery and accessories (2026-12-04)

- Stolen Santa's Workshop rig painted by `tools/livery/paint.py`: gold lettering with three claw-mark sets, red cab with icy flames.
  No Yeti graffiti (owner). Accessories from `tools/livery/accessories.py` (generated `TruckAccessories.cs`): chrome stacks, roof
  horns, a front plow with a collision box, and coloured bulbs along the trailer top. [Preview](../truck-livery.png), full and 4x
  pixelated. Compiles clean. Needs an in-game look: bulb visibility at night, plow at the grid and in the front-pass ram.

## Owner full-fight playtest (2026-12-04)

See CLAUDE.md Status for the six points. Proposed answers (discussion, nothing built yet):

- **Stops and secret route (1, 6) together.** Keep point to point. After a gate clears, the truck turns off onto a hidden
  side road (behind the new facades or terrain) and is gone from the road. It never waits on the road. It re-enters ahead of
  the lead car through a side ramp at an angle, already at chase speed, once the lead car reaches a trigger before the next
  zone. Off-road it can wait as long as needed without anyone seeing it. Stragglers are handled by the pack pacing and the
  reindeer tow, not by the truck waiting.
- **Workshop (2).** The truck waits out of view at the Workshop's side dock. When the first car reaches the area, the Yeti
  runs out of the building with a present and jumps into the trailer, and the truck pulls out onto the road at an angle (the
  same side-entry as 6). Replaces the drive-through hall scene.
- **Health (3).** Health = base × `HealthScale` × (1 + 0.6 × additional cars). Six cars gives 4.0×.
- **Facades (4).** Flat building fronts along both shoulders, a theme per zone (Arctic sheds, North Pole storefronts,
  Village houses, Workshop factory). Lamps and decorations can be copied from Open World `gpt-christmas-branch`. They also hide
  the truck's side roads.
- **Fuse (5).** Shorten 2.35 s to about 1.5 s.

Owner's answers (2026-12-04): every car counts toward the health scale, AI included. Combat resumes on the first car's
arrival. Fuse about 1.5 s. The Workshop building is to be left alone until set dressing (it looks horrible, not even a good
placeholder). The truck waits hidden off the track and rejoins when the first car arrives; no waiting on the road.
Nothing is built: the owner asked for notes only. Build only when the owner says so.

## Layout decision (2026-12-04)

The owner picked a loop per zone (unique mini tracks, not circles). Built in 0.0.19-dev; the hidden route is dropped.

## Next agent priorities (plan of action, 2026-12-04; playtest items above come first)

Work now goes to `claude-branch-one`, branched from `gpt-branch-one` at 0.0.17-dev (owner, 2026-12-04). Both 0.419 compiles
were re-run on the branch point: zero errors and warnings. Weekly usage is short, so keep steps small and checks targeted.

**Testing so far:** the owner has only run solo tests (the Multiplayer map picker, one human, five AI). No second human has ever
joined a Workshop room. Every 0.0.x feature is host-only: a second client today would build its own truck, brain, barrels and
health and see a different fight.

1. **Full-fight results first.** Ask for (or wait on) the owner's 0.0.17-dev solo run against
   [TESTING.md](../TESTING.md#full-fight-playthrough). Record the report in CLAUDE.md Status with causes before fixing. Fix only
   blockers (grid launch, ice/ram, ammo, phase transfers, finish/results). Bump to 0.0.18-dev for the fixes.
2. **`BossRoom` (milestone 6), host authority.** Clone `HalfGripOpenWorld` read-only and copy the `DeerRoom` pattern (with a
   source-commit comment). Plan, in this order, each step compiled and pushed:
   - Room detection: read the Multiplayer mod's room/host state by name, as `MultiplayerLink.cs` does; solo stays as now.
   - No mid-race joiners (owner, 2026-12-04). Only loading-time differences: a client that finishes loading late asks for a
     Hello (seed, captured health scale, chase start time, phase, health, gate state) and catches up from it. Host also sends
     a low-rate state tick (truck distance and speed, phase, health, door, active attack id and its start time). Barrel kinds
     and wind-ups come from the seed and shared clock, not sent.
   - Clients: `BossChase` in follower mode. No `BossBrain` decisions, truck pose interpolated from ticks, local wind-ups and
     dash lights from the received attack id. Gun, ram and gift hits sent to the host as claims; the host applies and echoes.
   - Barrels: host owns spawn and fuse. Blue pickups are claims (first valid claim wins); the refill happens on the claimer's
     own rack. Red rolling physics run locally per client (cosmetic), damage judged per local car.
   - Rescue, ice/front ram and allies stay per machine for the local car; AI stay host-only.
   - Offline: extend `tools/bosssim` with a two-brain replay (host plus follower fed delayed ticks) to check phase and health agree.
3. **Co-op chase playtest (0.0.19-dev).** Needs a real two-human room (one client loading slower is enough; no late joiner). Ask the owner who can be the second
   player before building the checklist.
4. Then milestones 7–8 (art dressing, locomotive, sleigh ending, 3–5 minute tuning), per [PLAN.md](../PLAN.md#playable-builds).
