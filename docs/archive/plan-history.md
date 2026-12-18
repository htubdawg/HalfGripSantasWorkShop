# Plan history (archived)

The per-playtest sections of `docs/PLAN.md` up to 0.0.108-dev (2026-12-16), kept as they were written. The owner's
decisions they record are gathered in [PLAN.md](../PLAN.md#the-owners-decisions). History only.

## Truck freeze, reindeer tow and ammo icon

The owner reported a guest passing the truck, occasional slow Arctic exit tows, and tow jitter on guests. Version 0.0.108-dev
enables the front-pass ram and freeze during the final truck fight as well as the Yeti fight. It measures the physical gap on
the same loop without changing race progress and lets the guest accept an active cue once eligible. The warning still gives a
driver time to back out, and the host keeps target and cancellation authority.

The Arctic reward tow times cruise from the head of the formation, which removes the extra cruise time a straggler added.
Short trips have a four-second minimum cruise, down from seven. Long trips retain the cruise speed limit and the landing
continues at 30 units/s. Towed bodies interpolate between physics updates and guests ease corrections to the host's tow clock.

The ammo barrel keeps its blue bands and adds a gold three-cartridge stencil that stays visible during the fuse flash.
See the [two-player build checks](../TESTING.md#truck-freeze-reindeer-tow-and-ammo-icon-00108-dev).

## Next gameplay pass

Owner priorities from 2026-12-05. The Workshop exit, barrel changes and gift hazards are implemented.

- **Two Yetis at the Workshop exit (0.0.37-dev).** The phase begins as the pack starts emerging from the Workshop interior. Both
  Yetis attack. The roof Yeti casts frost bolts and ice walls and is the direct Yeti damage target. The Yeti in the bay stays
  invulnerable and shuts the door on barrel release. A small lean and recovery on bends and a sharper-turn bracing pose are
  still optional. Keep the aim and the tell readable through turns.
- **Larger areas of effect and an ice barrel (0.0.38-dev).** The green barrel leaves four seconds of very slippery ice with an
  irregular outline. Grip is 24% inside it and returns at the edge. The red blast is two lanes across. Its warning shifts off the
  middle lane just enough to leave drivers a clear lane, and the attack schedule lets the green spill melt before a wall.
- **Ram the wheels (0.0.39-dev).** During combat, ordinary clean bumper hits count. A plow or spike does more damage, and wheels
  closer to the cab take a little more. Qualifying hits show `WHEEL RAM`.
- **Constrained trailer (0.0.40-dev).** The trailer is physics-driven throughout the race, with an anti-jackknife stop at 75° in each
  direction and a tight roll limit. The host sends the articulation to each driver in a room.
- **Reactive truck (cutoff built in 0.0.41-dev).** In combat, the truck warns and swerves toward drivers gaining alongside it.
  The host cues both clients and the rig steers toward the passing lane. A close-range bay Yeti swipe remains optional.
- **Readable gift hazards (0.0.42-dev).** A visibly leaning stack of oversized gifts sits on a roadside loading ramp with a bright brace. Shooting
  the brace topples the pile into the truck's lane. The spilled gifts are temporary physics obstacles for the pack, for at most 15 seconds.
  Gifts break when the truck hits them, clearing those pieces for the drivers behind it. Keep the spill to part of the road.

## Playtest follow-up (2026-12-05)

The owner reported that the tow felt a little slow, carried cars passed through each other, the trailer flopped around and the
sleigh sparkles were hard to notice. This pass is implemented in 0.0.43–0.0.46-dev, with a live playtest still pending.

- **Transfer speed and gap.** Give the truck a short nitro boost with blue exhaust flames so it builds a slightly larger lead.
  Make the reindeer a touch faster and give players a small forward launch when the reindeer release them, with enough carried
  speed for an immediate return to driving.
- **Phase tow formation.** Form the grid on the road. Each car flies from its own pickup position, with a low arc and
  smooth road approach. Keep the release behind the trailer. Wreck recovery uses the same road clearance.
- **Trailer stability.** Compare the Workshop trailer to Open World's working physics rig. Give the trailer the weight and stability
  of a loaded rig while retaining normal cornering, the scripted tractor and the full-race physical hitch.
- **Sleigh and Yeti feedback.** Restore the visible runner sparkle trail from Open World. Use Open World's red deer-hit spark on
  successful Yeti hits. At the end of P5, the second Yeti falls off the roof when that phase's HP is depleted.
- **Final truck fight (P6).** Santa arrives early and drops ammo presents to the drivers. The bay Yeti stays behind closed doors
  and the pack targets the truck. The truck mainly attacks by ramming and wrecking cars. It leaves a short-lived strip of ice
  behind it throughout the phase. It starts at half its original width and grows to two-thirds of the road after one minute.
  The trail stays within the asphalt. Depleting the truck's HP triggers its crash and explosion,
  then the Arctic reward. P6 starts at zero roof HP. The truck has 36 base HP before the existing per-pack and configuration
  scales. Santa drops three presents across the lanes at the ¼ and ¾ marks of each lap during the fight. The
  ice fades after 2.8 seconds. The truck's crash lasts 1.35 seconds. The reindeer then tow each player along the rest of
  their current lap to just before the Arctic exit turnoff.

## Pending playtest changes (2026-12-05)

- **Phase tow direction and clearance (implemented in 0.0.69-dev).** Take off along each car's current motion, turn
  gradually, then build the speed needed for the common arrival. Reserve room where paths cross and form up on the road.
  The rollout waits for clearance behind the trailer. Check scattered drivers, a driver facing away and a tight pack.
- **Trailer recovery after turns (first fix in 0.0.66-dev).** The tandem probes reach the road at the allowed pitch and roll,
  and the grounded suspension damps both axes toward level. Check that the trailer still leans into bends and the tandem
  tires settle at the road surface afterward.
- **Train and wall sounds (first reduction in 0.0.57-dev).** The train and opening ice wall use 80% of their previous
  volumes. The owner still finds both effects far too loud in 0.0.72-dev. See the current follow-up below.
- **Santa's Arctic exit flyovers (implemented in 0.0.65-dev).** After the win, Santa makes three alternating low passes
  over the local driver, then joins the moving train and follows it to the station. The P6 resupply remains part of the fight.

## Combat and AI playtest follow-up (2026-12-05)

- **Brake checks (implemented in 0.0.61-dev).** In P3, P5 and P6, the host looks for a human driver who will be directly behind
  the trailer when braking starts. The truck flashes its brake lamps for 0.65 s, then brakes with the lamps lit through the maneuver.
- **Truck rams (implemented in 0.0.62-dev).** The host ranks drivers by where they will be alongside the rig after the warning,
  steers toward the best candidate's lane and holds through the strike window. Check follow-through on both sides and on bends.
- **Ice wall road marker (implemented in 0.0.59-dev).** The host chooses the wall position at the start of the cue. The warning
  outlines every block's footprint in the same road frame as the wall. Check the alignment on straights and bends from the driver's seat.
- **Ice bolt readability and dodge window (implemented in 0.0.59-dev).** The frost breath starts earlier and the warning stays
  visible through the 0.65 s flight. The bolt aims for the driver's predicted position at impact and checks the marked area when it lands.
- **Final truck fight (P6) swipes (revised in 0.0.88-dev).** The host looks for a car that will be alongside after the
  truck brakes. The truck flashes its brake lights, brakes hard and steers toward that side. Check the strike on both sides.
- **Escape timer (implemented in 0.0.59-dev).** The limit is seven minutes of combat.
- **AI loop completion (first fix in 0.0.63-dev).** The AI drives the live loop, but its previous speed cap came from Stadium's
  nominal racing line. It now brakes for bends on the live branch, shortens its steering lookahead on bends and ignores off-road
  cars when spacing traffic. A live run still needs to identify any remaining spots where teammates fall behind.
- **Timed offensive barrels (implemented in 0.0.60-dev).** Explosive and ice barrels activate on the first vehicle contact
  or when the fuse expires. In a room the host confirms one burst for the current barrel. Check both paths in solo and in a room.
- **AI shots at the roof Yeti (P5, implemented in 0.0.63-dev).** The AI closes up with more lateral separation and tries the
  head and chest with full line-of-sight checks. Verify the roof shots and per-car hit credit during the playtest.
- **Ice barrel colour (implemented in 0.0.64-dev).** Sky-blue bands, wind-up light and road warning identify ice. The original
  ammo blue was restored in 0.0.70-dev. Check the two colors at night and at chase speed.
- **Roadside presents (implemented in 0.0.64-dev).** The hazards form an oversized three-box pile with increasing lean
  toward the road. The bright brace still starts the partial-road spill.
- **Cockpit attack lights (removed in 0.0.74-dev).** The owner chose to drop the indicator column. Check that attacks
  are readable from their wind-ups, truck lamps and road warnings.

## Transition and co-op playtest follow-up (2026-12-05)

- **North Pole ammo cadence (fixed in 0.0.71-dev).** Early drops at close range count toward the two-hazard limit before ammo.
  Check a sustained close chase and a chase at regular attack range.
- **Deer phase through cars during phase transitions (first fix in 0.0.72-dev).** Bucks steer above nearby chassis based on
  their relative motion. Check both directions from pickup through release in solo and multiplayer.
- **Bots hog ammo (first fix in 0.0.70-dev).** Give reachable humans priority and allow one low-ammo bot to collect
  an unreserved barrel. Check a contested pickup and a pack with several low-ammo bots.
- **Bots appear to ram players (first fix in 0.0.70-dev).** Bots account for local and room drivers alongside or closing
  from behind before changing lanes. Verify with a tight pack and contested ammo pickups.
- **Previous ammo barrel blue (restored in 0.0.70-dev).** The base and emission values match the pre-0.0.64 material.
  Check the restored color in-game alongside the sky-blue ice barrel.

## Ending, audio and tow playtest follow-up (0.0.72-dev)

- **Complete each player's lap on the final tow (0.0.85–0.0.86-dev).** Pick up each player from their position when the last
  fight ends. Follow the rest of Frozen Lake to the next Arctic exit, including the Toy Works connector if the driver hasn't
  reached the lake. Release just before the turnoff so each player drives the turn and the rest of the exit.
- **Turn down the train and opening ice-wall break (implemented in 0.0.73-dev).** The train chuff, bell and whistle and
  the opening wall crack and fragment thuds use half their 0.0.72-dev source gains. Check with the engine and music audible.
- **Keep the two reindeer together (implemented in 0.0.73-dev).** Both bucks use one vertical clearance offset based on
  traffic in either buck's path. Check their formation during the tow and as they fly away.
- **Smooth the tow and align the car with the team (0.0.84-dev).** The pair starts clearing traffic earlier and eases its
  climb and descent. Cars pitch with the flight, bank into the turns and level off for release.
- **Allow wheelspin during tows (0.0.84-dev).** The player's driven wheels and speed displays use an estimate of free wheel
  speed from throttle, brakes and gearing while the car is being carried. The tachometer also uses that wheel speed for
  in-gear RPM, while neutral runs the stock throttle response.

## Latest playtest follow-up (2026-12-05)

The owner's latest playtest raised these nine items. The changes are in 0.0.75–0.0.79-dev.

1. **Reindeer placement (implemented in 0.0.79-dev).** The pair flies farther ahead and stretches the traces as needed
   to stay in the driver's view while clearing traffic. Check the cockpit on tight crossings and the Arctic release.
2. **Barrel sizes and ammo blast (implemented in 0.0.76-dev).** Offensive barrels are 25% larger. Ammo barrels are about 9%
   smaller and have a 13% wider blast radius.
3. **Roadside present hazards (implemented in 0.0.76-dev).** Eight presents form a pile 3.3 times as tall. The brace releases
   them along the near half of the road.
4. **Roof Yeti difficulty (first pass in 0.0.76-dev).** The frost bolt is larger with a wider and deeper warning and impact
   area. Ice walls are taller, wider and deeper. Check the timing and difficulty before tuning the attack sequence.
5. **Boss damage (implemented in 0.0.75-dev).** Increased existing barrel, ice wall and scripted truck-hit damage by 10%.
6. **Yeti and trailer-door hitboxes (implemented in 0.0.77-dev).** Rear gunfire checks the visible opening and both animated
   leaves. Hits on either Yeti follow the posed model. Verify the doorway and shot feedback live.
7. **Results (implemented in 0.0.78-dev).** Show Workshop stats in the game's solo race summary and in Multiplayer's existing
   results table. Remove the separate Workshop overlay.
8. **Truck pace logging (updated in 0.0.80-dev).** The verbose log samples the configured cruise, selected target and actual
   truck speed during combat, including the final truck fight.
9. **AI final exit (first fix in 0.0.75-dev).** Keep the AI on the live route through the finish stripe. Verify that no teammate
   takes another Frozen Lake lap after reaching the open Arctic exit fork.

## Pending playtest follow-up (2026-12-06)

Implemented in 0.0.82-dev, with the brake check simplified in 0.0.83-dev and truck movement revised in 0.0.87-dev.
Live solo and two-player checks are in [TESTING.md](testing-log.md#truck-movement-and-vehicle-contact-0087-dev).

1. **Arctic exit tow.** Slow the reindeer tow that takes the pack from the end of the final truck fight to the Arctic exit run.
2. **Ice grip in the truck phase.** Make the ice left by barrels and the truck's ice slick more slippery so both cause a more
   noticeable loss of tire grip.
3. **AI names in results.** Show each AI driver's assigned name in the solo and multiplayer results where the rows currently say
   `Elf #`.
4. **Truck rams.** Improve how the truck turns and closes on the cars. The game's regular collision response determines the impact.
5. **Truck brake check.** Have the truck brake sharply and let the game's normal physics handle collisions.
6. **Workshop boarding scene.** Give the truck a slightly larger lead over the cars on approach and tighten the scene timing so
   drivers spend less time waiting for the Yeti to jump onto the truck.
7. **Santa's ammo drops.** In the final truck fight, drop three ammo presents at the ¼ and ¾ marks of every lap.
   The truck triggers each wave by reaching its mark while the fight is active. The first lap starts from the later of
   the fight start or the Frozen Lake loop entrance. Landed presents are single-use, last 26 seconds,
   and refill an eligible gun rack. Bots with room for ammo can also collect them.
8. **Truck destruction.** At zero health, have the truck explode, roll over and slide to a stop. Start the wreck with the truck's
   actual velocity at the moment it loses its last health, including if it is destroyed mid-brake-check.

## Next playtest changes (2026-12-06)

Implemented in 0.0.92-dev. The [playtest checklist](testing-log.md#workshop-playtest-follow-up-0092-dev) covers the live checks.

1. **Final tow message.** When the reindeer pick up the pack after the truck is destroyed, show
   `TRUCK DESTROYED, TOWING TO EXIT`. Use the next-phase message for transfers between fights.
2. **Blizzard layers.** Make the outermost sphere fully opaque. Keep the inner spheres at about 50% opacity so the
   view fades through successive layers before reaching the edge of the storm.
3. **Roof Yeti cover.** When the second Yeti reaches half of its own HP, have it create an ice barrier on the roof
   about half its standing height. The Yeti raises a blue orb and a snow burst reveals the barrier. It takes no damage
   during the cast, then ducks behind the barrier between attacks and rises to attack.
4. **Multiplayer field and loadouts.** Use Open World's Multiplayer settings override as a reference for the Workshop.
   Enable Hardcore mode and fill empty seats in the six-car field with AI using Late Run loadouts. Make sure each
   bot spawns with a gun.
5. **AI firing range.** Let bots start firing from farther away so more than one or two can contribute at once.
   Tune accuracy with distance if needed so a full group still takes a reasonable amount of time to bring down the boss.

## Playtest follow-up on gifts, village walls and Reset (2026-12-06)

Implemented in 0.0.93-dev. The Village Streets wall design needs revision per the
[latest playtest feedback](#playtest-corrections-for-village-streets-and-truck-attacks-2026-12-06).
[In-game checklist](testing-log.md#gifts-village-walls-and-reset-0093-dev)

1. **Present stack hits.** The roadside present stacks are difficult to shoot down. A shot that hits
   anywhere on an intact stack should trigger the existing spill. Check hits on the top, sides and lower boxes,
   as well as the brace.
2. **Village course walls.** Enclose both sides of the driving route through Village Streets (P3) and the village
   finale at Frozen Lake (P5). Make the walls feel like part of the Christmas village, with the look of a themed
   ride. Use smooth, continuous road-facing walls with transitions at route openings so a car nudged off line can
   glance along the wall and recover without coming to a dead stop against a house or lamp post.
   Check side contact on straights and bends, and make sure the intended forks and merges stay open.
3. **Reset clearance at the trailer.** A driver can use Reset near the truck and end up stuck inside its trailer.
   Check the full car footprint against the live cab and trailer before placing the car. If the normal reset spot
   is occupied, use a clear spot on the same route. Test Reset alongside and directly behind the trailer,
   including when it is angled through a turn.

## Playtest corrections for Village Streets and truck attacks (2026-12-06)

Art direction in 0.0.99-dev. Village Streets and Frozen Lake use continuous Christmas storefronts, like a backlot street
or a slow themed ride. Short walled or fenced courtyards serve as occasional breaks within the rows. The storefronts
follow the bends and open junctions and provide a smooth road-facing collision line. [In-game checklist](testing-log.md#christmas-village-frontage-0099-dev)

In 0.0.100-dev, Frozen Lake keeps the joined Christmas shop row on its land side and opens the view across the water with
a low promenade rail, lanterns, and short piers. The lake has its own sheet of decorative ice. [Waterfront checks](testing-log.md#frozen-lake-waterfront-00100-dev)

Follow-up in 0.0.97-dev. The opening Arctic fight can swipe at road speed, with one 50% roll per eligible alongside
encounter. The Village alternates snowdrifts, fences, presents and shopfronts. The ice effect expands to eight shells.
Allies get roof-phase ammo reserves and aim over the trailer lip at exposed poses. The catch-up tow starts at half a loop.
The front ram warns for 1.25 s before frost builds. Braking out of the approach during the warning cancels it.
[Playtest checklist](testing-log.md#six-playtest-fixes-0097-dev)

Implemented in 0.0.94-dev. The owner asked to replace the railing with smooth decorations. Version 0.0.95-dev shapes the Village
roadside out of rounded, ornament-filled snowdrifts. The owner also asked to prevent healthy drivers from falling a full loop
behind. Reindeer start a catch-up tow once the gap to the boss exceeds three-quarters of its current combat loop, measured
along the driven route. [In-game checklist](testing-log.md#village-decorations-and-catch-up-tows-0095-dev)

1. **Redesign the Village Streets enclosure.** The owner rejected the current masonry walls. Rework the street as
   a Christmas-themed ride, with the enclosure integrated into the village scenery. Preserve smooth contact along
   both sides so a slight nudge cannot send a car into a house or lamp post. Check the enclosure from the cockpit,
   including the bends, forks and merges.
2. **Strike with the trailer in a side swipe.** The truck currently bends back toward the player and strikes with
   the cab. Keep the cab moving forward along the road and have the trailer sweep laterally toward the alongside
   player. In 0.0.96-dev the cab leads with a short countersteer and straightens as the trailer swings. Check the movement
   and contact point on both sides, on straights and through bends. [Side-swipe checklist](testing-log.md#coordinated-truck-side-swipe-0096-dev)
3. **Restore the freeze for driving in front of the truck.** Bring back the frost and braking when a driver pulls
   ahead during combat. The earlier behavior held the driver until the trailer passed. Restore the freeze while
   keeping ordinary vehicle collisions for any impact. Check the freeze and thaw in solo and from a room guest.
