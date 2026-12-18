# HalfGripSantasWorkShop

A Half Grip (Steam app 4163270, Unity, Windows) mod: **Santa's Workshop**, a point-to-point Christmas chase at night raced **cooperatively**.
Six cars (at least one player, through the Multiplayer mod; the rest AI) chase a Yeti who fights them from the back of a souped-up
tractor trailer. At the Workshop a second Yeti boards the trailer roof. When he falls the pack takes on the truck itself while Santa
drops ammo, then rolls out into the Arctic to see a steam train arrive. Part of
the owner's mod pack, `htubdawg/jMods`. Current release: see `SantasWorkshop/mod.json`.

**This file is for any agent working here (Claude, GPT/Codex or another).** Where it says "the agent", that's you. `AGENTS.md` points
here.

## Read first

1. This file, all of it.
2. `docs/HANDOFF.md`: where things stand and the next step. **Overwrite it when you stop.**
3. `docs/PLAN.md`: the design, the owner's decisions (**don't reopen them**), the milestones.
4. `docs/TESTING.md` when a build is going to the owner. `docs/archive/` holds the old logs: read it only to trace how something
   came to be.

## Always be ready for a context clear

Sessions lose their context without warning. This file and `docs/HANDOFF.md` are the only memory the next session has:

- **Update Status (below) and `docs/HANDOFF.md` in the same commit as the change.** Include what changed, what was checked and how,
  what is untested, what waits on whom, and the next step. An owner's report goes in Status as soon as it arrives, with the causes
  found, before fixing.
- **Keep Status and the handoff short.** They say where things stand now: replace what is out of date rather than appending. When
  an entry stops being current, move it to `docs/archive/status-log.md` (Status) or `docs/archive/handoff-log.md` (handoff).
- **Never leave work only in the session.** Commit and push each finished step to the branch. No uncommitted edits at the end of a turn.
  Scratch renders and decompiled code are lost: anything worth keeping goes in the repo (`docs/`, this file).
- **Write down what was learned the hard way** (game facts, causes of bugs, the owner's wishes) under *Game facts* and *Owner's
  wishes*, so a fresh session doesn't repeat a mistake or ask the same question again.

## How the mod runs

- A **source mod** for [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) **1.0.6** (BepInEx 5). At game start the loader
  compiles `SantasWorkshop/src/*.cs` with Roslyn (**C# 10**, netstandard2.1) against the game's `Assembly-CSharp.dll`, the Unity DLLs,
  BepInEx, 0Harmony and HalfGripTools. What ships is the `SantasWorkshop/` folder, installed to
  `<game>\BepInEx\HalfGripMods\SantasWorkshop\`.
- The entry point is `Mod : HalfGripMod` in `src/Mod.cs`. `ctx.PatchAll()` applies the `[HarmonyPatch]` classes.
- Loader API: HalfGripTools' `docs/WRITING_MODS.md`. What is known about the game: its `docs/GAME_NOTES.md`.
- Game DLLs and scene dumps: the private `htubdawg/HalfGripRefs` (its README gives the current game version, now **0.419**). Decompile
  with `ilspycmd` (see HalfGripRefs' `tools/README.md`).
- **Stay on HalfGripTools 1.0.6** (owner, 2026-12-03), not 2.0, until the owner says otherwise. HalfGripRefs'
  `docs/HalfGripTools-2.0-port.md` is the later port plan.

## Related repos (all `htubdawg/` unless noted)

| Repo | What it is to this mod |
|---|---|
| `HalfGripRefs` (private) | Game DLLs, BepInEx core, scene dumps. Needed for every compile. |
| `HalfGripOpenWorld` | **Source of code and assets to copy**: the sky and weather (`Sky`, `SkyPaint`, `Storms`, `StormField`, `Weather`, `WeatherView`), the tractor trailer (`tools/truck/`, `TruckMesh`, `TruckModel`, `TruckRig`, `TruckBody`), the deer (`tools/deer/`, `DeerMesh`), the gun-ray hit patch (`Deer.Shoot`), room messages (`DeerRoom`, `RailRoom`), the event race's gates and start lights (`EventRace`), the map entry (`MapEntry`). On `gpt-christmas-branch`: the sleigh (`tools/santa/`, `SantaFlyover`, `SleighHarness`, `SleighAssets`), Christmas lamps and decorations (`StreetLampMesh`, `HouseDecorationMesh`, `ChristmasMesh`). |
| `Claudeinoid` | The human sculpted with signed distance fields, and the sculpting workflow (`HANDOFF.md`), for the Yeti. **The owner gives access when the Yeti work starts. Don't ask before then.** |
| `HalfGripHelicopter` | Reference for cockpit (dash) sprites, multiplayer stand-ins (`Remote.cs`) and a `tools/preview` renderer. |
| `jMods` | The pack. `mods/` there is a mirror that a sync overwrites: **never edit it**. |
| `4l3x4nd3r0/HalfGripTools` | The loader (public). |
| `4l3x4nd3r0/HalfGripMods` | The Multiplayer mod (`mods/Multiplayer`) and the Highway mod (a map built in code inside a game scene). |

**No dependency on another mod** (owner): the game must not need Open World or anything else installed. Code or assets from another
repo are **copied** in, with a comment (or README line, for a tool) saying where each came from and at which commit, as Open World's
`tools/deer/meshtools.py` says it came from Claudeinoid. Copy what is needed, not whole systems. Strip what this track doesn't use.
Keep generated model files generated (`export_cs.py` writes them; never edit them by hand). The only optional mod is the **RPG mod**
(explosives): find it by name at run time. With it missing, everything works with guns and rams only.

## Layout

```
SantasWorkshop/            what ships (the mod folder)
  mod.json                 id "santasworkshop" (never change it), version, gameVersion, tools
  src/                     the mod's code and generated models (table below)
  textures/, arctic/, santa/, ...   PNG textures, WAV sounds and packed meshes the code loads
tools/check.sh             compile the mod against the game without the game
tools/halfgriptools-stub/  a stand-in HalfGripTools.dll for check.sh in cloud sessions (never shipped)
tools/bosssim/             offline fight checks: timing, gates, attacks, room messages, tows, drops, results (README)
tools/routecheck/          offline road, lap, junction, dressing, finale and tow checks; plot.py draws docs/chase-layout.png (README)
tools/dressing/            three.js preview of the route dressing, start and finale in Chromium
tools/yeti/                Yeti sculpt, coat atlas, rig and attack clips (Blender)
tools/trailer/             trailer rear bay and hinged doors, Blender source and C# export
tools/livery/              truck livery painter, accessories generator and preview (README)
tools/reindeer/            winter buck preview for the reindeer tow
tools/santa/               Open World sleigh source and export tool
tools/village/             village scenery kit, Blender generator and GLBs
tools/workshop/            factory dressing, editable GLB and the hall preview (hall.mjs)
tools/arctic/              breakaway ice, rail consist, station, scenery and effect generators
.github/workflows/release.yml   makes a release, only when started on purpose
docs/PLAN.md               design, owner's decisions, milestones, open questions
docs/HANDOFF.md            where things stand, next step
docs/TESTING.md            in-game checks still to run
docs/archive/              old Status, handoff, plan and testing logs (history only)
docs/*.png, *.jpg, *.gif   renders and previews, linked from the docs and tool READMEs
```

### src/ (keep this table current as files are added)

| File | Role |
|---|---|
| `Mod.cs` | Config (`Map.TestMode`, `Yeti.HealthScale`, `Debug.VerboseLog`), mod and scene lifetime |
| `MapEntry.cs` | Registers the map, controls test selection and routes it to Stadium |
| `Track.cs` | Builds the replacement course and connects it to Stadium's race systems |
| `CourseLayout.cs` | The roads: four loops with their own character, the connectors, merges, finish and hall spot (no Unity types) |
| `LoopCourse.cs` | The driven course as it grows lap by lap: unrolled distance, lap or exit at each fork, lap-aware projection |
| `TestRoute.cs` | Grid, road meshes, finish stripe and Stadium's racing line built from the layout |
| `PointToPoint.cs` | Workshop-only open path sampling, race progress and AI braking after the finish |
| `MiniMapCompatibility.cs` | Keeps the Workshop route open in the optional MiniMap GPS and screen map |
| `BossBrain.cs` | Chase speed, attack schedule, shared health and zone gates without Unity dependencies |
| `BossChase.cs` | Scene lifetime, pack sampling, gun and ram damage, stock HUD hooks; solo, room host or follower role |
| `BossRoom.cs` | Room messages for the fight: host state ticks, attack cues, the barrel's body, its takes and holder (`BarrelHold`), hit, gift and ammo claims, Hello (no Unity types) |
| `BodyPlayback.cs` | Open World's playback of a physics body another machine holds (its `TrafficRoom.Playback`): the barrel's copy where it isn't held (no Unity types) |
| `CarPace.cs` | AI allies' top speed and cornering limits from their car stats (no Unity types) |
| `TrailerGuide.cs` | The fifth wheel's bounded yaw spring and damper (no Unity types) |
| `BossTruck.cs` | Truck path pose, articulated collision bodies, rear door, hit volumes and skinned Yeti |
| `TruckHitch.cs` | Physical fifth wheel and tandem grip, hitch limits and follower playback |
| `WorkshopAllies.cs` | AI formation, traffic spacing, barrel avoidance, ammo collection and rear-bay shots |
| `DressingPlan.cs` | Every scenery piece along the roads, by zone theme, fitted clear of the roads, grid, gifts and hall (no Unity types) |
| `CourseWallPlan.cs`, `CourseWalls.cs` | Joined road boundaries at Village Streets and Frozen Lake, with smooth collision and scenery-themed faces |
| `RouteDressing.cs` | Builds the dressing plan from the kits, with box colliders (a mesh collider for the factory front); the street lamps as one batched mesh |
| `StreetLampMesh.cs` | Open World's decorated street lamp (post, wreath, ribbon, bulbs), managed maths so the route check can build it |
| `VillageAssets.cs`, `VillageModels.cs`, `ArcticModels.cs` | Shared scenery library and packed mesh data for the Village and Arctic |
| `BerkshireConsist.cs` | Rail-relative locomotive, tender and coaches with independent car poses and distance-driven wheel motion |
| `SleighAssets.cs`, `SleighHarness.cs`, `SleighRig.cs` | Sleigh assets, five-buck rig, reins and harness |
| `PackedMesh.cs` | Shared reader for compact truck, Yeti and village mesh data |
| `FinaleTimeline.cs` | Where the train stops, its approach and braking, and the sleigh's sampled flight line (no Unity types) |
| `TruckFinaleRules.cs`, `TruckFinaleScene.cs`, `TruckIceSurface.cs` | P6 resupply, gift pickups, and the growing ice trail clipped to the road |
| `ArcticFinale.cs` | The Arctic exit's reward: the train runs in and stands at the station, the sleigh sweeps in behind it |
| `IceWallPlan.cs` | The Arctic start's ice wall: where it stands, when it breaks and each fragment's flight (no Unity types) |
| `ArcticStart.cs` | Builds the ice wall and bursts it as the truck reaches it, with its crack and landing thuds; the aurora ribbon round the camera over the Arctic roads |
| `WorkshopProps.cs` | Shootable gift stacks and debris that slows the truck |
| `WorkshopStage.cs`, `WorkshopStageLayout.cs`, `WorkshopDressingModels.cs` | Drive-through factory, scenery, conveyor and the Yeti's present grab |
| `WorkshopHall.cs` | The Toy Works hall's shell as boxes: timber gable roof, walls, windows, garlands, bunting, lanterns (no Unity types) |
| `WorkshopRescue.cs`, `TowRules.cs` | Player and AI wreck recovery, whole-pack phase tows and synchronized driving handoff |
| `TowClearance.cs` | Fits the visible bucks over nearby cars using chassis bounds and relative motion |
| `RoomTowVelocity.cs` | In a room, makes the Multiplayer mod send a towed car's tow velocity, so other machines' stand-ins move smoothly |
| `RoomWrecks.cs` | In a room, hands this machine's wrecked driver from the Multiplayer mod's wreck rule to the reindeer |
| `WorkshopRoomRules.cs` | Fills the Workshop's six-car room grid with armed Hardcore, Late Run bots before Multiplayer sends its start packet |
| `ReindeerTeam.cs`, `DeerModel.cs` | Winter buck rig, traces, gallop and fly-off |
| `BossModel.cs` | Generated truck meshes, Yeti skinning data and sampled throw clips |
| `TruckAccessories.cs` | Generated stacks, roof horns, plow and trailer bulbs (`tools/livery/accessories.py`) |
| `ChasePath.cs` | Unity view of `LoopCourse`: signed distance from the start and sampling along the driven road |
| `RouteGuidance.cs` | Cockpit direction arrow and barricades driven by the shared fork decisions |
| `ChaseBarrel.cs` | Physical attack barrels (one body in a room, taken by the machine about to touch it; solid kinematic copies elsewhere), timed ammo rollouts and blast warnings |
| `BarrelAmmo.cs` | Partial refills in the equipped gun's stock rack |
| `BarrelRules.cs` | Lane and blast dimensions, pickup reach and refill limits, Open World's contact sweep (`Sweeps`) |
| `ChaseEffects.cs` | Blast particles, snow visibility and temporary slicks |
| `Rng.cs` | Seeded barrel selection |
| `IceSpill.cs` | The ice barrel's irregular spill: one triangle fan in road-local units for both the mesh and the grip check (no Unity types) |
| `LakeScenery.cs` | The visible ice inside the Frozen Lake circuit, inset from the road and shoulder |
| `PhaseFlight.cs` | Each car's own phase-tow path: paced by distance to a common arrival, lifted only where paths cross (no Unity types) |
| `ShotSurface.cs` | Tests gun rays against the posed trailer, doors and Yetis without moving the driving colliders |
| `VillageFacade.cs` | Joined Christmas shopfronts and courtyards along the clipped road edge of Village Streets and Frozen Lake |
| `YetiHitPuff.cs` | Open World's red hit puff on accepted Yeti hits |
| `RpgBlasts.cs` | The optional RPG mod's rockets (by name): burst at the truck's open rear, blast the Yeti, capped at a shotgun load's damage |
| `RunStats.cs` | The results: per car damage, dodges, respawns, time; medals by time (no Unity types) |
| `WorkshopResults.cs`, `RoomResults.cs` | Fill the game's solo race summary and the Multiplayer lobby's existing results table |
| `RoofMagic.cs` | The finale's roof Yeti's ice magic: frost bolts at a lane and short ice walls behind the truck |
| `Threat.cs` | Whom each attack aims at: half the time the human who hurt the Yeti most in 20 s, else spread, never twice running (no Unity types) |

Code with no Unity types goes in its own files, so an offline sim in `tools/` can compile and run it (as Open World's `deersim`,
`railsim`, `trafficsim` do).

## Rules that matter

- **The owner's decisions in `docs/PLAN.md` stand.** Don't reopen them. If one seems not to work, say why and ask; don't change it on
  your own.
- **Same fight for everybody in a room.** The room's host is the authority on the boss: health, phase, attacks, the truck's place on its
  path, projectiles. Other machines send their hits to the host and the host decides them (the pattern of Open World's `DeerRoom`:
  claims, the host settles, a Hello for late joiners). What can be worked out from the shared race clock and the room seed is worked out,
  not sent. The CFG health scale is read once by the machine running the encounter and applies to the shared fight.
- **Determinism** where machines compute the same thing on their own (attack schedules from a seed, paths): only `+ - * /`,
  `Math.Floor`, `Math.Sqrt`, `Math.Abs` and a copied `DetMath`/`Rng` (Open World's). Never `System.Random`, `UnityEngine.Random`,
  `Math.Sin`/`Cos`/`Exp`/`Pow` in those parts. Break every tie by index. No walking a dictionary or set in them.
- **Units**: game units, about 3.3 to a real metre (a car about 14 long, a lane about 11). Size things at real scale through that. Text a
  player reads gives real distances or says "units", never units called metres.
- **Keys**: every key goes through `ctx.Keys.Add(key, label, section, shown)` in `Mod.Load` (listed and rebindable in Settings >
  Controls), read with `ModKey.Down`/`Held`. Never a `ConfigEntry<KeyCode>` or raw `Input`. Avoid the game's keys (F1, F3, F4, F6,
  **F8 bug report**, F9, F10, F12). `Add` returns null if taken: check.
- Do not invent an `ObjectiveKind` (a saved run with one is deleted).
- **Never ship a `.dll`, `.exe` or other program file** in `SantasWorkshop/` (the installer refuses such mods). Assets are source,
  generated C# (like `TruckModel.cs`), PNG textures and WAV sounds.
- C# 10 and netstandard2.1 APIs only. Native Unity maths (`Quaternion.Euler`, `AngleAxis`) throws in offline tools: keep shared geometry
  code to managed maths.
- **Style**: tabs, `///` summaries that explain *why*, `Mod.Info(...)` for detail lines (only with `Debug.VerboseLog`),
  `Mod.Log.LogWarning` and a try/catch around risky scene work. A failure logs once, cleans up what it half built and doesn't retry
  every frame.
- **Pixel look**: flat palette colours, point filtering, pixel-art textures painted in code or by the tools, like the game and Open
  World. No smooth filtered textures.
- **Look at art before handing it over**: every model or sprite change is rendered by the tool that builds it and the picture looked
  at (and sent to the owner with the reply). Things sent out without being looked at were wrong in the Helicopter twice.
- **Versions**: bump `version` in `SantasWorkshop/mod.json` for each new installable playtest or release and keep the
  README's `Version **x.y.z**` and
  `Loaded Santa's Workshop x.y.z` lines in step. `gameVersion` is the current game (HalfGripRefs' README), `tools` is `1.0.6`.

## Game facts (found in the scene dumps and decompiled code; add to this)

- **Cockpit**: the world camera is the car's own `Main Camera` (tag MainCamera) at `CarBodyPivot/Head`. The dash (dials, wheel,
  shifter, hand) is a separate overlay: sprites on the INTERIOR layer, far from the car, drawn by `InteriorCamera` over the world.
  Dash sprites draw in **sorting order first**, depth only after: a part meant to be behind another needs a lower sorting order.
- **The two small round lights above the shifter** are `CarInterior/DollarSign` (`MoneyIndicator`) and
  `CarInterior/EnemyTargetingLED` (`EnemyTargetingIndicator`): each a dark socket sprite with a blinking one over it.
- The board at the top right (standings, lap) is the game's. In this track it shows the Yeti's health and the zone (owner).
- `AmmoDrop` emits `AmmoPickedUp`, which calls `MagazineManager.Grant`. The underlying `SpawnEntities(int)` refuses the entire
  request when it exceeds `Room`. Cap the request in ammo entities before calling it so a single spare slot can be refilled.
  The pump shotgun's separate `shellHolder` holds loose shells. `AreaBlast.Apply` resolves a blast once against each car in range.
- Guns are prebuilt in `CarInterior` and switched by `GunLoadoutActivator` from `PlayerStats.gun`. Open World tests gun shots against
  deer in code from a patch on the gun's ray (`Deer.cs`, `Shoot`): use the same approach for the Yeti.
- `RearViewCamera` (the mirror) sits by the head looking back.
- **Multiplayer** (the Multiplayer mod, `4l3x4nd3r0/HalfGripMods`, `mods/Multiplayer`): another player's car is a stand-in (an enemy
  car from the game's prefab, kinematic, dressed by paint only). No loadout is sent. Anything this mod builds or decides has to be sent
  by this mod itself (`ctx.Net`, channel = mod id). Its classes are internal: patch or read them by name, as Open World's
  `MultiplayerLink.cs` and the Helicopter's `Remote.cs` do.
- Unity's front faces are clockwise. See-through materials: use the game's `Universal Render Pipeline/2D/Sprite-Unlit-Default` (a
  transparent URP Lit variant may be stripped from the build).
- A mesh made in code and given to a `MeshCollider` must stay readable: `UploadMeshData(true)` (what `PackedMesh.ReadMesh` does
  unless `keepReadable`) drops the CPU copy Unity needs to build collision. Box colliders don't care.
- No shader can be compiled at run time: textures are made in code instead (Open World's `Sky.cs`, `RoadMesh`).
- Maps: `RunConfig.maps` lists them (HalfGripRefs' `scenedumps/0.419/maps.txt`). Open World adds its map as a copy of an existing entry
  with its own track index (`MapEntry.cs`). Which game scene the track is built in doesn't matter (owner): it brings its own sky and
  weather (copied from Open World) and any OST can be played in any scene.

- **Multiplayer room races** (Multiplayer mod at `47d3bab`): the host's race clock (`TrackManager.TimeSinceRaceStart`) is shared,
  each client's corrected once a second (`ClockSync`), and the countdown waits for the host. A player who crosses the line keeps
  the race scene: the room's `TrackManager.endRaceInstead` (`RaceSync.LocalRaceEnded`) resets `GameManager.raceOver` to false
  ("keep driving until the host ends the race"), but the game's `EndAfterFinishLine` has already called `RaceTracker.Finish()`,
  so `RaceTracker.Ended` stays true. The host ends the race once every player is finished or out (AI get up to 90 s more); a host
  who leaves ends the room for everyone ("The host left the room."). AI cars are real only on the host;
  clients get kinematic stand-ins for them. Every other human's car is a stand-in too, and **all stand-ins sit in
  `manager.Enemies`** with a `RemoteCar` component (internal: `GetComponent("RemoteCar")`, its `IsAi` and `PeerId` fields). The
  Multiplayer mod routes damage done to a stand-in (`EnemyController.TakeDamage`, `AreaBlast`) to its owner, so a blast run on two
  machines hurts twice. HalfGripTools' `ModNet.OnReceive` calls back on the main thread; `SendToHost` sends nothing on the host.
- **Multiplayer, read in its source** (1.1.1 at `47d3bab`, 2026-12-16; read the source, don't guess):
  - A room admits only players whose combined mod checksum matches the host's (`Checksums.cs`): every player has the same mods and
    the same build of this one.
  - Damage to a human's stand-in from `TakeDamage` with `byPlayer` true (not a crash) is scaled by the room's PvP setting for its
    kind (`Gun`, `Explosion`, `Item` default 0.5; `Ram` 1) and sent to the owner (`Combat.RouteDamage`). Damage to an AI stand-in
    goes to the host. `AreaBlast.Apply(…, BlastSource.World)` passes `byPlayer: true`, so a world blast on the host reaches a guest
    at the PvP rate. To hurt every car fully, each machine applies the blast to the cars it drives.
  - RANDOM picks from `RunConfig.maps` (`Room.StartRace`, `Garage.Maps()`), which includes the Workshop's map entry. That is
    intended (owner): RANDOM may pick Santa's Workshop.
  - `ModBus` sends straight to peers over Steam P2P (reliable or unreliable-no-delay); a sender doesn't get its own message.
    Channel names are at most 60 characters.
  - A leaving peer's stand-in is destroyed (`RaceSync.PeerLeft`). Players past six seats spectate with their car hidden. Time
    never pauses in a room (`Pause.cs`).

- **Car speed and grip** (0.419 decompile, `CarControllerNew.FixedUpdate`, `CarLink.Engine`, `EnemyController.AccelInGear`):
  top speed is the redline in top gear, `speedMultiplier / topRatio` (default 100 units/s with ratios 3.2–1.0); drag
  `airDrag × v² / 10000` and rolling about `1 + rollingFriction / 100` units/s² barely bite below it. Forward pull is
  `torqueCurve(v × ratio / speedMultiplier) × ratio × engineAccel` units/s² in the best gear. Sideways grip is `2 × tireGrip`
  units/s² (40 by default), raised by downforce (`downForce × v² / 10000` of extra weight) and scaled by
  `weatherHandling.Apply(surface)`. Players' figures go through `Stats.Get(Stat.TopSpeed/EnginePower/FrontTireGrip/RearTireGrip/
  DownForce, …)` on `PlayerStats.carStats`; AI use their `carController.carStats` (× `EnemyController.accelMultiplier`).
  The car's `frontTireGrip`/`rearTireGrip` properties include this mod's ice patch: read `Stats.Get` for the real figure.

- Stadium's `TrackManager.Awake` caches five AI grid transforms. Its `Start` prepares the race, spawns one AI per cached
  transform and starts the countdown. Move the existing transforms and replace the lap and AI paths in the scene-load callback.
- The stock `PathManager` samples a closing segment and `LapManager` finishes on a sample-index wrap. Workshop hooks use open samples,
  signed distance from the grid stripe, and an in-road forward crossing at the separate Arctic exit. The stock results screen
  reads the completed duration from the leaderboard.

- **Shared physics objects in a room** (owner, 2026-12-05: "we literally have this problem solved in the open world"): one machine holds
  the body and sends its states about 15 a second unreliably; every other machine draws a kinematic copy played back a little behind
  (Open World's `TrafficRoom.State`/`Playback`, `TrafficStandIns.cs`), **solid** (kinematic: it pushes and is met as a stand-in car is),
  and a machine whose car, swept 0.3 s along its velocity, is about to touch a copy takes the body a moment before (Open World's contact
  physics, `TrafficPhysics.Contact`/`Sweeps`: the owner, "the parked cars have collision detectors"), so every car meets a real body.
  Look in Open World for the room pattern before inventing one (deer: `DeerRoom`, rails: `RailRoom`, bodies: `TrafficStandIns`).

## Owner's wishes

- Co-op chase, not a race. One point-to-point run, 3 to 5 minutes, at night, very Christmassy.
- Keep the gameplay simple and readable: the owner turned down turrets, catapults and a stance or "tire mode" switch. Telegraph with
  animation and effects on the Yeti and truck and with road warnings. The owner dropped the cockpit attack lights on 2026-12-05.
- The train is an original steam locomotive based on the real **Pere Marquette 1225**, not the film's Polar Express.
- No late joiners mid-race (2026-12-04): only clients that finish loading at different times. Sync for that, not for joins.
- A loop per zone, each a unique mini track with its own personality, never a basic circle (2026-12-04).
- Ask for in-game feedback on playable builds only. The owner wants to try a complete gameplay loop in one sitting (2026-12-04).
- Friendly fire stays on for now (2026-12-16): guns and blasts hurting other players is intended.
- **Multiplayer only for the first release** (2026-12-18): solo isn't tested or supported; `[Map] TestMode` stays as a development
  switch. `[Truck] CruiseSpeed` keeps no upper limit, and the two small unused images (`arctic/snow.png`, `santa/nose-halo.png`)
  stay in the folder (owner).

## Checking changes

Cloud session setup: the repos side by side in `/home/user` (`HalfGripRefs` with capitals, this repo, and Open World cloned read-only
for reference). .NET 8 SDK and Python 3 are there. Chromium and Playwright are preinstalled for renders.

- **Review the diff for notes-only and documentation-only changes.** Skip compilation for these edits.
- **Compile before pushing code or build changes (zero errors is the bar)**, against the game with the stand-in HalfGripTools:
  ```bash
  dotnet build tools/halfgriptools-stub -c Release -o /tmp/hgt -p:GameDir=/home/user/HalfGripRefs/game
  tools/check.sh /home/user/HalfGripRefs/game /tmp/hgt/HalfGripTools.dll
  ```
  When the mod uses a HalfGripTools member the stub lacks, add it to the stub with the signature copied from HalfGripTools 1.0.6's
  source. If the real HalfGripTools can be built (`dotnet build HalfGripTools/HalfGripTools.csproj -c Release -p:GameDir=<refs>/game`),
  check against it too and say so.
- Members named by string (Harmony targets, `AccessTools`, `Traverse`) aren't checked by a compile: check them in the decompile.
- Run both offline checks after code changes and say which ran:
  ```bash
  dotnet run --project tools/bosssim -c Release
  dotnet run --project tools/routecheck -c Release
  ```
  Renders as their tools' READMEs say, for any art change.
- **In game**: only the owner or a tester can run it. Collect in-game checks in `docs/TESTING.md` as the work lands.
  Once a playable build is ready, link the `SantasWorkshop/` folder at the checked GitHub commit and give the owner one
  short checklist. ZIP packaging is part of the formal release workflow. With `Debug.VerboseLog=true` the log is `BepInEx\LogOutput.log`.

## Releases

When the owner asks for a release, use the checked build's version if it has no release tag. Give new builds a new version and
update `mod.json` and the README together. A release version is plain `x.y.z`: the workflow refuses `-dev`, so drop the suffix.
Once the owner has merged the pull request to `main`, start `.github/workflows/release.yml` (workflow_dispatch on `main`), then
check the run finished and the release exists. It tags `v<version>` and makes "Version <version>" with `SantasWorkshop.zip`. It fails
if that version is already tagged or the README's differs. It doesn't compile (no game DLLs there): run `tools/check.sh` before the PR. jMods picks the release up by itself.

## Working with the owner

- **The owner names the work branch in the chat.** Don't write a branch name into the docs. The owner requests and merges pull
  requests; never push to `main`.
- Do the work yourself: the owner doesn't want subagents (2026-12-16).
- Plain words. Say "the mod", not "Santa", for this mod's code. Explain a mechanism in game terms rather than with code jargon, and
  number points in one sequence through a reply.
- Keep commits focused and group them into the playable builds in `docs/PLAN.md` for owner testing.
- Never tell the owner about the session's local branches or how the checkout was set up: sort it out quietly.
- If you lack access to something (a repo, a host, a tool, game files), ask the owner for it. Don't try workarounds.
- Discussion first when the owner says "discussion only": no code, no commits.

## Status (keep current)

Short and current. Older entries are in [docs/archive/status-log.md](docs/archive/status-log.md).

**Released 0.0.111** (room protocol 40), the first release (v0.0.111, 2026-12-18). The whole run plays: six zones, two Yetis, the final truck fight with Santa's drops, the
Arctic exit with the train, and results.

**Multiplayer.** The owner has played host and guest. The barrels show on the guest, including the ammo barrel with blue bands.
Still unconfirmed on a guest: the front-pass freeze and the Yeti's snow and ice effects ([plan](docs/PLAN.md#multiplayer-playtest-follow-up)).

**Audit fixes (0.0.109-dev, 2026-12-16).** The six fixes agreed after the audit: one taker per ammo barrel (the host names the
winner), explosive barrel damage applied by each machine to its own cars (guests had taken only the PvP share), Village barrel
pairs staggered by half a second, the physics step's parts guarded, the whiteout lifted at the race's end, and room messages
read one at a time. 0.419 compile (0 warnings, 0 errors), `tools/bosssim` and `tools/routecheck` passed. Not run in game. Details
in [HANDOFF.md](docs/HANDOFF.md#audit-fixes-00109-dev), live checks in [TESTING.md](docs/TESTING.md#audit-fixes-00109-dev).

**Tow jitter and the slow final tow (0.0.110-dev, 2026-12-16).** The owner's older reports: guests see jerky reindeer tows, and the
final tow is very slow unless the truck dies near the exit. Cause found for the jitter (likely, not proven in game): a towed car's body
is kinematic and moved by script, and the Multiplayer mod sends `rb.linearVelocity` for it; the stand-ins on other machines extrapolate
from that velocity between its 20-a-second updates, so a wrong one makes them lurch. `RoomTowVelocity` rewrites the mod's two senders
(`RaceSync.SendState`, `SendAi`) to send the tow's own velocity. Compiled (0 warnings, 0 errors); not run in game. The final tow:
0.0.108 only stopped a straggler from slowing the pack. The tow still follows the rest of the lap at 170 units/s
(`TowRules.RewardCruiseTime`), so a truck destroyed just past the Arctic exit turnoff means a tow of about 29 s. The owner chose to
leave it as it is for now (2026-12-16).

**Release audit (0.0.111-dev, 2026-12-18).** The owner will release the mod unfinished, multiplayer only; their testing looks fine.
Two fixes: the factory front had most likely no collision (its mesh was locked before the collider read it; now kept readable), and
a guest's late snow, slick, frost bolt or ice wall cue now lands instead of only warning. Patch names, assets and shipped files
checked. 0.419 compile (0 warnings, 0 errors), `tools/bosssim` and `tools/routecheck` passed. Not run in game. README reworded as an
early multiplayer-only release. Merged (htubdawg/HalfGripSantasWorkShop#3) and released as v0.0.111. Added to the jMods pack by
htubdawg/jMods#9 (merged; the next sync brings it in) ([handoff](docs/HANDOFF.md#release-audit-00111-dev-2026-12-18)).

**Owner tests next:** the factory front's collision ([checklist](docs/TESTING.md#factory-front-collision)).

**Docs cleanup (2026-12-16).** History moved to `docs/archive/`, the owner's decisions gathered in PLAN, the handoff rewritten,
branch names taken out of the docs. Docs only: diff reviewed, no compile.
