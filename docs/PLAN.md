# Santa's Workshop: plan

A point-to-point Christmas track mod for Half Grip at night through the Arctic, the North Pole, Santa's Village and Santa's Workshop,
raced **cooperatively**. Six cars (at least one player, the rest players or AI, through the Multiplayer mod) chase a Yeti who fights
them from the back of a souped-up tractor trailer. At the Workshop a second Yeti boards the trailer roof. When he falls, Santa flies
in to resupply the pack while the drivers take on the truck itself. After the crash, the cars head into the Arctic for the train
arrival.

Worked out with the owner from 2026-12-03 on. The owner's decisions below stand: don't reopen them. The per-playtest notes that led
to them are in [archive/plan-history.md](archive/plan-history.md). Where things stand is in `CLAUDE.md`'s Status and
[HANDOFF.md](HANDOFF.md).

## The owner's decisions

- **One point-to-point run, 3 to 5 minutes**, at night, very Christmassy. The start and finish are in separate places. A loop per zone
  (below) is how the pack drives it.
- **Co-op, not a race**: everybody fights the Yeti. The race standings don't matter.
- **The Yeti is sculpted** the way the Open World deer and Claudeinoid's human are.
- **Direct attacks on the bay Yeti come from behind.** Only one rear door opens at a time, and the Yeti peeks around the closed leaf.
  Behind the doors is a blacked-out box with a platform he stands on. Wheel rams can hit from the side.
- **The truck follows a scripted path.** Keep the trailer's rear wheels on the road. The fifth-wheel anchor sets the heading
  from the tandem's position on the road, while the trailer retains physical pitch and roll during combat.
- **Truck maneuvers change the truck's steering and speed.** Vehicle contacts use the game's physics, including at the starting grid.
- **Phases are tied to zones.** When a phase's health is gone, the Yeti goes immune, the truck **drives off fast** to the next zone
  and the reindeer fly the whole pack there (2026-12-05).
- **The truck never waits** (2026-12-05). It drives its own pace for the road and never slows for the pack. Only its own attacks
  (brake-checks, rams) and gift debris slow it. `[Truck] CruiseSpeed` sets its straight-line speed (default 158 on the stock
  speedometer).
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
- **Respawn**: a wrecked car is reset and **a few reindeer drag it back to the pack**, then unhook and fly away. In a room the reindeer
  replace the Multiplayer mod's wreck rule for each machine's own driver. Reindeer also fetch a healthy driver who falls more than
  half a loop behind (0.0.97-dev).
- **Tire rams score during active combat.** Reindeer tow the pack on combat transfers, and each fight starts at its normal health gate.
- **The final tow completes the current lap.** After the final truck fight, the reindeer pick up each player wherever they
  are, follow the rest of their current lap and release them just before the Arctic exit turnoff. The players drive the
  turn and the rest of the exit (owner). It stays at its road pace even when the rest of the lap is long, up to about 29 s
  (owner, 2026-12-16: leave it for now).
- **Lose condition**: the escape clock runs out with health left and the Yeti gets away. The clock is **6:30 of combat** and only
  counts while fighting (2026-12-05, 6:30 since 0.0.105-dev).
- **The Arctic ending is a short reward**: no fighting.
- **Health scales with the field**: `1 + 0.6 × (cars − 1)`, every car counted, AI included (six cars: 4.0×), times the CFG
  `Yeti.HealthScale` (2026-12-04).
- **Two Yetis after the Workshop** (2026-12-05). The Workshop Yeti leaps onto the trailer roof. In that phase the roof Yeti is the
  one to hit and casts the ice magic (frost bolts, ice walls, an ice barrier at half his health). The bay Yeti can't be hurt and only
  cracks the door to drop a barrel, less often than before.
- **Final truck fight** (2026-12-05). When the roof Yeti falls, the bay stays sealed and the pack fights the truck: 36 base health
  before the field and CFG scales (2026-12-06). Santa drops three ammo presents, one per lane, at the ¼ and ¾ marks of every lap
  while the fight lasts (0.0.107-dev). At zero health the truck crashes and explodes.
- **Barrels.** Fuses are 1 s (2026-12-05: don't lengthen them). Offensive barrels are physics bodies. The ammo barrel (blue bands)
  is a drive-through pickup with no solid contact (2026-12-07). Village Streets throws two barrels at once; stagger the second by
  about half a second (2026-12-16).
- **Normal car contact** (0.0.102-dev). Bots and players collide and damage each other as usual. Truck manoeuvres use the
  game's own collisions.
- **The Multiplayer mod's RANDOM map can pick Santa's Workshop.** That is intended: leave it as it is.
- **Friendly fire stays on** for now (2026-12-16). Guns and blasts hurt other players' cars as the Multiplayer mod's PvP settings
  say.
- **The train is an original steam locomotive based on the real Pere Marquette 1225** (a 2-8-4 Berkshire), not the film's.
- **The scene doesn't matter**: the track brings its own sky and weather, copied from Open World, and any OST can be played in any
  scene.
- **No dependency on another mod.** Code and assets from Open World (and later Claudeinoid) are copied in, with where they came from.
- **HalfGripTools 1.0.6** (the current release), not 2.0.
- **The RPG mod is optional** for now. Without it, guns and rams.
- **The standings board shows the Yeti's health** (with a mark at each phase gate) and the zone, in place of the standings.

## Multiplayer playtest follow-up

In the follow-up playtest, the owner joined as the guest and confirmed the barrels were visible, including the ammo barrel
with blue bands. The earlier report came from a difference in what the players called a “blue barrel.” Close the barrel color
sync report. Use “ammo barrel with blue bands” in the test notes.

In the first playtest, the guest car did not slow when passing the truck, and the owner did not recall a warning.
The follow-up addressed barrel appearance. The truck freeze and the Yeti's snow and ice effects still need guest verification.

The Multiplayer mod's [ModBus](https://github.com/4l3x4nd3r0/HalfGripMods/blob/main/mods/Multiplayer/src/ModBus.cs)
forwards the Workshop payload and sender ID. Its [RemoteCar](https://github.com/4l3x4nd3r0/HalfGripMods/blob/main/mods/Multiplayer/src/RemoteCar.cs)
carries the peer ID and supplies the host's view of the guest's car position. Workshop chooses and applies attack effects.

- [ ] **Trace snow and ice from the host's release to the guest's car.** (0.0.111-dev: a cue accepted after its release time now
  releases at once for every kind, with the guest's own lane; still to see in game.) Before, in `BossChase.ReadRoom`, only barrels got an immediate
  release when a guest accepted a cue after its release time. `BossBrain.FollowTick` emits a release only when crossing that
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

## The run

3 to 5 minutes is the target. Each combat zone is a loop the pack laps until the phase's health is gone, so a run's length depends
on the damage the pack deals. The times below are the original targets, not measurements.

| Phase | Zone | Time | Yeti | What it plays like |
|---|---|---|---|---|
| P1 | Arctic start | 0:00–0:45 | Thrower | The truck bursts out through an ice wall. Slow, single barrels in marked lanes teach dodging and attacking behind the doors. |
| P2 | North Pole | 0:45–1:35 | Thrower, harder | Faster throws, several lanes at once. Explosive barrels and barrels that apply a debuff (see Attacks). Shootable props start appearing. |
| P3 | Santa's Village | 1:35–2:25 | Blizzard | Snow cuts visibility, ice patches cut grip, brake-checks and side swipes. The doors shut while the truck attacks. |
| P4 | Santa's Workshop | 2:25–3:10 | Thief | Inside. The Yeti vanishes from view. The cars drive the workshop floor (the indoor breather) and catch the tail end of him stealing presents and driving off. |
| P5 | Workshop exit into the finale | 3:10–3:50 | Two Yetis | The roof Yeti throws frost bolts and raises ice walls and is the one to hit. The invulnerable bay Yeti cracks the door for each barrel drop and shuts it immediately. Truck attacks continue. The roof Yeti falls off when his phase HP runs out. |
| P6 | Before the Arctic exit | TBD | Bay sealed | Santa drops ammo presents. The pack attacks the truck as it rams cars and lays a short-lived ice trail. At zero HP the truck crashes and explodes. |
| P7 | Arctic exit | TBD | Beaten | The reindeer release the players just before the exit turnoff. The players drive the exit and see the train arriving at the North Pole. |

**Phase gates**: the earlier combat phases use shares of the Yeti's health. The new last fight targets the truck and ends at
zero truck HP. Between combat zones, the truck shuts its doors and sprints on the road. Reindeer gather the drivers into a pack,
fly over the map to the next zone and land together after the truck clears the grid.
The route through the Workshop interior stays under driver control. The two-Yeti fight begins at the Workshop exit once the
roof Yeti is aboard.

**Fail**: if the 6:30 combat clock runs out with health left, the Yeti gets away. Every remaining fork becomes an exit, so the
pack drives home to the finish, then the results.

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
- **Side swipe**: a car alongside the trailer gets the trailer swung into it, so attacking from the side doesn't work.
- **Brake-check** (P3, P5, P6): the truck flashes its brake lamps, then brakes hard while a human is close behind. Contact uses the
  game's own collisions.
- **Front pass**: a driver who pulls ahead of the cab in combat gets a warning, then frost and braking until the trailer is past,
  and the truck tries one ram.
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
| Ice barrel | P2–P5 | Sky-blue bands, rectangular barrel warning | Leaves an irregular ice spill on contact or when the roll ends. The spill lasts four seconds and gives 14% grip inside the visible edge. |
| Snow cloud | P3, P5 | Chest-beat, frost breath | Visibility drops for a few seconds |
| Ice slick | P3, P5 | Ground-pound on the platform | Ice patch laid behind the truck, less grip |
| Brake-check | P3, P5, P6 | Doors slam, the truck's brake lights flash | The truck brakes hard in front of the car behind |
| Side swipe | Any fight | Brake lights, the cab countersteers | The trailer swings into a car alongside (half the time, once per encounter) |
| Frost bolt, ice wall | P5 | Roof Yeti's breath and cast, road outline | A bolt frosts the view and cuts grip; a wall shatters on contact and slows the car |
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

The parts and their roles are in `CLAUDE.md` (the `src/` table).

**Multiplayer**: the host's machine is the authority on the boss's health, phase, attacks and truck position. Everything else is
worked out from the shared race clock, so every machine sees the same throw at the same moment.

**HalfGripTools 1.0.6** (owner): the current release. A port to 2.0 later follows HalfGripRefs' `docs/HalfGripTools-2.0-port.md`.

## Milestones

These are implementation milestones. The playable builds below group them for in-game testing.

1. **Scaffold**: the map entry, a flat test loop in Stadium, the grid of six with AI, one lap. Compiles with
   `tools/check.sh`. In-game checks are listed in `docs/TESTING.md`.
2. **First playable test**: the truck on its path with gap control, P1 throws with lane markers, gun hits, the shared health on the
   board, the phase gate and the sprint. This answers whether it's fun before any art goes in.
3. **P2–P3 attacks**: explosive and debuff barrels, snow cloud, ice slick, brake-check and side swipe, shootable props, timed ammo barrels.
4. **Allies and respawn**: AI teammates on the lane grid, the reindeer tow.
5. **Workshop (P4)** and **finale (P5)**, the lose ending.
6. **Multiplayer**: `BossRoom`, tested in a room of two.
7. **Art**: the Yeti sculpt and animations, the truck's build-up and doors, the locomotive, the zones' dressing.
8. **Ending and tuning**: the final truck fight and Santa resupply (P6), then the train reward (P7), the results and the 3–5 minute run target.

## Playable builds

Push finished work to the branch the owner names in the chat, and run offline checks along the way. When a build below is
playable, link the `SantasWorkshop/` folder at the checked GitHub commit and give the owner one short playthrough checklist in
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
- `tools/bosssim` (`dotnet run --project tools/bosssim -c Release`): runs `BossBrain`, the room messages and the other no-Unity
  rules against pretend packs (fast, slow, a lone player with AI, six cars, two machines) for the run time, phase timing, attacks,
  tows, drops and results.
- `dotnet run --project tools/routecheck -c Release -- legs.csv`: checks lap lengths, corner radii, clearance between roads
  outside the forks, merges and the Pole crossing, unrolled distance over many laps, the grid, the racing line, the road mesh, the
  factory hall and a forward finish crossing. `python3 tools/routecheck/plot.py legs.csv docs/chase-layout.png` draws the layout. Use the sibling `HalfGripRefs` checkout or pass `-p:GameDir=<refs>/game`.
- Model previews for the Yeti, the truck and the train, as the deer's and truck's tools render them.
- In game: one checklist in `docs/TESTING.md` per playable build. The owner or a tester runs it.

## Open questions

None now.
