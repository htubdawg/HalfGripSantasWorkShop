# Santa's Workshop: initial plan

A point-to-point Christmas track mod for Half Grip at night through the Arctic, the North Pole, Santa's Village and Santa's Workshop,
raced **cooperatively**. Six cars (at least one player, the rest players or AI, through the Multiplayer mod) chase a Yeti who fights
them from the back of a souped-up tractor trailer. In the planned final fight, Santa flies in to resupply the pack while the drivers
take on the truck itself. After the crash, the cars head into the Arctic for the train arrival.

Worked out with the owner on 2026-12-03. The repo is set up (see `CLAUDE.md`). The scaffold is in place. The owner's decisions below
stand: don't reopen them.

## The owner's decisions

- **One point-to-point run, 3 to 5 minutes**, at night, very Christmassy. The start and finish are in separate places.
- **Co-op, not a race**: everybody fights the Yeti. The race standings don't matter.
- **The Yeti is sculpted** the way the Open World deer and Claudeinoid's human are.
- **Direct attacks on the bay Yeti come from behind.** Only one rear door opens at a time, and the Yeti peeks around the closed leaf.
  Behind the doors is a blacked-out box with a platform he stands on. Wheel rams can hit from the side.
- **The truck follows a scripted path.** Keep the trailer's rear wheels on the road. The fifth-wheel anchor sets the heading
  from the tandem's position on the road, while the trailer retains physical pitch and roll during combat.
- **Truck maneuvers change the truck's steering and speed.** Vehicle contacts use the game's physics, including at the starting grid.
- **Phases are tied to zones.** When a phase's health is gone, the Yeti goes immune and the truck **drives off fast** to the next zone,
  staying out of range until the pack catches up there.
- **A loop per zone** (owner, 2026-12-04). Each combat zone is its own mini track with a personality, not a basic circle, joined to
  the next by a connector road. The pack laps the loop until the phase's health is gone, then the truck leads everyone out at the
  loop's fork. Replaces the one long chase and the truck's hidden route.
- **Attacks are shown in advance** by the Yeti and truck's wind-ups, effects and road warnings. The owner dropped the cockpit
  attack lights on 2026-12-05. Drivers have no attack mode to switch.
- **Lane-based attacks**: thrown objects land in marked lanes, which also keeps the AI teammates simple.
- **Damage comes from the weapons already in the game**: the guns, the explosives of the RPG mod, and ramming weapons (the plow, the
  spike). The Yeti rolls out a **timed ammo barrel** at random. Drive through it or shoot it from the front of the pack to refill. A successful claim
  removes the barrel and cancels the blast. The cars farther back dodge unclaimed barrels.
- **No turrets or catapults.** The only extra hazards are a few things you can shoot to break open, which dump debris.
- **Threat targeting**: the Yeti aims mostly at whoever hurts him most, but spreads attacks around.
- **Respawn**: a wrecked car is reset and **a few reindeer drag it back to the pack**, then unhook and fly away.
- **Tire rams score during active combat.** Reindeer tow the pack on combat transfers, and each fight starts at its normal health gate.
- **The final tow completes the current lap.** After the final truck fight, the reindeer pick up each player wherever they
  are, follow the rest of their current lap and release them just before the Arctic exit turnoff. The players drive the
  turn and the rest of the exit (owner).
- **Lose condition**: the Yeti gets away with health left.
- **The Yeti is beaten before the village exit.** The Arctic ending is a short reward: no fighting.
- **The train is an original steam locomotive based on the real Pere Marquette 1225** (a 2-8-4 Berkshire), not the film's.
- **It is built in this repo** (`htubdawg/HalfGripSantasWorkShop`).
- **The scene doesn't matter**: the track brings its own sky and weather, copied from Open World, and any OST can be played in any
  scene.
- **No dependency on another mod.** Code and assets from Open World (and later Claudeinoid) are copied in, with where they came from.
- **HalfGripTools 1.0.6** (the current release), not 2.0.
- **The RPG mod is optional** for now. Without it, guns and rams.
- **The standings board shows the Yeti's health** (with a mark at each phase gate) and the zone, in place of the standings.
- **Claudeinoid** access comes from the owner when the Yeti work starts.

## Multiplayer playtest follow-up

In the follow-up playtest, the owner joined as the guest and confirmed the barrels were visible, including the ammo barrel
with blue bands. The earlier report came from a difference in what the players called a “blue barrel.” Close the barrel color
sync report. Use “ammo barrel with blue bands” in the test notes.

In the first playtest, the guest car did not slow when passing the truck, and the owner did not recall a warning.
The follow-up addressed barrel appearance. The truck freeze and the Yeti's snow and ice effects still need guest verification.

The Multiplayer mod's [ModBus](https://github.com/4l3x4nd3r0/HalfGripMods/blob/main/mods/Multiplayer/src/ModBus.cs)
forwards the Workshop payload and sender ID. Its [RemoteCar](https://github.com/4l3x4nd3r0/HalfGripMods/blob/main/mods/Multiplayer/src/RemoteCar.cs)
carries the peer ID and supplies the host's view of the guest's car position. Workshop chooses and applies attack effects.

- [ ] **Trace snow and ice from the host's release to the guest's car.** In `BossChase.ReadRoom`, only barrels get an immediate
  release when a guest accepts a cue after its release time. `BossBrain.FollowTick` emits a release only when crossing that
  time, so a late accepted snow cloud, slick, frost bolt, or ice wall can show a warning and never run its effect. Exercise
  cues received before and after release and around phase changes. Use the host race clock and release geometry so an
  attack still in effect can start exactly once on the guest at the correct age and position. Record the reconstructed
  lane and position, then distinguish world visuals, local contact, cockpit whiteout, grip, and slowing. For ice-barrel
  spills, trace the host-confirmed burst as well. The guest currently requires a matching live barrel and type to draw
  the spill. The late-cue path is a source finding and its role in the playtest is unverified.
- [ ] **Trace the truck's front-pass freeze through the same host-to-driver checks.** This attack uses snapshot state.
  Record whether the host selected the guest, kept or cancelled the ram, and sent an active snapshot for their peer ID.
  On the guest, check cue acceptance, warning, frost, brake force, and thaw. `ObserveFrontRam` can consume the sequence
  before the guest is eligible to react. Test that case and distinguish it from a host abort or a failure to apply the
  local effects. The cause of the reported pass is still open.
- [ ] **Add focused debug logging before the next room playtest.** Use `Debug.VerboseLog` on both machines. Include the
  build and room protocol at startup, then the host or guest role, race time, zone, and attack or ram sequence on relevant
  events. For snow and ice, log cue age and acceptance or rejection, effect release and position, contact, and effect start
  and end on the affected driver. Include the confirmed burst for ice-barrel spills. For the truck, log the target peer and
  projected lead, any cancellation reason, and the guest's warning, freeze, braking, and thaw. Log transitions and decisions
  once per event so both files are easy to compare.
- [ ] **Verify each effect in a controlled two-human room.** Run the same attacks with the host and guest taking turns as
  the affected driver. Compare warning, release, contact, and recovery on both screens and in the logs. Establish where
  each case diverges before selecting the code changes. A successful truck pass alone doesn't cover the Yeti attacks.

[Multiplayer regression checklist](TESTING.md#multiplayer-barrels-and-freeze)

## Truck freeze, reindeer tow and ammo icon

The owner reported a guest passing the truck, occasional slow Arctic exit tows, and tow jitter on guests. Version 0.0.108-dev
enables the front-pass ram and freeze during the final truck fight as well as the Yeti fight. It measures the physical gap on
the same loop without changing race progress and lets the guest accept an active cue once eligible. The warning still gives a
driver time to back out, and the host keeps target and cancellation authority.

The Arctic reward tow times cruise from the head of the formation, which removes the extra cruise time a straggler added.
Short trips have a four-second minimum cruise, down from seven. Long trips retain the cruise speed limit and the landing
continues at 30 units/s. Towed bodies interpolate between physics updates and guests ease corrections to the host's tow clock.

The ammo barrel keeps its blue bands and adds a gold three-cartridge stencil that stays visible during the fuse flash.
See the [two-player build checks](TESTING.md#truck-freeze-reindeer-tow-and-ammo-icon-00108-dev).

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
Live solo and two-player checks are in [TESTING.md](TESTING.md#truck-movement-and-vehicle-contact-0087-dev).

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

Implemented in 0.0.92-dev. The [playtest checklist](TESTING.md#workshop-playtest-follow-up-0092-dev) covers the live checks.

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
[In-game checklist](TESTING.md#gifts-village-walls-and-reset-0093-dev)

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
follow the bends and open junctions and provide a smooth road-facing collision line. [In-game checklist](TESTING.md#christmas-village-frontage-0099-dev)

In 0.0.100-dev, Frozen Lake keeps the joined Christmas shop row on its land side and opens the view across the water with
a low promenade rail, lanterns, and short piers. The lake has its own sheet of decorative ice. [Waterfront checks](TESTING.md#frozen-lake-waterfront-00100-dev)

Follow-up in 0.0.97-dev. The opening Arctic fight can swipe at road speed, with one 50% roll per eligible alongside
encounter. The Village alternates snowdrifts, fences, presents and shopfronts. The ice effect expands to eight shells.
Allies get roof-phase ammo reserves and aim over the trailer lip at exposed poses. The catch-up tow starts at half a loop.
The front ram warns for 1.25 s before frost builds. Braking out of the approach during the warning cancels it.
[Playtest checklist](TESTING.md#six-playtest-fixes-0097-dev)

Implemented in 0.0.94-dev. The owner asked to replace the railing with smooth decorations. Version 0.0.95-dev shapes the Village
roadside out of rounded, ornament-filled snowdrifts. The owner also asked to prevent healthy drivers from falling a full loop
behind. Reindeer start a catch-up tow once the gap to the boss exceeds three-quarters of its current combat loop, measured
along the driven route. [In-game checklist](TESTING.md#village-decorations-and-catch-up-tows-0095-dev)

1. **Redesign the Village Streets enclosure.** The owner rejected the current masonry walls. Rework the street as
   a Christmas-themed ride, with the enclosure integrated into the village scenery. Preserve smooth contact along
   both sides so a slight nudge cannot send a car into a house or lamp post. Check the enclosure from the cockpit,
   including the bends, forks and merges.
2. **Strike with the trailer in a side swipe.** The truck currently bends back toward the player and strikes with
   the cab. Keep the cab moving forward along the road and have the trailer sweep laterally toward the alongside
   player. In 0.0.96-dev the cab leads with a short countersteer and straightens as the trailer swings. Check the movement
   and contact point on both sides, on straights and through bends. [Side-swipe checklist](TESTING.md#coordinated-truck-side-swipe-0096-dev)
3. **Restore the freeze for driving in front of the truck.** Bring back the frost and braking when a driver pulls
   ahead during combat. The earlier behavior held the driver until the trailer passed. Restore the freeze while
   keeping ordinary vehicle collisions for any impact. Check the freeze and thaw in solo and from a room guest.

## The run

About 4 minutes. The track length is set by test drives at the speeds the cars actually reach. As a starting point, 6 to 8 km. Phases
include the final truck fight. The times are playtest targets.

| Phase | Zone | Time | Yeti | What it plays like |
|---|---|---|---|---|
| P1 | Arctic start | 0:00–0:45 | Thrower | The truck bursts out through an ice wall. Slow, single barrels in marked lanes teach dodging and attacking behind the doors. |
| P2 | North Pole | 0:45–1:35 | Thrower, harder | Faster throws, several lanes at once. Explosive barrels and barrels that apply a debuff (see Attacks). Shootable props start appearing. |
| P3 | Santa's Village | 1:35–2:25 | Blizzard | Snow cuts visibility, ice patches cut grip, brake-checks and PIT moves. The doors shut while he sets up a ram. |
| P4 | Santa's Workshop | 2:25–3:10 | Thief | Inside. The Yeti vanishes from view. The cars drive the workshop floor (the indoor breather) and catch the tail end of him stealing presents and driving off. |
| P5 | Workshop exit into the finale | 3:10–3:50 | Two Yetis | The roof Yeti throws frost bolts and raises ice walls and is the one to hit. The invulnerable bay Yeti cracks the door for each barrel drop and shuts it immediately. Truck attacks continue. The roof Yeti falls off when his phase HP runs out. |
| P6 | Before the Arctic exit | TBD | Bay sealed | Santa drops ammo presents. The pack attacks the truck as it rams cars and lays a short-lived ice trail. At zero HP the truck crashes and explodes. |
| P7 | Arctic exit | TBD | Beaten | The reindeer release the players just before the exit turnoff. The players drive the exit and see the train arriving at the North Pole. |

**Phase gates**: the earlier combat phases use shares of the Yeti's health. The new last fight targets the truck and ends at
zero truck HP. Between combat zones, the truck shuts its doors and sprints on the road. Reindeer gather the drivers into a pack,
fly over the map to the next zone and land together after the truck clears the grid.
The route through the Workshop interior stays under driver control. The two-Yeti fight begins at the Workshop exit once the
roof Yeti is aboard.

**Fail**: if the Yeti reaches the village exit with health left, he gets away. That ending is a short scene (the truck disappearing
into the dark), then the results.

## The Yeti and his truck

- **Path and pace.** `[Truck] CruiseSpeed` sets the truck's maximum combat speed on a straight. The default is 158 on the stock
  speedometer, about 87.8 game units/s. The truck brakes in advance of bends and accelerates out of them. Road geometry sets
  that pace even if the pack falls behind. Brake checks and gift debris can slow it further. A front-pass ram briefly accelerates
  the truck toward a passing driver. It sprints
  along connectors, then slows for the next grid or the Workshop boarding scene. Combat resumes when the reindeer release the
  pack. Destroying the truck ends the final fight.
- **Doors**: one leaf opens while he throws (he can be hit). Both shut while he hunkers down or sets up a ram.
  Shots see the Yeti and platform through the open half. Wheel rams work with the doors shut. Consider choosing
  the open side from the upcoming bend. If used, the host should pick the side and switch with both leaves closed.
- **Side swipe**: a car alongside the trailer gets swiped by him or slammed by the trailer, so attacking from the side doesn't work.
- **Brake-check and PIT** (P3, P5): the truck's speed drops on its path while the car behind is close. The ram is a physics push from
  the trailer. The truck then pulls back onto its path.
- **Threat**: each attack picks a target, about half the time the top damage dealer of the last 20 s and otherwise spread across the
  others (one car never targeted twice in a row). Built in 0.0.35-dev (`Threat.cs`) for the humans in reach: the Yeti only aims at
  humans, and AI hits don't count towards his threat.

### Attacks

The Yeti and truck signal attacks with wind-ups, effects and road warnings.

| Attack | Phases | Telegraph | Effect |
|---|---|---|---|
| Ammo rollout | P1–P5 | Low release with blue bands and a ground marker that flashes amber near detonation | Front-of-pack hit grants ammo and removes the barrel. Unclaimed barrels explode after a 1 s fuse (owner, 2026-12-05). |
| Rolling barrels | P1–P5 | Underhand crouch | A heavy barrel rolls down the lane and can shove a car or be deflected on impact. Jump it or change lanes. |
| Explosive barrel | P2–P5 | Lit fuse, red glow, circular ground warning | Blasts two lanes across at the barrel's position. |
| Ice barrel | P2–P5 | Rectangular barrel warning | Leaves an irregular ice spill on contact or when the roll ends. The spill lasts four seconds and gives 24% grip inside the visible edge. |
| Snow cloud | P3, P5 | Chest-beat, frost breath | Visibility drops for a few seconds |
| Ice slick | P3, P5 | Ground-pound on the platform | Ice patch laid behind the truck, less grip |
| Brake-check / PIT | P3, P5 | Doors slam, the truck's brake lights flash | Ram on the car behind |
| Present grab | P4 | Seen through the workshop's openings | The set piece, no damage. Owner (2026-12-05): the truck sprints a lead on the pack after the Village gate, then crawls through the hall while the Yeti grabs a present, runs out past the hall's far end and leaps into the rear bay as the first car arrives. |

Offensive barrels are physics bodies on the road. The blue ammo barrel is a drive-through pickup with no solid contact
(owner, 2026-12-07). The host confirms the timed blast of an unclaimed barrel. Each machine applies the damage to the
cars it drives. Village Streets barrel attacks release two barrels in one throw. The second uses an independent draw from the
same barrel types, so pairs can match. The escape clock is **6:30 of combat**.

**The standings board** (top right) shows the Yeti's health, with a mark at each phase gate, and the zone's name. The lap counter is
replaced by the time to beat (the lose condition).

### Player damage

- **Guns**: hits read from a patch on the gun's ray, as `Deer.cs` in Open World does for the deer (tested in code, no colliders).
- **RPG mod explosives** (optional mod, found by name at run time): their blast tested against the Yeti and the open door frame.
  Without the RPG mod, guns and rams only.
- **Rams**: wheel impacts deal damage during active combat, with a small bonus closer to the cab.
- **Ammo barrels**: the short roll appears at random among the attack rolls and refills through the game's stock ammo pickup rule.
- **Shootable props**: a few per zone (stacked presents, fuel drums, an ice shelf, cargo straps on the trailer). The gift piles spill onto
  one side of the road when a shot hits the bright brace. The truck breaks the pieces on contact and slows briefly in combat.

## The cooperative side

- **Health**: one shared bar. Add a Yeti health scale to the mod CFG. The host's setting applies to the whole room. Tune the AI's
  damage output so a lone player with five AI can win at the default scale. The health also scales with the field:
  `1 + 0.6 × (cars − 1)`, every car counted, AI included, so six cars give 4.0× (owner, 2026-12-04). The CFG scale multiplies it.
- **AI teammates**: drive the lane grid. They dodge out of a marked lane, collect ammo when low, close up behind the open doors and
  fire. They back off when the doors shut.
- **Respawn**: the wrecked car is reset onto the track and towed by reindeer (the Open World winter buck) faster than the pack drives.
  Once it reaches the back of the pack the harness unhooks and they fly off.
  In a room the reindeer replace the Multiplayer mod's own wreck rule for each machine's own driver (2026-12-05); the host's AI
  follow the room's rule. Between phases, the pack tow preserves the condition of healthy cars.
- **Results**: boss durability removed, dodges, respawns and finish time per car, with a time medal after a victory. The results appear in
  the regular solo summary or Multiplayer results table.

## Track and zones

All zones are on one continuous road, so where to go is never in question.

1. **Arctic start**: the grid on the ice under the northern lights, an ice wall the truck bursts through, wide open snowfields.
2. **North Pole**: the striped pole, ice formations, the first shootable props.
3. **Santa's Village**: tighter streets, lamps and house lights (Open World's Christmas street lamps and eaves lights as reference),
   a market square with a big tree.
4. **Santa's Workshop**: an interior: the factory floor, conveyors, toy stacks, openings where you glimpse the Yeti on a separate route
   (his own way through the building, not one the cars can follow), out through the loading bay behind him.
5. **Village finale**: back through the village on a different route to the exit gate.
6. **Arctic exit**. The road leaves the village above the rail line. The train pulls into the North Pole station, followed by the results.

**The scene doesn't matter** (owner): the track brings its own sky and weather (Open World's `Sky`, `SkyPaint`, `Storms`,
`StormField`, `Weather`, copied and cut down to a fixed Christmas night with snowfall), and any OST can be played in any scene.
The scaffold uses Stadium for its six-slot grid, starting lights, and simple road and ground objects. Santa's Workshop uses
track index 29, with Mountain Night supplying the scaffold's weather and music.
The map is registered the way Open World's `MapEntry.cs` adds Tokyo, and the course is built in code inside Stadium as in the
Highway mod in HalfGripMods.

The [current layout](chase-layout.png) (0.0.19-dev) is a loop per zone, in `CourseLayout.cs`:

| Road | Zone | Character | Lap |
|---|---|---|---|
| Arctic Glacier | P1 | Fast opener: long straight, wide carousel, a quick flick and a broad sweep home | 4,455 |
| North Pole Crossing | P2 | Lopsided figure eight crossing at grade at the Pole (redrawn 0.0.31-dev): a dogleg east of the Pole, right off the fork and left against the grain; a narrow paperclip west of it, a climb, a tight hairpin and a drag strip home | 5,131 |
| Village Streets | P3 | Square town blocks, a stair-step through the houses and a chicane past the square | 4,542 |
| Toy Works road | P4 | Drive-through: the long straight through the factory hall, no lap | 4,649 long |
| Frozen Lake | P5 | Long shore run, a tight hairpin at the far end and fast esses over the ice | 4,992 |

Connectors leave each loop at its fork like a highway exit and merge into a straight of the next. The truck commits to another
lap or the exit 80 units before each fork (`LoopCourse.CommitLead`). A gate cleared after that sends the truck around the committed lap at sprint speed while the
pack flies directly to the next grid. Distance
is unrolled (it keeps growing lap after lap), so the boss, barrels, AI and tow code are unchanged; projections pick the lap near a
hint (the car's last distance, or the truck's). The Workshop is the one zone without a loop: nothing there needs clearing. After
an escape every remaining fork is an exit, so the pack drives home through each loop's entry to the finish. The finish stripe is
east of every other road, with 700 units of runoff for the AI to brake. Amber shoulder stripes mark the zone entrances.

After a reset or tow, the driver keeps their place on the live course. A cockpit arrow points along that route and gives a
left or right instruction at each fork. Solid barricades close the outgoing connectors until the host commits to the exit.

Set dressing (0.0.20-dev, `DressingPlan.cs`): ice and firs in the Arctic, shopfronts round the Pole, cottages and lanterns in
the Village, the factory front and lamps on the Toy Works road, a shore of cottages round the Frozen Lake and the railway station
at the exit. [Renders](route-dressing.jpg).

On the exit road after a win, the train runs in from the east. Its locomotive stops beside the finish and its middle coach at the
platform as the driver arrives. Each machine plays the train arrival for its own driver. Santa's P6 resupply flyover plays during
the truck fight. The planned P7 sequence adds low passes over the exiting players before Santa joins the arriving train.
[Original train renders](arctic-finale.jpg).

## Assets

| Asset | Source | Work |
|---|---|---|
| Yeti | New, sculpted with the SDF method from Claudeinoid's human (`HANDOFF.md` there; access from the owner when this starts) and Open World's `tools/deer/` | Biped from the human's skeleton: longer arms, hunched spine, wide shoulders, fur as large sculpted clumps (fine fur won't read at speed). His legs are mostly hidden on the platform. About 8 animations: idle sway, short rollout, underhand roll, two-handed lift, ground-pound, chest-beat/roar (phase change), stagger, defeat. A short run cycle for the workshop. |
| Tractor and trailer | Open World's `tools/truck/` (`truck.py`, `kit.py`, `export_cs.py`) | Its own livery. Built up: plow blade, spotlights, roof cage, stacked crates. Rear doors with modelled insides and a hinge, the blacked-out box and the platform. |
| Barrels, presents, props | New, `kit.py` box modelling | Low poly, pixel-art skins on one atlas. Explosive and debuff variants by skin and glow. |
| Locomotive and train | New, modelled on the Pere Marquette 1225 (2-8-4 Berkshire, tender) with `kit.py` | Plus 2 to 4 coaches. Steam, a headlamp, a bell and whistle. |
| Sleigh and reindeer | Open World `gpt-christmas-branch`, `tools/santa/` and the winter buck from `DeerMesh` | Reused for Santa's resupply flyover and the respawn tow. |
| Village dressing | Open World's Christmas work (`StreetLampMesh`, `HouseDecorationMesh`, the fir) as reference | Village houses, lamps, the big tree. |

**Sharing Open World's code and assets**: no dependency (owner). The generators (`tools/truck`, `tools/deer`, `tools/santa`), their
exported model files and the code needed (sky, weather, truck rig, deer mesh, gun-ray hits, room messages) are copied into this repo,
each with where it came from (repo, path, commit), as Open World's `tools/deer/meshtools.py` says it was copied from Claudeinoid. Only
what the track uses is copied.

## How it will be built

**Possible solo campaign Finale.** Keep Santa's Workshop out of campaign draws for now. If a true solo playthrough confirms
the grid, co-op AI, fight, and transition to the campaign recap on victory and escape, consider making it eligible for the
last campaign race only. Multiplayer's lobby AI settings never run in solo. Workshop's own co-op driving and shooting
logic applies to solo bots on this course.

A HalfGripTools source mod in `SantasWorkshop/` (`mod.json`, `src/*.cs`, C# 10, netstandard2.1), checked with `tools/check.sh`. Code that doesn't touch Unity is kept separate so offline sims can drive it, as Open World's `deersim` and
`railsim` do.

Proposed parts (names not final):

| Part | Role |
|---|---|
| `MapEntry` | The map in `RunConfig.maps`, its track index and the six-car grid with AI. |
| `Track` | The course spline, zones, phase gates, lane grid, checkpoints. |
| `BossBrain` | Phase state, health, threat, choosing attacks and their timing. No Unity types, so a sim can run it. |
| `BossTruck` | The truck on its path, keeping its gap, sprinting between zones, the doors, brake-check and PIT. |
| `Yeti`, `YetiModel` | The mesh posed in code. `YetiModel` is generated by `tools/yeti/export_cs.py`. |
| `Projectiles` | Barrels and splashes, lane markers, their hits and effects. |
| `Hits` | Gun ray, blast and ram hits on the Yeti, and the props. |
| `Allies` | The AI teammates' behaviour on the lane grid. |
| `ReindeerTow` | Respawn tow and fly-off. |
| `Finale` | The train's arrival, the sleigh flyover, the results. |
| `BossRoom` | Multiplayer: the host runs the boss and the projectiles and sends their state. The others send their hits and the host decides them, as Open World's `DeerRoom` does. Late joiners get a Hello with the state. |

**Multiplayer**: the host's machine is the authority on the boss's health, phase, attacks and truck position. Everything else is
worked out from the shared race clock, so every machine sees the same throw at the same moment.

**HalfGripTools 1.0.6** (owner): the current release. A port to 2.0 later follows HalfGripRefs' `docs/HalfGripTools-2.0-port.md`.

## Milestones

These are implementation milestones. The playable builds below group them for in-game testing.

1. **Scaffold**: the map entry, a flat test loop in Stadium, the grid of six with AI, one lap. Compiles with
   `tools/check.sh`. In-game checks are listed in `docs/TESTING.md`.
2. **First playable test**: the truck on its path with gap control, P1 throws with lane markers, gun hits, the shared health on the
   board, the phase gate and the sprint. This answers whether it's fun before any art goes in.
3. **P2–P3 attacks**: explosive and debuff barrels, snow cloud, ice slick, brake-check and PIT, shootable props, timed ammo barrels.
4. **Allies and respawn**: AI teammates on the lane grid, the reindeer tow.
5. **Workshop (P4)** and **finale (P5)**, the lose ending.
6. **Multiplayer**: `BossRoom`, tested in a room of two.
7. **Art**: the Yeti sculpt and animations, the truck's build-up and doors, the locomotive, the zones' dressing.
8. **Ending and tuning**: the final truck fight and Santa resupply (P6), then the train reward (P7), the results and the 3–5 minute run target.

## Playable builds

Push finished work to `gpt-branch-two` and run offline checks along the way. When a build below is playable, link the
`SantasWorkshop/` folder at the checked GitHub commit and give the owner one short playthrough checklist in
[TESTING.md](TESTING.md). Pull requests and releases follow the owner's request.

| Build | What the owner can play |
|---|---|
| **Short P1 chase** | Start on the short loop from the usual Multiplayer map picker as the only human. Follow the moving truck, read and dodge the barrels, damage the Yeti through the open rear door, and see the health display, phase gate and sprint to a clear end of the test. Include the door and coat checks in this drive. |
| **Full fight** | Drive the complete route with the AI pack through victory or the escape ending. This includes the additional attacks, ammo and props, the reindeer respawn and the workshop sequence. |
| **Co-op chase** | Play the full fight in a two-player room. Compare truck, attacks, damage and phase transitions across both clients, then verify the state received by a late joiner. |
| **Christmas finish** | Play the dressed 3–5 minute route through Santa’s resupply, the truck crash, the Arctic train arrival and results. Check art and readability as part of the drive. |

## Checks

- `tools/check.sh` before pushing code or build changes (zero errors). Review the diff for documentation-only edits.
  See `CLAUDE.md`, "Checking changes".
- `tools/bosssim`: runs `BossBrain` and the truck's gap control against pretend packs (fast, slow, a lone player with AI) for the run
  time, the phase timing and that each phase starts with the pack there.
- `dotnet run --project tools/routecheck -c Release -- legs.csv`: checks lap lengths, corner radii, clearance between roads
  outside the forks, merges and the Pole crossing, unrolled distance over many laps, the grid, the racing line, the road mesh, the
  factory hall and a forward finish crossing. `python3 tools/routecheck/plot.py legs.csv docs/chase-layout.png` draws the layout. Use the sibling `HalfGripRefs` checkout or pass `-p:GameDir=<refs>/game`.
- Model previews for the Yeti, the truck and the train, as the deer's and truck's tools render them.
- In game: one checklist in `docs/TESTING.md` per playable build. The owner or a tester runs it.

## Open questions

None now. The first round's answers (scene, dependencies, HalfGripTools version, the RPG mod, the standings board, Claudeinoid) are
in the owner's decisions above.
