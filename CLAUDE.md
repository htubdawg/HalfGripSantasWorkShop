# HalfGripSantasWorkShop

A Half Grip (Steam app 4163270, Unity, Windows) mod: **Santa's Workshop**, a point-to-point Christmas chase at night raced **cooperatively**.
Six cars (at least one player, through the Multiplayer mod; the rest AI) chase a Yeti who fights them from the back of a souped-up
tractor trailer, take on the truck after Santa resupplies the pack, then roll out into the Arctic to see a steam train arrive. Part of
the owner's mod pack, `htubdawg/jMods`. Current release: see `SantasWorkshop/mod.json`.

**This file is for any agent working here (Claude, GPT/Codex or another).** Where it says "the agent", that's you. `AGENTS.md` points
here.

## Read first

1. This file, all of it.
2. `docs/HANDOFF.md`: where things stand and the next step. **Overwrite it when you stop.**
3. `docs/PLAN.md`: the design, the owner's decisions (**don't reopen them**), the milestones.

## Always be ready for a context clear

Sessions lose their context without warning. This file and `docs/HANDOFF.md` are the only memory the next session has:

- **Update Status (below) and `docs/HANDOFF.md` in the same commit as the change.** Include what changed, what was checked and how,
  what is untested, what waits on whom, and the next step. An owner's report goes in Status as soon as it arrives, with the causes
  found, before fixing.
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
  src/                     entry point, map registration and generated test course
tools/yeti/                Yeti sculpt, coat atlas and authored attack clips
tools/trailer/             Trailer rear bay, hinged doors, Blender source and GLB export
tools/livery/              truck livery painter (paint.py), accessories generator (accessories.py), preview (preview.py)
tools/village/             Unplaced village scenery, Blender generator and individual GLBs
tools/workshop/            Drive-through factory dressing, editable GLB, cockpit renders and the hall preview (hall.mjs)
tools/arctic/              Breakaway ice, rail consist, station, scenery and effect generators
tools/santa/               Reviewed Open World sleigh source and export tool
tools/check.sh             compile the mod against the game without the game
tools/bosssim/             offline chase timing, pack gap and phase gate checks
tools/routecheck/          offline loop, junction, lap, lane, finish and dressing checks; plot.py draws docs/chase-layout.png
tools/dressing/            three.js preview of the route dressing, start and finale in Chromium (render.mjs, views*.json)
tools/halfgriptools-stub/  a stand-in HalfGripTools.dll for check.sh in cloud sessions (never shipped)
.github/workflows/release.yml   makes a release, only when started on purpose
docs/PLAN.md               design, owner's decisions, milestones
docs/HANDOFF.md            where things stand, next step
docs/TESTING.md            in-game checks for each playable build
docs/test-course.png       rendered scaffold loop and starting grid
docs/chase-layout.png      the loop-per-zone layout, forks and zone starts
docs/route-dressing.jpg    driver's-eye and overview renders of the set dressing
docs/street-lamps.jpg      the decorated street lamps along the Pole and Village kerbs
docs/arctic-finale.jpg     the standing train at the station and the sleigh's line, from the road
docs/arctic-start.jpg      the ice wall from the back row, its burst at 0.2, 0.6 and 3 s, and the aurora from the grid
docs/yeti-preview.jpg      front, back, profile and face views of the Yeti
docs/yeti-throws-preview.jpg   throw wind-ups and releases through the open left leaf
docs/truck-livery.png      the livery and accessories, full and 4x pixelated
docs/trailer-preview.jpg   the assembled truck and open, empty and closed views of its rear
docs/workshop-hall.jpg     the Toy Works hall from the road, the aisle, the factory windows, the roof and outside
docs/results-card.png      a mock of the per-car results card (tools/dressing/results-card-mock.html)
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
| `RpgBlasts.cs` | The optional RPG mod's rockets (by name): burst at the truck's open rear, blast the Yeti, capped at a shotgun load's damage |
| `RunStats.cs` | The results: per car damage, dodges, respawns, time; medals by time (no Unity types) |
| `WorkshopResults.cs`, `RoomResults.cs` | Fill the game's solo race summary and the Multiplayer lobby's existing results table |
| `RoofMagic.cs` | The finale's roof Yeti's ice magic: frost bolts at a lane and short ice walls behind the truck |
| `Threat.cs` | Whom each attack aims at: half the time the human who hurt the Yeti most in 20 s, else spread, never twice running (no Unity types) |

The planned parts and their roles are in `docs/PLAN.md` ("How it will be built"). Code with no Unity types goes in its own files, so
an offline sim in `tools/` can compile and run it (as Open World's `deersim`, `railsim`, `trafficsim` do).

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
  `manager.Enemies`** with a `RemoteCar` component (internal: `GetComponent("RemoteCar")`, its `IsAi` field). The Multiplayer mod
  routes damage done to a stand-in (`EnemyController.TakeDamage`, `AreaBlast`) to its owner, so a blast run on two machines hurts
  twice. HalfGripTools' `ModNet.OnReceive` calls back on the main thread; `SendToHost` sends nothing on the host.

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
- Offline sims and renders in `tools/` as they are added (see `docs/PLAN.md`, Checks). Say which ran.
- **In game**: only the owner or a tester can run it. Collect in-game checks in `docs/TESTING.md` as the work lands.
  Once a playable build is ready, link the `SantasWorkshop/` folder at the checked GitHub commit and give the owner one
  short checklist. ZIP packaging is part of the formal release workflow. With `Debug.VerboseLog=true` the log is `BepInEx\LogOutput.log`.

## Releases

When the owner asks for a release, use the checked build's version if it has no release tag. Give new builds a new version and
update `mod.json` and the README together. Once the owner has merged the pull request to
`main`, start `.github/workflows/release.yml` (workflow_dispatch on `main`), then check the run finished and the release exists. It
tags `v<version>` and makes "Version <version>" with `SantasWorkshop.zip`. It fails if that version is already tagged or the README's
differs. It doesn't compile (no game DLLs there): run `tools/check.sh` before the PR. jMods picks the release up by itself.

## Working with the owner

- Push track work to `gpt-branch-two` (owner, 2026-12-05). The owner requests and merges pull requests.
- Keep commits focused and group them into the playable builds in `docs/PLAN.md` for owner testing.
- Never tell the owner about the session's local branches or how the checkout was set up: sort it out quietly.
- If you lack access to something (a repo, a host, a tool, game files), ask the owner for it. Don't try workarounds.
- Discussion first when the owner says "discussion only": no code, no commits.

## Status (keep current)

**Multiplayer playtest follow-up.** The owner joined as guest and confirmed the barrels were visible, including the
ammo barrel with blue bands. The earlier report came from a difference in what players called a “blue barrel.”
The barrel color sync report is closed. The truck's front-pass freeze and the Yeti's snow and ice effects still need
guest verification. Add the targeted debug events in the [plan](docs/PLAN.md#multiplayer-playtest-follow-up) before
the next [two-human test](docs/TESTING.md#multiplayer-barrels-and-freeze).

**Truck freeze, reindeer tow and ammo icon (0.0.108-dev).** The owner reported another guest overtake, intermittent slow
Arctic exit tows and jitter in guest tows, and asked for an ammo icon. The truck now uses the same front-pass ram in both fights
and measures the physical lead on a shared loop. A guest can accept an active ram after becoming eligible. Arctic cruise timing
starts at the head of the formation and its minimum is four seconds. Towed rigidbodies interpolate, and guests ease tow clock
corrections. The [ammo stencil](docs/ammo-barrel-icon.jpg) is visible through the fuse flash. Both 0.419 compiles and the boss simulator
passed, including final-fight freeze, lap seams and the reward cruise timing. Room protocol stays 39.
See the [live checks](docs/TESTING.md#truck-freeze-reindeer-tow-and-ammo-icon-00108-dev).

**Repeating Santa drops (0.0.107-dev).** The owner changed the resupply to the ¼ and ¾ marks of every lap while the
truck fight is active. Each wave has three presents, one per lane. The first lap keeps its existing start reference.
The host tracks live waves separately and sends their times and pickup state. Gift IDs stay distinct across laps, so
a late claim or receipt refers to its original gift. Both 0.419 compiles and the boss sim passed, including three laps
of drops, expiry, pickup receipts, room snapshots and stopping at truck destruction. Room protocol is 39.
See the [live checks](docs/TESTING.md#repeating-santa-drops-00107-dev).

**Tow tachometer and final truck (0.0.106-dev).** The owner reported incorrect tachometer readings while being towed
and asked for more final-phase HP and confirmation of Santa's drops. In 0.419, `CarLink.Engine` and `MatchRevs` use
chassis speed to set RPM. During a tow they now read the same free-wheel estimate as the speedometer. The CVT uses
that input for its ratio, and the stock neutral throttle response still drives RPM in neutral. The final truck's base
durability is 36 HP, up from 24, with the existing field and health scaling. The boss sim confirmed the three distance-based
waves of three presents and their shared room state. Both 0.419 compiles and the boss sim passed. Room protocol stays 38.
See the [live checks](docs/TESTING.md#tow-tachometer-and-final-truck-00106-dev).

**Village barrels, HUD and results (0.0.105-dev).** The owner asked for paired Village Streets barrel throws, the
overflowing dash text shown during the North Pole tow, a 6:30 escape clock, and accurate bot damage. The usual primary
selection now has an independent second draw for Village barrel attacks. Both launch on the same cue in separate lanes,
with separate body ownership, fuses, pickups, blasts and spills. The Workshop board had bypassed the stock text fitting.
It now fits each line to the stock board width, uses short tow and zone labels, and shows the countdown in minutes and
seconds. Results credit the durability actually removed before a health gate or target change, with one decimal place.
Both Half Grip 0.419 compiles, the boss sim, and routecheck passed. The sim covered mixed and matching pairs, the shared
release clock, independent room ownership and damage capped at the gates. Room protocol is 38.
See the [live checks](docs/TESTING.md#village-barrels-hud-and-results-00105-dev).

**Combat timer, roof barrier and ammo blast (0.0.104-dev).** The owner requested 6:15 of combat, a protected orb and snow
cast for the roof Yeti's barrier, ammo blast damage, and truck ice that grows from half its original width. The barrier starts at half the
Yeti's health, reveals during the cast and stays up afterward. The ammo fuse previously ran damage only on the barrel
holder. Stock `AreaBlast` searches the cars in that machine's physics scene. The host now confirms the ammo blast and each
machine damages the cars it drives. The final strip grows from 4.4 to 29.3 units across in 60 seconds. Rendering and grip use
the same ice triangles, clipped against the asphalt. Reviewed the [offline geometry preview](docs/truck-ice-preview.jpg).
Both Half Grip 0.419 compiles, the boss sim, and routecheck passed. Room protocol is 37. Live visuals and blast damage
remain to be checked in the game. See the [live checks](docs/TESTING.md#combat-timer-roof-barrier-and-ammo-blast-00104-dev).

**Ammo barrel pickup (0.0.103-dev).** The blue barrel shared the offensive barrels' solid capsule. At the owner's request
it now rolls along the road with its collider disabled. Swept pickup checks, gun claims, and the timed explosion remain.
Both compiles and the boss simulation passed. See the [live checks](docs/TESTING.md#ammo-barrel-pickup-00103-dev).

**Normal car contact (0.0.102-dev).** The owner asked to remove the bot–player collision override. Normal contact and
damage are restored. Bots still brake earlier and give players more room during lane changes. Deployable road walls shatter
and leave 60% of horizontal speed. The possible solo campaign Finale is recorded in [PLAN.md](docs/PLAN.md#how-it-will-be-built).
Both compiles and the boss simulation passed. See the [live checks](docs/TESTING.md#ice-wall-and-friendly-traffic-00102-dev).

**Frozen Lake waterfront (0.0.100-dev).** The owner approved the Village Streets render and asked to open up Frozen Lake
while keeping the same village concept. The land side has joined lodges and shops in slate, teal, and cedar. The lake side
uses a low stone curb and rail with scattered lantern posts and short timber piers. The inset visible ice fills the inside of
the loop with blue facets and cracks, and the scenery scatter skips the lake interior. Routecheck found 166 low waterfront
sections, intact junctions, and clearance between the decorative ice and every road. Both 0.419 compiles and the boss sim passed.
See the [road-level render](docs/frozen-lake-waterfront.jpg) and [live checklist](docs/TESTING.md#frozen-lake-waterfront-00100-dev).

**Christmas village frontage (0.0.99-dev).** The owner asked for a continuous backlot-style Christmas village along
Village Streets and Frozen Lake, with short walls and fenced yards between shops. The generated facade modules join the
clipped road edge through bends, forks, and merges. They use gabled and stepped roofs, lit windows and signboards, awnings,
wreaths, garlands, and short courtyard fences and gateposts. Visual meshes are culled in local groups. The joined low-friction
collision face stays at the frontage. Routecheck measured all 20,854 game units of frontage: 631 shops and 88 single-bay yards.
Both 0.419 compiles, the boss sim, and route check passed. Reviewed the [offline render](docs/christmas-village-frontage.jpg).
The [live check](docs/TESTING.md#christmas-village-frontage-0099-dev) covers contact, lighting, and frame pacing.

**Finale frame pacing (0.0.98-dev).** The owner reported a sharp FPS drop near the trailer's roof ice or the ice walls.
The 0.0.97-dev log places roof cover activation between 337.4 and 339.4 s and shows subsequent ally hits, with no frame
timings. The roof slab's mesh is created at load and now skips shadow casting. Settled roof poses reuse their baked shot
mesh. Failed roof-shot scans are spread across allies instead of repeating all of them in one physics step. Four road ice
blocks are prebuilt and reused. A verbose line records roof frames of at least 50 ms with active cover, walls, cloud and cast.
See the [live checklist](docs/TESTING.md#roof-and-ice-wall-frame-pacing-0098-dev).

**Six playtest fixes (0.0.97-dev).** The prior swipe prediction treated an adjacent driver as overtaking during a hard brake.
Swipes now move the rig laterally at road speed, including in the Arctic, with one 50% roll per eligible encounter.
The front ram warns for 1.25 s and progressively builds ice over the following 1.65 s if the driver stays ahead. Rooms
sync the warning age (protocol 36). Reindeer catch up drivers at half a loop. Village snow grades into fences, parcels and
lit shopfronts. Frost and snow use eight unevenly spaced shells. Allies have fresh ammo when the roof phase starts and
when the ice barrier appears. They stay farther back and sample the posed head and chest for clear shots. Offline rays
against the exported trailer, Yeti poses and slab verified clear cast angles and that the slab can still block shots.
See the [Village render](docs/village-mixed-roadside.jpg), [ice render](docs/expanded-ice-effect.jpg) and
[in-game checks](docs/TESTING.md#six-playtest-fixes-0097-dev).

**Coordinated side swipe (2026-12-06, 0.0.96-dev).** The owner asked for the cab to participate in the swipe. The previous
build braked the cab on its line while the hitch turned the trailer alone. The cab now countersteers away from the target while
advancing, then straightens as the fifth wheel swings the trailer toward the target. The moving cab carries the hitch through
the maneuver and the trailer delivers the contact through the game's collision solver. Both Half Grip 0.419 compiles, the boss
sim and the route check passed. Use matching builds (protocol 35) for the [live checks](docs/TESTING.md#coordinated-truck-side-swipe-0096-dev).

**Village decorations and anti-lapping tow (2026-12-06, 0.0.95-dev).** The owner's follow-up replaces the Village railing
with smooth snowdrifts and partly buried Christmas ornaments. The visible snow mesh and round ornament bodies supply
low-friction contact. Catch-up reindeer lift a healthy driver if the boss's cumulative route distance is more than
three-quarters of its current loop ahead. They land behind the pack and keep the car's health. Room peers send their tow
start and release distance so peers can show the reindeer and recover the correct lap. Both Half Grip 0.419 compiles, the
boss sim and the route check passed, including the three-quarter threshold across two laps and the roadside clearance of the
new mesh and ornaments. Reviewed the [offline Village preview](docs/village-snow-gardens.jpg). Use matching builds (protocol
34) for the [live checks](docs/TESTING.md#village-decorations-and-catch-up-tows-0095-dev).

**Owner playtest corrections (2026-12-06).** The Village Streets masonry walls miss the requested themed-ride look.
The side swipe curls the cab back into cars, and the owner wants contact from the trailer. Restore the freeze for drivers
who pass the truck. Commit `003fdcb` removed the frost and braking when moving truck impacts to native collision.

**Village Streets and truck attacks (0.0.94-dev).** The village enclosure uses cranberry timber panels, cream rails, garland,
and red and gold lights that match the shopfronts. Its continuous collision mesh follows the same open junctions. The cab
stays on the road while the hitch swings the trailer during a side swipe. Passing the cab restores frost and braking on the
targeted driver's machine until the trailer clears or the attempt times out. Contacts use the game's vehicle physics. See the
[offline railing preview](docs/village-shopfront-railing.jpg) and [live checks](docs/TESTING.md#village-streets-and-truck-attacks-0094-dev).
Both Half Grip 0.419 compiles, the boss sim and the route check passed. The 0.419 `CarControllerNew.FixedUpdate` IL reads both patched
control fields. The Blender preview uses the generated railing geometry and approximates night lighting and road markings. Use
matching room builds (protocol 33). In-game checks are pending.

**Gifts, village walls and Reset (2026-12-06, 0.0.93-dev).** The gift ray previously checked only the brace. It now checks the
actual boxes as well, including their lean and ribbons. Joined masonry walls and ice banks put houses and lamp posts behind
a smooth, low-friction collision surface on Village Streets and Frozen Lake. Stock Reset checks enemies as cars and falls
back to the initial point if it exhausts its scan. The Workshop now tests the full car footprint against the live cab and
trailer, including at that fallback. Both 0.419 compiles, the boss sim and route check passed. Inspected the
[offline wall preview](docs/village-course-walls.jpg). Room protocol is 32. [In-game checks](docs/TESTING.md#gifts-village-walls-and-reset-0093-dev)
are pending.

**Workshop playtest follow-up (2026-12-06, 0.0.92-dev).** The final tow names the destroyed truck and Arctic exit. The outer
blizzard shell is opaque and its four inner layers are still half opaque. The roof Yeti raises a shot-blocking ice barrier at
15% on the chase bar (half of its own health), ducks between casts, and rises to attack. Multiplayer fills empty Workshop
seats with armed Hardcore bots using Late Run loadouts. AI reach increased from 105 to 175 game units with reduced long-range
accuracy and the same maximum pack damage per second. Both Half Grip 0.419 compiles, the boss sim and route check passed.
A check against compiled Multiplayer 1.1.1 verified the start hook, six-seat cap, bot settings and gun override.
Reviewed the [roof cover](docs/roof-cover-preview.jpg) and [blizzard](docs/opaque-blizzard-preview.jpg) offline previews.
Use matching room builds (protocol 32). The [in-game checklist](docs/TESTING.md#workshop-playtest-follow-up-0092-dev) is pending.

**Layered blizzard (2026-12-06, 0.0.91-dev).** Five nested snowy spheres replace the single opaque shell. The radii are 9, 16,
25, 37 and 51 units. Each layer is about half opaque and its texture rotates in the opposite direction from its neighbors.
The layers blend from outside in. Both Half Grip 0.419 compiles, the boss sim and the route check passed. Reviewed the
[offline comparison](docs/layered-blizzard-preview.jpg). [In-game checks](docs/TESTING.md#layered-blizzard-0091-dev) are pending.

**Short-range blizzard fog (2026-12-06, 0.0.90-dev).** The owner wanted the original fog alongside the animated sphere.
The shell is now 102 units across. Local fog starts at 3 units and reaches full density at 24 for frost bolts and 32 for
snow clouds. The original scene fog returns when the hit ends. Both 0.419 compiles, the boss sim and the route check passed.
Reviewed the [offline comparison](docs/blizzard-fog-preview.jpg). [In-game checks](docs/TESTING.md#short-range-blizzard-fog-0090-dev)
are pending.

**Larger blizzard (2026-12-06, 0.0.89-dev).** The owner asked for three to four times the size and moving snow. The local
opaque shell for snow clouds and frost bolts is now 126 units across (3.5×), with rotating clouds and dense diagonal
snowfall that follows the car. Both 0.419 compiles, the boss sim and the route check passed. Reviewed the
[offline animation](docs/blizzard-preview.gif). The [live check](docs/TESTING.md#rotating-blizzard-0089-dev) is pending.

**Owner playtest follow-up (2026-12-06, 0.0.88-dev).** A snow cloud or frost-bolt hit draws an opaque snowy sphere around the
affected local car for three seconds. Both ground ice attacks leave an irregular puddle with grip loss inside its outline.
Red and unclaimed ammo blast radii doubled to 22 and 18.7 units, and the fireball, shock ring and truck crash explosion doubled.
The heavy rolling barrel increased from 650 to 1,100 mass units, and the opening ice wall crack and fragment thuds are 25% quieter.
The host chooses an alongside car for a brake-and-swipe, using its expected position after braking. The overturned cab and
trailer stay at their settled positions, and the final tow lifts cars and reindeer clear. Both 0.419 compiles, the boss sim and
the route check passed. Reviewed an [offline preview](docs/snow-and-ice-preview.jpg) of the snow and puddles. The matching-build
room protocol is 31. The [live checks](docs/TESTING.md#ice-attacks-truck-swipes-and-wreck-clearance-0088-dev) are pending.

**Owner clarification (2026-12-06), truck movement and contact (0.0.87-dev).** The ram feedback concerned how the truck moves.
The truck now steers into lane changes and closes on a moving driver after a front-ram warning. Brake checks slow the truck
itself. Removed scripted pushes, crash damage, driver freezing and grid or nose collision bypasses from truck encounters.
Solid barrels and ice walls also use the game's collisions. Boss damage still records weapon hits. Both Half Grip 0.419
compiles, the boss sim and the route check passed. Use matching builds in rooms (protocol 30). See
[TESTING.md](docs/TESTING.md#truck-movement-and-vehicle-contact-0087-dev) for live checks.

**Arctic exit tow from Toy Works (0.0.86-dev).** A driver picked up on the Toy Works connector follows it to the Frozen Lake
merge, then takes the next Arctic exit. The host times the tow from this shorter route and each client reconstructs it from
the same fork decisions. Both Half Grip 0.419 compiles, the boss sim and the route check passed. The sim matched the tow's
position and heading through the merge against a route with no extra laps. [Live checks](docs/TESTING.md#arctic-exit-from-toy-works-0086-dev) are pending.

**Arctic exit tow after lapping (0.0.85-dev).** A lapped car on Frozen Lake keeps its physical pickup point and takes the next
exit. The host sets the release clock from the longest remaining tow, including drivers behind the leader. The room tracks
towed stand-ins on the exit lap at release so their finish progress follows the correct fork. Both Half Grip 0.419 compiles,
the boss sim and the route check passed. The boss sim replayed pickups from two earlier laps with the same world position.
[Live checks](docs/TESTING.md#arctic-exit-after-lapping-0085-dev) are pending.

**Reindeer flight and wheelspin (0.0.84-dev).** The pair anticipates nearby cars earlier and eases its shared climb and descent.
Cars pitch and bank in phase tows and level off for release. The player's driven wheels use a local free-spin estimate from
throttle, gearing and brakes while the tow moves the car. The cockpit dial and numeric speed display use that estimate during
the tow. The wheel and dashboard patch targets were checked in the Half Grip 0.419 assembly. Both compiles, the boss sim and the
route check passed. The North Pole proxy with 140 ms of stand-in lag reduced the sharpest rise from 2.81 to 1.03 units per
physics step, with traffic clearance preserved. [Live checks](docs/TESTING.md#reindeer-flight-and-wheelspin-0084-dev) are pending.

**Brake-check clarification (0.0.83-dev).** The truck brakes sharply after its existing warning. The maneuver uses normal game
physics throughout. Removed the brake check's special case in the truck's general contact code.
Both Half Grip 0.419 compiles and the boss sim passed. See the [live check](docs/TESTING.md#gameplay-follow-up-0083-dev).

**Owner playtest report (2026-12-06).** The next pass calls for a slower Arctic exit tow, stronger ice grip
loss and truck rams, AI driver names in results, contact-driven brake checks, a quicker Workshop boarding scene, staggered
Santa ammo drops and a truck wreck that carries through its velocity at destruction. See the
[playtest checklist](docs/PLAN.md#pending-playtest-follow-up-2026-12-06).

**Gameplay follow-up (0.0.82-dev).** The Arctic tow gives longer trips more flight time and releases at 30 units/s. Barrels,
road slicks and the finale trail use 14%, 20% and 16% tire grip respectively. Solo and room results use each car's assigned
name from `CarSkinController.carName`. Truck rams impart a stronger push, and brake checks use the rig's solid colliders.
The truck builds a slightly larger lead into Toy Works and the boarding scene is shorter. Santa drops three presents per wave
at the quarter-lap marks from the truck phase's starting position on Frozen Lake, or from the merge if the fight starts before it.
At zero health the truck explodes, rolls and slides from its last moving pose. The host shares the wave times and initial wreck
motion using room protocol 29. Both Half Grip 0.419 compiles, the boss sim and the route check passed.
Live checks are in [TESTING.md](docs/TESTING.md#gameplay-follow-up-0083-dev).

**Truck cornering (0.0.81-dev).** The host's cruise setting is the straight-line ceiling in combat. The truck looks ahead at the
course radius, brakes on approach and accelerates away from bends. Scripted phase sprints have their own faster pace and also
brake for bends. The live sprint and tow forecast share the speed calculation. With the default setting, the offline North Pole
truck ran 74.4–87.8 units/s. Both compiles, boss sim and route check passed. See [in-game checks](docs/TESTING.md#truck-cornering-0081-dev).

**Fixed truck cruise (0.0.80-dev).** `[Truck] CruiseSpeed` defaults to 158 on the stock speedometer (87.8 game units/s).
The host reads it at chase setup. Field pace estimates and the follower car-stats packet are removed. AI allies still use their
own car stats to brake for bends. Scripted attack and transfer speeds remain in place. The verbose log records `cruise`, `target`
and `actual`. Both compiles, boss sim and route check passed. The sim checked custom cruise values on bends, debris braking,
and a follower with a different setting. [In-game verification](docs/TESTING.md#configured-truck-cruise-0080-dev) is pending.
Room protocol 28 requires matching builds.

**Reindeer cockpit visibility (0.0.79-dev).** The pair normally flies 20 game units ahead of the car. When nearby traffic
would lift them out of view, the pair can extend the traces forward by up to 24 units and still share a vertical clearance
correction. The North Pole proxy replay improved the worst center angle from 49.9° to 20.8° at 140 ms car playback delay.
The Arctic exit replay reached 26.6°. Both checked against HalfGripRefs' 60.4° vertical cockpit FOV and found zero car overlaps.
The clearance fallback can still make a rapid climb during a tight crossing. Both compiles, boss sim and route check passed.
Reviewed the [cockpit comparison](docs/reindeer-tow-visibility.jpg). [Live verification](docs/TESTING.md#reindeer-cockpit-visibility-0079-dev)
is pending.

**Native results screens (0.0.78-dev).** Half Grip 0.419's `RunState.FinishRace` records a `RaceSummary` that `ItemUnlockPopup`
consumes on return from the track. Workshop fills that summary with the driving table and keeps the stock popup and dismissal.
If the run ends there, the native run recap includes the table below its run totals. In Multiplayer (`47d3bab`), Workshop fills
the existing `LobbyScreen.RefreshResults` rows and keeps the stock room actions and tournament totals. `LapManager.leaderboard`
provides the finish records. In rooms, results carry the Multiplayer race seed and use a separate inbox that survives Stadium
unload. The host supplies AI rows and the chase outcome. The separate Workshop overlay was removed. See
[the in-game checklist](docs/TESTING.md#native-results-0078-dev). Both Half Grip 0.419 compiles, boss sim and route check passed.
An offline assembly check verified the native hooks and lobby fields, and generated the six-driver solo table. Room protocol 27
requires matching builds.

**Trailer and Yeti gun hits (0.0.77-dev, 2026-12-05).** Rear gunfire tests the visible trailer shell, both door leaves, frame,
platform, liner and posed Yeti. The roof Yeti uses the posed mesh too. The old rear-plane test could stop a shot in empty
space at six units inside the bay. The offline fixture reproduced that cutoff and hit the rendered liner 0.49 game units farther
along the same ray. Half Grip 0.419 `Gun.FireRay` checks the stock physics hit before the lag-compensated car and tire hits.
Only the rear trailer's coarse shell and door proxies are filtered from that gun query. Both compiles, the boss sim and route
check passed. [In-game checks](docs/TESTING.md#trailer-and-yeti-gun-hits-0077-dev) are pending.

**Larger track hazards (0.0.76-dev, 2026-12-05).** Offensive barrels are 25% larger and the ammo barrel about 9% smaller
with a 13% wider blast radius. The barrel collider and swept contact follow the mesh scale. Eight presents form a pile 3.3
times as tall and land at spaced positions on one side of the road. The larger frost bolt and ice walls share their revised
footprints with the road warnings. Both Half Grip 0.419 compiles, the boss sim and the route check passed. Reviewed the
[offline renders](docs/larger-hazards.jpg). The [in-game checks](docs/TESTING.md#larger-hazards-0076-dev) are pending. Use matching
room builds (protocol 26).

**Combat damage, pace and AI exit (0.0.75-dev, 2026-12-05).** The first playtest pass adds 10% to existing barrel, ice-wall
and scripted truck attack damage. The solo or host verbose log samples field-based road speed, the selected target and actual
speed every two seconds during combat. AI keep steering on the live course through the Arctic finish. Previously they handed
control back to the stock racing line only 60 units past the fork, within the shared approach. Both Half Grip 0.419 compiles,
the boss sim and route check passed. The sim checks the sampled pace and overrides. The [in-game checks](docs/TESTING.md#combat-tuning-and-arctic-exit-0075-dev)
remain open.

**Owner playtest report (2026-12-05).** The next agent has nine new items to investigate and implement. The owner reported
that the towed driver's view shows only the reindeer's feet, shots seem to strike empty space around the trailer, and some AI
take another lap after the final phase. The owner also asked for larger offensive barrels, a smaller ammo barrel with a larger
blast, much taller gift piles, stronger roof attacks and slightly higher boss damage, Workshop columns on the existing
results screen, and logging of the truck's chosen speed. See [the playtest list](docs/PLAN.md#latest-playtest-follow-up-2026-12-05)
and [handoff](docs/HANDOFF.md). This update records the findings.

**Cockpit attack lights removed (0.0.74-dev, 2026-12-05).** The owner chose to drop the lights. Removed the indicator
column, sprite atlas and generator. The Yeti and truck still telegraph attacks through their wind-ups, effects and road
warnings. Both Half Grip 0.419 compiles, the boss sim and the route check passed. The cockpit and warning readability
still need the [live check](docs/TESTING.md#attack-warnings-0074-dev).

**Ending audio and paired clearance (0.0.73-dev, 2026-12-05).** Halved the locomotive chuff, bell and whistle and the
opening wall crack and landing thud source gains. A single traffic clearance offset now lifts both reindeer together.
Both Half Grip 0.419 compiles, the boss sim and the route check passed. Live mix and tow checks are pending. Continue
the remaining-lap tow, smooth flight and car alignment, and the wheelspin investigation in [HANDOFF.md](docs/HANDOFF.md).

**Owner playtest report (0.0.72-dev, 2026-12-05).** The owner clarified that the reindeer should pick up each player where
they are after the final fight, follow the rest of their lap, and release them just before the Arctic exit turnoff. Both the
train and opening wall break remain too loud.
In one tow, one buck was about 10 feet above the car and its partner was at the normal height. The bucks still climb and
descend sharply, and the car does not rotate with them.
The owner also asked to allow wheelspin during the tow if feasible, with wheel speed on the speedometer. Recorded as
[pending work](docs/PLAN.md#ending-audio-and-tow-playtest-follow-up-0072-dev).

**Reindeer clearance (0.0.72-dev, 2026-12-05).** The phase-flight planner covered the cars, while the bucks travel about
16 units ahead. The renderer now samples the local cars and room stand-ins together, predicts crossings from the cars'
and bucks' motion, and lifts each buck over the chassis when needed. The traces follow the raised harness and the check
continues through fly-off. The flight and driving handoff still use the existing synchronized positions. Both 0.419 compiles,
the boss sim and route check passed. The offline check reproduced the North Pole overlap with stock-sized chassis proxies,
and verified clearance through release at 0 and 140 ms proxy delay. The [in-game check](docs/TESTING.md#reindeer-clearance-0072-dev)
covers actual room playback and the appearance of the climb and descent.

**North Pole ammo cadence (0.0.71-dev, 2026-12-05).** The owner saw Phase 2 go 30 seconds or more without an ammo barrel.
Early tailgate drops bypassed the ordinary ammo counter. The boss sim reproduced 65 seconds with 19 hazard drops and zero
ammo at a steady close gap. The North Pole now counts early drops toward the two-hazard limit and schedules ammo in the
next drop when that limit is reached. The sim kept ammo gaps at or below 10.0 s at 60 and 100 game units behind the tractor
and 16.5 s at 160 units. Both 0.419 compiles, the boss sim and route check passed. [Live check](docs/TESTING.md#north-pole-ammo-cadence-0071-dev) pending.

**Ally spacing and ammo rollout (0.0.70-dev, 2026-12-05).** Physical contact let any bot take a barrel even when the
pickup planner deferred to a human. The planner is now the only ally claim path. On-road humans who can reach the barrel
get priority, with a 0.25 s allowance for delayed room updates. One ally with three rounds or fewer can collect an unreserved
barrel. Formation and pickup steering hold lane when a lane change would cross a nearby local or remote human, including
one closing from behind. Both 0.419 compiles, the boss sim and route check passed. The route check still reports its existing
unused-variable warning. The ammo base and emission colors match the pre-0.0.64 values. Reviewed the [offline material
preview](docs/restored-ammo-blue.jpg). Gameplay and night lighting still need the [live checks](docs/TESTING.md#ally-spacing-and-ammo-barrels-0070-dev).
A separate tow probe found overlap with the forward deer footprint on the North Pole flight. See the reproduction in the
[handoff](docs/HANDOFF.md).

**Owner playtest report (2026-12-05).** Reindeer still pass through cars during phase transitions, bots collect too much
ammo and appear to steer into players, and the darker ammo barrel blue was an unrequested change. Added four pending
items to the [plan](docs/PLAN.md#transition-and-co-op-playtest-follow-up-2026-12-05). Next, reproduce the gameplay reports,
check clearance for both the deer and the cars, and identify the previous ammo barrel palette from Git history. Reviewed
the documentation diff. The reported behavior and the previous color still need verification.

**Phase tow direction and clearance (0.0.69-dev, 2026-12-05).** The owner reported intersecting cars, abrupt rotation
and cars landing in front of the truck. The host sends pickup positions, world-space headings and speeds so each machine
can build the same individual routes. Tow speed follows the path length and common arrival clock. Cars turn out of their
pickup heading before accelerating through the crossing. Steering is capped at 55 degrees/s. The planner checks swept
crossings and uses a wider arc or a brief lift for clearance. The rollout checks the physical rear of the trailer and
its road position. Matching rooms use protocol 25. Both mod compiles, the boss sim and route checks passed.
[Live checks](docs/TESTING.md#phase-tow-direction-and-clearance-0069-dev) are pending.

**Low phase tows (0.0.68-dev, 2026-12-05).** The owner reported late pickups, excessive altitude and messy midair
formation. The old plan waited for the longest merge, staged every car in rows and added a 2.8-second descent. Each
car now carries its pickup momentum into its own low arc, with a brief rise over the North Pole monument where needed.
Cars align on the road and roll for 1.1 seconds once the truck clears the approach. The Arctic reward follows its own
clock. Room protocol 24 removes the obsolete pickup-time field. Both Half Grip 0.419 mod compiles, the boss sim and the
route check passed. [Live checks](docs/TESTING.md#low-phase-tows-0068-dev) are pending.

**Phase-transfer flight timing (0.0.67-dev, 2026-12-05).** The host plans the shared pickup duration from the longest merge
distance and budgets cruise time for the crossing. Cars carry their original movement into pickup, then merge into their
assigned rows. The 2.8 s landing builds to the handoff speed. Room protocol 23 includes the pickup and cruise durations.
Both Half Grip 0.419 compiles, boss sim and route check passed. The live checks for this version
cover motion and spacing in solo and room play.

**Trailer suspension recovery (0.0.66-dev, 2026-12-05).** The tandem suspension rays cover the combined pitch and roll
limits plus pin stretch. The grounded trailer gets a damped restoring torque in roll and pitch. Both mod compiles, the boss
sim and the route check passed. The sim checked probe reach and the isolated settling response. The full Unity joint and
tire contact still need the [live checks](docs/TESTING.md#trailer-suspension-recovery-0066-dev).

**Santa's Arctic flyovers (0.0.65-dev, 2026-12-05).** Santa makes three low passes over each driver's exit run, then blends
onto the rail line behind the moving train and follows it to the stop. The route check covered the three overhead crossings
and train rendezvous. Both Half Grip 0.419 compiles and the boss sim passed. In-game framing, timing and audio remain in
[TESTING.md](docs/TESTING.md#santas-arctic-flyovers-0065-dev).

**Ice barrel color and roadside gift piles (0.0.64-dev, 2026-12-05).** Ice uses a light sky blue for the barrel bands, road warning
and wind-up light. Ammo uses deeper blue. The roadside stacks have a broad base, two boxes with increasing lean toward the road,
and a larger shootable brace. The spill still uses three pieces on the near side. Inspected the [barrel colors](docs/barrel-colours.jpg)
and [gift pile](docs/gift-ramps.jpg) offline. Both Half Grip 0.419 compiles, the boss sim and route check passed. The
[live checks](docs/TESTING.md#barrel-colors-and-roadside-presents-0064-dev) cover cockpit readability, brace hits and debris.

**AI corner approach and roof shots (0.0.63-dev, 2026-12-05).** Workshop AI steer on the live course and now set their speed
from its upcoming bends and their own car stats. Shorter lookahead reduces corner cutting. Off-road cars no longer hold the
formation, and cars returning to the road aim for its center. In P5 teammates close up, spread laterally and check sightlines
to the roof Yeti's head and chest. Both Half Grip 0.419 compiles, the boss sim and the route check passed. The exact playtest
failure locations and live roof-hit frequency still need the [AI checks](docs/TESTING.md#ai-loop-driving-and-roof-shots-0063-dev).

**Side rams and P6 swerves (0.0.62-dev, 2026-12-05).** The host uses along-road and lateral speed to predict who will be next
to the truck after the warning. The truck sweeps toward that lane, holds through the strike, then returns smoothly. During P6 the
truck also alternates sides about every five seconds, even if the pack stays behind. Both Half Grip 0.419 mod compiles, the boss sim
and route check passed. Room protocol 22 carries the selected peer and sweep. The [live checks](docs/TESTING.md#side-rams-and-p6-swerves-0062-dev)
are pending.

**Targeted brake checks (0.0.61-dev, 2026-12-05).** In P3, P5 and P6 the host looks behind the articulated trailer for a
human driver who is close, centered and likely to stay in reach through the 0.65 s warning. The selected peer is sent with
the cue (room protocol 21). Lamps hold steady during the braking window and the scripted impact ends with that window.
Both mod compiles, the boss sim and the route check passed. Nothing was run in Half Grip. The
[playtest checks](docs/TESTING.md#targeted-brake-checks-0061-dev) cover the warning, dodging and the two-driver case.

**Timed offensive barrels (0.0.60-dev, 2026-12-05).** The vehicle contact sweep now runs before the barrel's previous position
is overwritten and before its fuse expires. A room's physics holder reports its first trigger to the host after a take is confirmed.
The host settles one burst, applies blast damage once and sends the effect position to everyone. The host gives a silent remote
holder 0.6 s to report after the fuse, then settles from its playback copy. Use matching builds in rooms (protocol 20).
Both mod compiles, the boss sim and the route check passed. Nothing was run in Half Grip. See the
[in-game checks](docs/TESTING.md#timed-offensive-barrels-0060-dev).

**Roof Yeti ice attacks and seven-minute escape clock (0.0.59-dev, 2026-12-05).** Ice wall warnings now outline the exact blocks
at the host's chosen position, including both lanes for a double wall. Frost bolts give an earlier breath cue, hold the warning through
the 0.65 s flight, and check the driver's position in the marked area on impact. Both mod compiles passed without warnings or errors.
The boss sim verified the seven-minute limit and the wall cue round trip. The route check passed with its existing unused-variable
warning. Nothing was run in Half Grip. The [in-game checks](docs/TESTING.md#roof-yeti-ice-attacks-and-escape-timer-0059-dev) cover
alignment, dodging and the clock. Use matching builds in rooms (protocol 19).

**Barrel, AI and presentation playtest report (2026-12-05).** The owner wants timed offensive barrels to activate on
vehicle contact or fuse expiry, and the ice barrel recoloured sky blue so it reads separately from blue ammo. Bots struggle
to hit the roof Yeti, and roadside gifts need a large, crooked storybook pile. Dash lights are misaligned and too brief.
The plan records the alignment and longer cues if the lights stay, with removal still open.
See the [playtest follow-up](docs/PLAN.md#combat-and-ai-playtest-follow-up-2026-12-05).

**Combat and AI playtest report (2026-12-05).** The owner reported truck rams that looked untargeted, brake checks that had
little effect without a driver directly behind, a misplaced ice wall marker, and an ice bolt that was hard to read and dodge.
The owner requested periodic P6 swerves and one more minute on the escape clock. Only one or two AI teammates completed the
loops in the playtest. The plan calls for investigating waypoint following and pace. See the
[plan](docs/PLAN.md#combat-and-ai-playtest-follow-up-2026-12-05).

**Slower Arctic tow (0.0.58-dev, 2026-12-05).** The post-crash tow spends 4.0 s flying toward the landing approach instead of
3.4 s, then descends at 38 units/s versus 44 for the regular phase landing. The host schedules the common release. Both mod
compiles passed with zero warnings or errors, and the boss sim and route check passed. The boss sim covers the landing pace
and the follower's release clock. Use matching builds in a room (protocol 18) and see the
[live checks](docs/TESTING.md#pending-playtest-changes).

**Quieter Arctic effects (0.0.57-dev, 2026-12-05).** The train chuff, bell and whistle and the opening wall crack and fragment
thuds use 80% of their former source volumes. The moving chuff uses the same lower gain as startup. Both Half Grip 0.419
mod compiles passed with zero warnings or errors. The cockpit mix still needs the [live check](docs/TESTING.md#pending-playtest-changes).

**Notes-only checks (2026-12-05).** The owner asked to skip compilation when only adding repo notes. The agent instructions and
plan now call for a diff review on documentation-only changes. This update was checked with `git diff --check` and a diff review.

**Owner playtest follow-up (2026-12-05).** The owner reported abrupt, fast motion during phase tows, a trailer that stays tilted
after turns with tires appearing buried, and loud train and wall effects. The owner also asked for a slightly slower ending tow
and several low passes over the exiting players before Santa joins the train. The [plan](docs/PLAN.md#pending-playtest-changes-2026-12-05)
and [live checks](docs/TESTING.md#pending-playtest-changes) capture the requests.

**Phase tow facing (0.0.56-dev, 2026-12-05).** The owner reported reindeer facing away from their direction of flight between phases.
The over-map tow calculated the curved position and the heading separately, so the direction between the zones could disagree
with the curve the team was actually following. Each team now follows the horizontal direction of its own slot, with a shared
formation through the turn and road headings for the climb in place and release. Moving pickups follow their travel as the car turns
into the tow. Both mod compiles, the boss sim and the route check passed. The route check compares facing with recorded motion for all
six slots across the three outdoor transfers. See the [in-game checks](docs/TESTING.md#phase-tow-facing-0056-dev).

**Rear trailer wheels on the road (0.0.55-dev, 2026-12-05).** The owner's screenshot showed the trailer broadside during
active combat on Arctic Glacier. The trailer now finds its tandem position on the driven road at the correct distance
from the kingpin. An invisible, collider-free anchor sets the trailer's heading at the fifth wheel. The joint still
allows physical roll and pitch. Both mod compiles, the boss sim and the route check passed. The geometry check sampled
both rear tire edges on every loop and connector, including a full lane of offset in either direction. The closest
sampled tire edge had 6.3 units of road left. See the [live checks](docs/TESTING.md#rear-trailer-wheels-on-the-road-0055-dev).

**Trailer tracking through turns (0.0.54-dev, 2026-12-05).** The owner reported bad trailer behavior on normal turns as well
as the transition. The old yaw guide aimed along a road chord while separate lateral tire forces pushed the trailer
toward a free-rolling axle heading. The new guide follows the moving kingpin with the tandem's measured wheelbase and
provides the one bounded yaw correction. The raycast suspension supports the trailer over the road, while the collision
boxes keep their car contacts. Combat and the sprint use the same steering geometry. Both mod compiles, the boss sim and
the route check passed. The sim checks left and right curves at both speeds and straightening after the turn. The
[in-game checks](docs/TESTING.md#trailer-tracking-through-turns-0054-dev) cover the live physics.

**Over-map phase transfers (0.0.53-dev, 2026-12-05).** The owner still saw the trailer misbehave during transfers and asked
to skip the road lap for the cars. Reindeer lift the pack and fly it directly to the next zone. The tractor sprints up to
375 units/s along the committed road, with the trailer guided on the fifth wheel during the sprint. It slows before the
next fight or for the Workshop set piece. The host starts the shared landing once the truck clears the grid (room protocol
17). The Workshop stays drivable after landing. Both mod compiles, the boss and room simulations, and the route check passed. See the [in-game checks](docs/TESTING.md#over-map-phase-transfers-0053-dev).

**Trailer roll and route guidance (0.0.52-dev, 2026-12-05).** The owner still saw bad trailer behavior and asked about roll.
The 0.0.51 hitch allowed only 2° of roll and directly rewrote the trailer pose and velocity when the solver exceeded its limits.
The fifth wheel now solves the trailer motion, with 8° of roll on the road and 2° through the Workshop for roof clearance.
The loaded mass is unchanged. The owner also reported getting lost after resets. Stock reset searched the static racing line;
it now checks reset spots on the actual driven lap. Reindeer releases preserve their known position on that lap. The cockpit
arrow points along the chosen road and gives a fork instruction. Solid barricades across the four outgoing connectors open on
the host's exit decisions. Both compiles, the boss sim and route checks passed. Live contact, cockpit readability and the
reset behavior still need the [in-game checks](docs/TESTING.md#trailer-roll-and-route-guidance-0052-dev).

**Heavier trailer (0.0.51-dev, 2026-12-05).** The owner reported that the 0.0.50-dev yaw limit made trailer handling feel worse
and asked for more weight. The loaded trailer mass doubled from about 19,286 to 38,571 against a stock car's 1,000. Inertia
and suspension forces scale with that mass. The yaw guide now applies restoring torque continuously, with extra spring force
past 10° of error. The physical hitch limits articulation to 45°. Both compiles, boss sim and route checks passed. See the
[in-game checks](docs/TESTING.md#heavier-trailer-0051-dev).

**Level pack tow and tighter trailer swing (0.0.50-dev, 2026-12-05).** The owner clarified that vertical clearance is for crossing
into formation. The host shares the initial pack position and picks brief lifts for intersecting routes. After the 2.2-second
assembly the two-wide pack cruises at a common low height behind the truck. Room version 16 shares the formation plan. The
trailer now has a 45° mechanical stop and an 18° swing limit around its road guide. The guide checks outward spin at the limit.
Both compiles, boss sim and route checks passed. See the [in-game checks](docs/TESTING.md#level-pack-tow-and-trailer-0050-dev).

**Tows stay behind the trailer (0.0.49-dev, 2026-12-05).** The owner clarified that the pack must stay behind the truck throughout
the tow. Pickups, flight, release and wreck recovery now use a moving limit behind the trailer. A driver already past the truck
is picked up in their assigned row behind it. The host waits until the release grid is clear and sends the shared release clock
in room version 15. The boss sim checks the clearance throughout flight and at release, including a follower whose truck is
behind the host's. Both compiles and route checks passed. See the [in-game checks](docs/TESTING.md#tows-behind-the-trailer-0049-dev).

**Trailer yaw guide (0.0.48-dev, 2026-12-05).** The owner reported that the trailer hung out after turns and swung to the other
side after hitting something. A bounded spring turns the trailer toward the road chord behind the cab. A damper checks yaw
relative to that moving guide. The host still solves the physical hitch and sends the trailer angles for room playback.
Both compiles, boss sim and route checks passed. See the [in-game checks](docs/TESTING.md#trailer-yaw-guide-0048-dev).

**Moving reindeer pickups (0.0.47-dev, 2026-12-05).** The owner reported a long pause at each phase transfer. The submitted log
shows all six cars hooked at the Arctic gate. The old path pinned road distance until 10% of the truck's transfer. The new pickup
uses the car's current velocity and heading, lifts over 0.7 seconds, and blends into the pack while moving. Room version 14 keeps
the release on the host clock. Both compiles, boss sim and route checks passed. See the
[moving pickup checks](docs/TESTING.md#moving-reindeer-pickup-0047-dev).

**Final truck fight (0.0.46-dev, 2026-12-05).** Zero roof HP seals the bay and opens a separate truck bar worth 24 base damage.
Santa drops three waves of ammo presents. The truck attacks with heavier cutoffs and brake checks and leaves 2.8 seconds of ice
between its outer tyres. Room version 13 sends the new target, gift claims and host ice samples. Zero truck HP starts a 1.35-second
crash, followed by one explosion, a clock-driven tow to the Arctic and the train arrival. Both compiles, boss sim and route checks
passed. See the [live playtest checklist](docs/TESTING.md#final-truck-fight-0046-dev).

**Sleigh trail and roof Yeti defeat (0.0.45-dev, 2026-12-05).** The runner sparkles leave a world-space trail using the existing
Open World sprite. Exposed gun hits use the Open World red puff on accepted damage. Room version 12 confirms follower shots
before showing a red puff or crediting the shot. The roof Yeti tumbles clear when his phase ends. Both compiles, boss sim and route
checks passed. Cockpit visibility, the fall and follower hit feedback still need the [in-game checks](docs/TESTING.md#sleigh-trail-and-roof-yeti-0045-dev).

**Pack tow and nitro (0.0.44-dev, 2026-12-05).** Six fixed flight heights keep crossing routes apart during the merge. The cars
descend once they have grid spacing, roll in at 44 game units/s and unhook at 50. The truck gets a brief blue exhaust boost at
phase clear. Room version 11 shares the release clock and smooths the follower's truck correction during sudden speed changes.
Both compiles, the boss sim and route checks passed. See the [in-game checks](docs/TESTING.md#pack-tow-and-nitro-0044-dev).

**Loaded trailer (0.0.43-dev, 2026-12-05).** The old trailer mass was 12 against the 0.419 Tokyo scene's player and AI bodies at
1,000 each. The host now scales a 27-tonne loaded van against the player's Rigidbody using Open World's 1,400 kg reference car.
The van has explicit box inertia and four raycast contacts. The tandem supports about 54% of the load and the fifth wheel carries
the rest. Spring damping follows the supported mass. Both HalfGripTools 1.0.6 compiles, the boss sim and route checks passed.
Live side impacts, bends, hall clearance and room playback are in the [loaded trailer checklist](docs/TESTING.md#loaded-trailer-0043-dev).

**Owner playtest follow-up (2026-12-05).** The reindeer felt a little slow and cars passed through each other while towed.
Give the truck blue-flame nitro for a slightly bigger lead, speed the reindeer up, release the drivers with a small forward launch,
and move them in a pack that routes cars over or around one another. The trailer felt too light and flopped around. Compare it with
Open World's loaded rig. The owner did not notice the sleigh sparkles and wants the Open World deer red hit effect on Yetis.
The roof Yeti should fall off when his phase HP is depleted. Add a final truck fight before the Arctic reward. Santa arrives early
with ammo presents, the bay Yeti stays sealed in, and the truck rams cars and leaves brief ice between its wheel lines. At zero
truck HP it crashes and explodes. See the [updated plan](docs/PLAN.md#playtest-follow-up-2026-12-05) and [handoff](docs/HANDOFF.md).

**Roadside gift ramps (0.0.42-dev, 2026-12-05):** The bright brace is the shot target. Each stack topples onto its side of
the road and becomes three solid, movable gifts. The truck breaks individual pieces on contact and slows briefly on the first
combat impact per spill. Remaining debris lasts up to 15 seconds from the shot. Room version 10 shares the host's trigger time
and which pieces it has cleared. Each client simulates the physical gifts against its own cars, so their positions may diverge
after contact. Both compiles, the boss sim and route checks passed. See the [offline preview](docs/gift-ramps.jpg) and
[in-game checks](docs/TESTING.md#gift-ramps-0042-dev) for readability, physical contacts and two-human play.

**Combat-only tire rams (owner, 2026-12-05):** Tire rams score during active combat. Reindeer tow the pack between phases, and
each fight starts at its normal health gate. This matches the current build. The boss sim checks that wheel impacts stop scoring
when a gate clears and the tow starts.

**Truck cutoff (0.0.41-dev, 2026-12-05):** A human gaining alongside the truck in combat can trigger a cutoff toward their lane.
The dash and truck lamps warn before the shove. The cab shifts 6.5 units and returns to center. Drivers can brake out of reach or
move farther out. The host sends the side and timing to the room (version 9). Both HalfGripTools 1.0.6 compiles passed with zero
warnings and errors. The boss sim checked the passing window, cooldown and room timing. Route checks passed with the existing
unused-variable warning. Contact reach, how the trailer follows the swerve and live room timing need an in-game drive.

**Physical trailer hitch (0.0.40-dev, 2026-12-05):** The tractor follows the scripted road and the host's trailer rides a physical
fifth wheel with raycast tandem grip. The limits are ±75° yaw, ±2° roll and ±0.5° pitch. The hitch sits 0.8 m farther back on the
tractor deck for clearance. The trailer, doors, Yetis and attack origins use the solved orientation. Room followers receive the
angles in state updates (room version 8). Both compiles, the boss sim, route check and articulation clearance sweep passed.
Unity collision response, hall clearance at speed and room playback still need [an in-game drive](docs/TESTING.md#physical-trailer-hitch-0040-dev).

**Combat wheel rams (0.0.39-dev, 2026-12-05):** Front bumper hits on the truck's outer tyres deal damage even with the bay shut.
Plow contacts and spike strikes do more damage, with a bonus of up to 15% nearer the cab. `WHEEL RAM` appears immediately.
The host checks wheel claims against the combat zone and rate-limits them per driver. Room messages are now version 7.
Both HalfGripTools 1.0.6 compiles, the boss sim and route check passed. The route checker has its existing unused-variable warning.
Tyre contact, damage feel and a two-human room still need the [in-game checks](docs/TESTING.md#combat-wheel-rams-0039-dev).

**Ice barrels and wider red blasts (0.0.38-dev, 2026-12-05):** Green barrels spill irregular ice on contact or when the rollout
ends. The mesh and grip check use the same outline. The patch lasts four seconds and reduces tyre grip to 24% while inside it.
The barrel's room holder publishes the spill position. Red blasts are two lanes across, with an offset from the middle lane to
leave an escape lane. Ammo blasts stay 1.5 lanes across. Both compiles, boss sim, and route check passed. The plan view was rendered
and inspected ([preview](docs/ice-barrel-preview.png)). In-game handling and readability need a drive.

**Whole-pack phase tows (0.0.37-dev, 2026-12-05):** The truck commits to its exit after a combat gate clears, and reindeer tow each
car to a slot on a two-wide starting grid. Speed varies with distance to the slot. The host sends a common release time after the
truck has cleared the grid. The tow runs into the North Pole, Village, Workshop approach and Arctic exit. The hall remains a drive
through the set piece. Clients tow their own cars and the host handles its AI. The room's message layout is now version 5.
Both compiles, the boss sim and route check passed. Shared launch, camera motion and visual spacing still need a drive in game.

**Two-Yeti fight at the Workshop exit (2026-12-05, `gpt-branch-two`):** The first driver out of Toy Works starts the finale once
the roof Yeti is aboard. The roof Yeti stays exposed during truck rams. The bay stays immune and its door begins closing on the
barrel release tick. The attack sequence keeps both Yetis active when drivers tailgate. Both compiles, the boss sim and the route
check passed. The route check reports its existing unused-variable warning. In-game timing and room cues remain to be checked.

**Owner follow-up and results audit (2026-12-05, `gpt-branch-two`):** Start the two-Yeti fight at the Workshop interior exit.
Keep the roof Yeti's ice attacks and discuss turn-responsive movement. The bay Yeti stays immune and shuts the door immediately
after each barrel. Increase attack areas and replace the green barrel's sap slick with an irregular, very slippery ice spill. Make
the wheels vulnerable to ordinary bumper hits, with stronger plow/spike hits and a small damage bonus closer to the cab. Use trailer
physics throughout the race, with tight roll and generous
hitch yaw limited before it wraps around the tractor. Add stronger reactions to passing drivers and consider a bay Yeti knockback swipe.
Make the leaning roadside gift piles spill physics obstacles for up to 15 seconds. The truck breaks the gifts it hits. See `docs/PLAN.md`
for the pending design and `docs/HANDOFF.md` for current behavior. No gameplay implementation in this notes pass.

Two results findings at `eaa81df` to revisit after the gameplay priorities. `BossChase.ApplyHit` credits follower damage on send, even
when the host rejects the claim. `BossChase.WarnAttack` identifies the local dodge candidate by proximity to the target distance, so
the HP check can credit the wrong driver. `tools/check.sh` against Half Grip 0.419 and HalfGripTools 1.0.6, `tools/bosssim` and
`tools/routecheck` passed. The route checker emitted one unused-variable warning. No in-game verification.

**Scaffold:** 0.0.1 (2026-12-03). Santa's Workshop (track index 29) loads a generated 3,125-unit loop in Stadium with the
Mountain Night weather and music. The solo grid uses the five stock AI cars and the lap count is set to one. `Map.TestMode`
enables it in solo runs. Checked against Half Grip 0.419 with HalfGripTools 1.0.6 and the compile stand-in, with zero errors and
warnings. The offline checks used the game's Catmull–Rom sampler, AI lane solver and lap counter. The generated mesh and grid
were rendered and inspected. The owner confirmed the original course loaded and found its 6.1 km loop too long for a quick
finish check. The owner then tested the 0.95 km loop in-game and reported that it looked good. No release yet.

**Yeti:** the owner approved the silhouette with a single point in the chest fur, rounded shoulders and fur covering the hips.
They flagged that the pale coat could wash out under Half Grip's pixelization. `tools/yeti/` now has a 512×512 painted base
color atlas with pale chest fur and slate-blue flanks, limbs and back. The texture is packed into the Blender and GLB files.
The approved geometry is identical. The UV bake, embedded PNG, four model views and 64/32-pixel Blender comparisons were checked.

The owner launches the Workshop course from the multiplayer map picker. The assembled truck now appears on the right
shoulder by the starting straight whenever the Workshop course loads, including multiplayer with `Map.TestMode` off. The owner
approved the preview and asked for one open door during gameplay. The left leaf now repeats the six-second holds and one-second
swings. The right leaf stays shut, and the Yeti leans into the opening with his feet planted. Checked the pose clearances offline,
reviewed the Blender render and compiled against the game and HalfGripTools 1.0.6. The one-door change still needs an in-game check.

The painted sculpt now has a 16-bone rig and the first two attack clips in `tools/yeti/YetiRig.blend` and `YetiRig.glb`.
Both clips were checked offline at 96 samples per second in the rear bay, with the right door shut, 15 mm panel clearance and
the feet planted. The exported GLB was reimported and checked, and the wind-up and release renders were inspected. The mod
compiled against Half Grip 0.419 and HalfGripTools 1.0.6 with zero warnings and errors. The game preview still uses the baked pose.
Nothing from this step was run in the game.

**Short P1 playtest (0.0.2):** The 0.95 km loop has a moving truck with pack gap control, an opening left door, both animated throws,
lane warnings, rear-only gun damage, the health board and a sprint or escape. It runs in solo and in a room with one human.
Stock AI drive the loop while the chase suppresses their shots. The first pass uses a 65-second limit, with an earlier
escape if the truck reaches the exit approach. The normal lap finish still takes the player to results.

**Checked:** `tools/check.sh` passed against Half Grip 0.419 with HalfGripTools 1.0.6 and the stand-in. `tools/bosssim`
exercised gap control, attack timings, the phase gate, timeout and the exit. The exported throws cleared the bay at
96 samples/s and sampled barrel paths cleared the panels. The barrel and throw poses were rendered and reviewed.
The [checked 0.0.2 P1 mod](https://github.com/htubdawg/HalfGripSantasWorkShop/tree/0a97d31609e961ed570f39653cff3a504114089a/SantasWorkshop)
awaits in-game testing. See `docs/HANDOFF.md`.

**Zone gates (0.0.3-dev):** The undressed Stadium loop is about 20,725 game units (6.3 km). Boss health gates are at 80%, 55%, 30% and
0%. Early clears close the door and send the truck ahead. Combat resumes when a strict majority of the registered cars reaches
the next zone. P4 is a quiet drive into the finale. Clearing P5 opens the quiet Arctic exit. The Yeti escapes if he reaches the
village exit with health remaining or the five-minute clock runs out. The combat zones currently share the two P1 attacks.

**Checked:** Compiled against Half Grip 0.419 with HalfGripTools 1.0.6 and the stand-in, both with zero errors and warnings.
`tools/bosssim` checked early and late gates, a split and wrecked pack, the P4 breather, victory and escape. Simulated laps took
181–245 seconds at 85–115 game units/s. The course centerline, road edges and six grid slots were sampled and inspected in an
offline route plot. The owner tried this build and reported the issues below.

**Owner playtest:** Ammo ran out before the next health gate, the truck could not be overtaken for a ram, and the overhand throw
duplicated the long underhand roll. Use a short ammo rollout that pays out on a hit. The current course had no refill,
the combat truck could match the player's speed, and damage only had a gun-ray path.

**Ammo rollout (0.0.4-dev):** The short blue rollout replaces the overhand attack. The Yeti chooses between ammo and underhand rolls
from a new seed each run, with a maximum of two damage rolls in a row. A hit or car contact near the trailer triggers the
stock two-magazine pickup. A successful grant removes the barrel and cancels the 2.35-second fuse. An unclaimed barrel
flashes amber and explodes using the stock area blast. The combat truck eases off within passing range. An equipped plow
or spike damages the boss at the open rear frame. Sprints between phases retain their pace.

**Checked:** Both HalfGripTools 1.0.6 compiles were clean. The sim checked repeatable seeded rolls, ammo reach, overtaking at
85, 100 and 130 units/s, and full laps in 199–257 seconds at the tested driver profiles. The barrel palettes were rendered and
inspected. Refill, fuse and ram behavior still need the in-game checks in `docs/TESTING.md`.

**Owner playtest:** Red barrels needed more physical weight and blue barrels failed to refill ammo. The red roll applied a
fixed velocity kick. The blue pickup compared the player's position to the moving truck, and the stock rack rejected the
entire two-magazine offer if fewer slots were free.

**Barrel physics and refill (0.0.5-dev):** Red barrels switch from the scripted release to a 420 kg rolling rigidbody with a solid collider. The
stock physics and crash code handle deflection and impacts. A blue barrel's pickup window stays at the rollout. A valid
hit or car contact fills the room available in the active gun's native rack, including one clip or loose shell. Successful
refill clears the barrel and fuse.

**Checked:** Half Grip 0.419 compiled cleanly with HalfGripTools 1.0.6 and the stand-in. The sim checked the rollout window
and partial clip and shell refills. In-game rack, detonation and impact checks are in `docs/TESTING.md`.

**Owner playtest:** The truck vanished and appeared at the start of the next phase. The attached 0.0.5-dev log shows a
one-human room with five AI and has no phase telemetry. The prototype explicitly hid the truck through the workshop and
restored it at the finale. Its inter-phase sprint also stopped abruptly.

**Phase attacks (0.0.6-dev):** The truck stays visible on the continuous road until the terminal departure. It eases into the phase
rendezvous using a 165-unit/s sprint limit and a braking approach. P2 adds explosive and sap barrels. P3 and P5 also use
snow clouds, ice, brake-checks and side swipes. The finale starts its special-attack sequence at a different point and has
shorter intervals. Both timed blasts are 16.5 units in diameter, 1.5 lanes across, with fire, sparks and smoke. Physical
car reaction and fog still need validation in Half Grip. See [the effects preview](docs/attack-effects-preview.jpg).

**Checked:** Compiled against Half Grip 0.419 with HalfGripTools 1.0.6 and the stand-in. The sim checked continuous
transfers, zone attack sets, closed-door ram immunity and the blast diameter. The effects were rendered offline and
inspected. Authored Yeti wind-ups and the P4 present-grab set piece are pending.

**Dash indicators:** Six pixel-art sockets sit below the money and targeting LEDs. Ammo and rolling barrels share the
top socket with distinct icons and colours. Brake-check and PIT share the bottom socket. The lights follow the current
wind-up and clear at release or when the phase ends. The sprite atlas was rendered and inspected
([preview](docs/dash-preview.png)), and the mod compiled against Half Grip 0.419 and HalfGripTools 1.0.6.
Cockpit placement and readability at pixelization 4 still need the full-fight playthrough.

**Test route (0.0.8-dev):** The owner clarified that the chase is point to point. The [6.9 km route](docs/chase-layout.png)
runs from the Arctic grid to a separate finish line. The stage measures about 22,620 game units between the lines. The
road, boss, barrels and AI lanes share the open centerline. AI brakes after crossing the finish. Both 0.419 compiles
passed. `tools/routecheck` passed the road mesh, grid, open endpoint, lane and finish-crossing checks.
`tools/bosssim` cleared all six zones in 221–281 seconds. The actual results transition, AI braking and trailer handling
still need verification in Half Grip.

**MiniMap (0.0.9-dev):** The owner saw a straight line across the GPS map joining the start and finish. HalfGripMiniMap
1.2.6 draws every route as a circuit independently of the game's path sampler. Workshop now adapts the loaded renderer
for its own sampled road. The check rendered the actual MiniMap code against the Workshop route and compared the pixels
of a closed test circuit before and after. The false line was gone and the test circuit matched pixel for pixel.
The owner said the updated map looks good.

**Truck contacts, allies and health (0.0.10-dev):** The truck previously had only a rear trigger. Its tractor and trailer now
move separate kinematic bodies along the same path as the visuals. The floor and sides of the trailer leave the raised rear
opening clear for shots. The plow tests the approach through its physics step, and the existing rear-only exposure and cooldown
apply. Stock AI keep their recovery and driving physics. While on course they space themselves behind the truck, move out of
marked lanes and share a shot cooldown. Friendly shots use the exposed rear and require a clear line of sight. `[Yeti] HealthScale`
is read when the authoritative chase starts. It defaults to `1.0` and accepts `0.25` to `4.0`; gate percentages stay fixed.

**Checked:** Both Half Grip 0.419 compiles passed with zero warnings and errors. `tools/bosssim` covered the scaled health and
unchanged gates, and `tools/routecheck` passed. Checked the AI and plow patch targets against the 0.419 decompile. No game run.

**Gift props and ally ammo (0.0.11-dev):** Six roadside gift stacks in the North Pole, Village and finale break on one clear
gun hit. The boxes tumble into the truck's path for six seconds. Crossing active debris briefly slows the truck during combat.
AI teammates take turns shooting from their own limited ammo reserves. A low-ammo teammate can drive over a blue barrel
before its fuse expires. The player gets first chance at a barrel they are about to reach.

**Checked:** Both Half Grip 0.419 compiles passed with zero warnings and errors. `tools/bosssim` checked the debris slowdown,
recovery, phase transfer and AI approach estimates. `tools/routecheck` passed. The [gift preview](docs/gift-props-preview.jpg)
was rendered in Blender and inspected. The in-game shot, debris timing and AI pickup checks are in `docs/TESTING.md`.

**Barrel effects (0.0.12-dev):** The owner pointed to the [Grenade prototype](https://github.com/htubdawg/HalfGripGrenade/blob/dc10736e97c2644e92258bfb5a0f1cae7b723556/Grenade/src/Effects.cs).
Both timed barrels now use the stock car-wreck fire, sparks, smoke and audio, with a warm point light and a road-level shock
ring sized to the 16.5-unit blast diameter. The timed barrel warning gives way to the ring at detonation. If a race cannot
supply the stock prefab, the Workshop renders its own fire, sparks and smoke.

**Checked:** Both 0.419 compiles and `tools/bosssim` passed. The 0.419 stock prefab contains particle systems with collision
and triggers disabled. The [offline fallback preview](docs/barrel-blast-preview.jpg) shows the added flash and ring.
The stock effect, exposure and sound mix still need the full-fight in-game pass.

**Reindeer rescue (0.0.13-dev)**

When a local Workshop driver wrecks, two winter bucks put the car on the route and tow
it back behind the moving pack. The car leaves the pack count during rescue, rejoins in a clear lane and regains driving as the
reindeer unhook and climb away. Wrecks preserve the existing car and its equipment. Solo and one-human hosts use the same flow.
The tow stops short of the finish stripe so the player crosses under their own control.

Both Half Grip 0.419 compiles passed. The boss sim checked staging, moving and stopped packs, a full pack wreck and
finish clearance. The route check passed. The wreck and reset hooks match the 0.419 decompile. The [tow](docs/reindeer-tow-preview.jpg)
and [cockpit framing](docs/reindeer-tow-cockpit.jpg) were rendered in Blender and inspected. Live recovery, vehicle behavior and
pixelized readability are in the full-fight in-game checklist.

**Attack wind-ups (0.0.14-dev)**

Blue ammo barrels use a low rollout. Explosive barrels use an overhead lift with a red glow, and sap barrels use a shorter green
toss. The Yeti beats his chest and breathes frost ahead of a snow cloud, and pounds the platform before laying ice. Brake lamps
still telegraph the truck attacks. The rig, lane warnings and dash use the existing chase clock.

Both Half Grip 0.419 compiles and the boss sim passed. The Blender rig and reimported GLB passed the trailer clearance check
at 96 samples per second with the right door closed. The [wind-up and release frames](docs/yeti-attack-windups.jpg) were rendered and
inspected. Timing and readability with game lighting and pixelization still need the full-fight playthrough.

**Workshop present grab (0.0.15-dev)**

The Workshop phase passes through a lit factory aisle on the existing road. Wrapped gifts move along the conveyor behind the
right-side openings. The Yeti takes a present from the counter and runs through his own loading passage while the truck
continues down the road. The chase clock, player controls and pack regrouping keep running. The present sequence plays once
when the driver approaches the hall during the Workshop phase. A late clear can advance after the pack regroups without
replaying the sequence behind the player.

Both Half Grip 0.419 compiles, the boss sim and route check passed. The route check verified the hall's position and clearance.
The exported clips were checked against the factory floor. The [grab](docs/workshop-grab.jpg) and [escape](docs/workshop-escape.jpg)
were rendered from the driving aisle and inspected. The full-fight in-game checklist still needs a run before multiplayer work.
See [the handoff](docs/HANDOFF.md#next-agent-priorities).

**Front-pass ram (0.0.16-dev):** The owner asked for ice, a slowdown and one ram attempt when the player passes the truck.
During combat, a driver who pulls clear of the cab gets the Workshop frost and reduced grip. The truck briefly matches the
slowed driver, then accelerates and steers toward their lane for one bumper strike. A hit or a miss uses the attempt until
the driver drops behind the full rig. Both 0.419 compiles, the boss sim and the route check passed. The timing, contact and
dodge still need the [full-fight playthrough](docs/TESTING.md#full-fight-playthrough).

**Rolling start and sustained ice (0.0.17-dev):** The owner's truck stalled until the player drove around the back row.
The truck's player-biased gap and the AI's truck-relative formation both commanded a hold at the grid. The truck now enters
from behind at green, independent of the player, and the AI drive out in their grid lanes before forming up. Combat overtakes
now reuse the cold fog and progressively brake the car to a stop. The ram still applies damage and an impulse to the dynamic
car, with a brief slide before the brakes settle it. Fog and brakes end when the trailer clears. Both 0.419 compiles, the boss
sim and the route check passed. The grid clearance, screen effect, braking and contact still need the live playthrough.

**Handover (2026-12-04):** Work moves to `claude-branch-one`. The owner has only run solo tests (one human with AI); no
two-human room has been tried and the fight is still host-only. Plan of action in `docs/HANDOFF.md` (Next agent priorities).

**Truck livery (2026-12-04):** The owner picked a stolen Santa's Workshop rig with hot-rod touches (ideas 1 and 3) over Open
World's WARP paint. `tools/livery/paint.py` paints `SantasWorkshop/textures/truck.png` from the copied WARP atlas: red cab and
chassis, white trailer sides with gold SANTA'S WORKSHOP lettering and three sets of claw marks, candy-cane skirts, icy-blue cab
flames and a HO HO roof fairing. The owner rejected the "YETI!" graffiti: don't add writing from the Yeti. Accessories are
generated by `tools/livery/accessories.py` into `TruckAccessories.cs` and built by `BossTruck.BuildAccessories`: twin chrome
stacks, four roof air horns, a front plow (with a collision box, 2.9 m wide against the cab's 2.46 m; still about 3 units clear of
the grid cars) and red, green, gold and blue bulbs on wires along the trailer's top edges (flat lit colours, no glow). The
[preview](docs/truck-livery.png) was rendered with `tools/livery/preview.py` (no Blender in the cloud session) at full size and 4x
pixelated and inspected. Both checks compile with zero errors and warnings. Not yet seen in game.

**Owner full-fight playtest (2026-12-04, 0.0.17-dev plus livery, solo with AI):**
1. The truck stops dead at each next phase start and holds everyone still until the pack catches up. Cause: between phases
   it sprints to the next zone's rendezvous and waits on the road for a strict majority of cars (PLAN "Between phases it
   sprints far ahead and waits"). Owner's options: smart pacing so it never stops, or loops per phase. Owner also asked for
   a secret route (item 6), which can solve this.
2. The Workshop "sucks" and the present scene is wrong: you pass the Yeti inside while his truck is already far ahead at speed.
   Wanted: the Yeti jumps into the back of the truck with a present just as the first car reaches the area.
3. The Yeti only throws barrels in combat. Proposed health scale `1 + 0.6 * each additional car`, to see whether the fight
   is too short for the other attacks to show.
4. More set dressing, mostly facades along the sides of the track.
5. Ammo barrel fuse too long (now `ChaseBarrel.AmmoFuse` = 2.35 s).
6. The truck gets its own secret route: after each phase it leaves the track, drives out of the players' view to the next
   phase start, and rejoins from the side at an angle.
Owner's answers (2026-12-04): the car scale counts every car, AI included (six cars = 4.0x). Combat resumes when the
**first** car arrives. Fuse about 1.5 s is fine. The Workshop building looks horrible: leave it until the set-dressing stage.
The truck hides off the track between phases and comes onto the track when the first car shows up (this replaces "waits at
the next zone's start" in PLAN). Items 3, 5 and the first-car resume are built in 0.0.18-dev (below). The hidden route waits on
the layout pick; the Workshop scene (2) and facades (4) wait for set dressing.

**Playtest fixes (0.0.18-dev, 2026-12-04):** The owner said to continue the plan. Built the three answers that don't depend on the
layout choice. (5) The ammo barrel's fuse is 1.5 s; the explosive barrel keeps 2.35 s (`ChaseBarrel.AmmoFuse`/`ExplosiveFuse`).
(1, partly) Combat resumes when the first active car reaches the next zone (`BossBrain.PackLeader` replaces the strict majority).
The truck still sprints ahead and waits on the road until then: the hidden route waits on the layout pick. (3) Health scale is the
CFG scale × `1 + 0.6 × (cars − 1)`, counting every registered car, AI included (`BossBrain.FieldCars`, raised by `BossChase.SamplePack`
as the stock grid spawns after the scene callback; health is a percentage, so raising it only changes later damage). Both 0.419
compiles (stand-in) passed with zero errors and warnings. `tools/bosssim` checked first-car arrival, an empty pack, the 1/2/4/6-car
scales, CFG × car scale and that the field never shrinks; `tools/routecheck` passed. The sim's full runs still use scale 1.0, so
the six-car fight length (4.0×, against the five-minute escape) is untested: that is what the owner's next run shows. Not run in game.

**Loop per zone (0.0.19-dev, 2026-12-04):** The owner picked loops over the long chase and the hidden route: "a loop per zone but
not just basic circles... several unique mini tracks with their own personality". Built: Arctic Glacier (fast carousel), North
Pole Crossing (figure eight crossing at grade at the Pole), Village Streets (square blocks, stair-step, chicane), the Toy Works
road (P4 drive-through with the hall, no loop: nothing to clear there) and Frozen Lake (hairpin and esses), joined by connectors
that leave at each loop's fork and merge into the next loop's straight ([layout](docs/chase-layout.png), PLAN "Track").
`LoopCourse` keeps the drive as a list of leg pieces with unrolled distance; the truck commits a lap or the exit 80 units before
each fork; between phases the truck leads the first car out with the doors shut and never stops while the pack moves; combat
resumes when the first car reaches the next loop. Only a time-limit escape remains; after one, every fork is an exit so the pack
drives home. The AI drive the loops themselves until the final exit road (stock driving reads the racing line one way only there).
Gift stacks and the hall are placed on fixed spots of their legs and find their distance for the current lap.
Checked: both 0.419 compiles (stand-in) with zero errors and warnings; `tools/routecheck` (lap lengths 4,455–4,992, corner radii
≥ 138, clearance ≥ 64 between roads outside junctions, a 90° Pole crossing, unrolled distance round-trips within 0.1 over eight
extra laps, grid, racing line, mesh, hall, finish); `tools/bosssim` (no stop while leading out, laps until the gate, exit at the
next fork after a late clear, no escape except the clock, drive home after an escape, full runs 241–308 s at scale 1.0 with two
extra laps). The layout was rendered and looked at. Not run in game. With six cars (4.0× health) the fight will likely run into
the five-minute clock: tuning waits on the owner's run. A gate cleared just after the commit point costs one quiet lap.

**Set dressing (0.0.20-dev, 2026-12-04):** The owner said to add the set dressing. `DressingPlan` places about 2,600 pieces from
the Village and Arctic kits, a theme per zone: walls of ice formations, snowbanks and firs (varied up to 3× size) along the
Arctic Glacier, the Glacier road and the exit; shopfronts, stalls, trees and canes lining both sides of the North Pole figure eight,
with the North Pole and a market tree in the plaza wedges either side of the crossing; cottages, shopfronts, lanterns and fences
along the Village blocks, with a square tree ringed by stalls inside; lanterns, canes and present pallets on the Toy Works road,
with GPT's Santa's Workshop exterior spanning the road just before the hall (the road runs through its opening); ice on the
lake side and cottages and firs on the shore of the Frozen Lake, canes at the hairpin; the North Pole railway and platform beside
the exit straight past the finish (no train yet). Firs and ice fill the snow between roads. Every piece is fitted as an
oriented box against every road sample (≥ 4 units beyond the asphalt), the grid and lights, the gift stacks and the hall, and
against the other pieces. Solid pieces get box colliders; presents and rails don't. The Workshop building itself (the hall
interior) is unchanged. Checked: both 0.419 compiles (stand-in) with zero errors and warnings, `tools/routecheck` with an
independent clearance pass over the final list, `tools/bosssim`; the dressing was rendered in three.js from the kit GLBs and
looked at ([sheet](docs/route-dressing.jpg)). Not run in game: night readability, frame rate with ~2,600 pieces and collider
contacts are in `docs/TESTING.md`.

**Village scenery (2026-12-04):** 21 standalone pieces are ready in `tools/village/models/` and `VillageAssets`. The set
includes three trackside shops, three elf cottages, the Santa's Workshop toy factory exterior, the North Pole centerpiece,
two glossy striped candy canes, three trees, four presents, a gift pallet, a lantern, a market stall and a fence section.
The route dressing pass can attach them through `VillageAssets.Add`. Both 0.419 compiles, the boss sim and route check
passed. Every model was rendered and reviewed in Blender. See the [buildings](docs/village-buildings.jpg),
[props](docs/village-props.jpg) and [placement notes](tools/village/README.md). In-game checks follow scene placement.

**Workshop exterior revision:** The owner asked for a full redesign. The new model is an asymmetrical red clapboard toy
factory with a showroom awning, warm display windows, a wreath and a smaller loading wing. The delivery opening retains
its clearance for the existing course and interior. See the [new exterior](docs/workshop-exterior.jpg).

**Workshop floor alignment:** The owner flagged that the bridge appeared half a floor above the wings. The upper windows,
eaves and continuous floor band now use common heights across the exterior. The bridge starts at the 5.65 m second-story
floor above the loading bay. Both Half Grip 0.419 compiles and the route check passed. See the
[front elevation](docs/workshop-front.jpg).

**Workshop interior dressing (2026-12-04):** The P4 hall now has a lit Toy Works entrance, striped pilasters, a wrapping
bench and paper rolls, a detailed conveyor, a wooden toy locomotive, and gift racks and crates in dispatch. Its four static
scenery meshes are exported from `tools/workshop/dressing.py` as visual geometry using the route shader. Both 0.419
compiles, the route check and the boss sim passed. The export checked clearance around the road and Yeti, and the Blender
rig's present grab and run were sampled for floor clearance. See the [interior renders](tools/workshop/README.md).
Road-speed visibility and in-game lighting still need the [full-fight check](docs/TESTING.md#full-fight-development-checks).

**Arctic and finale assets (2026-12-04).** Authored a fracture-piece ice wall, reusable ice formations and a snowbank, a
2-8-4 Berkshire inspired by Pere Marquette 1225, tender, passenger coach, modular rail and the North Pole platform.
The kit includes a headlamp, aurora, snow and steam textures, train sounds, and Open World's sleigh and five-deer harness.
Both Half Grip 0.419 compiles, the boss sim and the route check passed. The Arctic GLBs were rendered and reviewed, the
effect sprites inspected and the sleigh rebuilt byte-for-byte from the cited source. Route placement, break trigger,
weather playback and ending choreography are pending. See [Arctic assets](tools/arctic/README.md) and [sleigh assets](tools/santa/README.md).

**GPT assets merged (2026-12-04):** `gpt-branch-one` (village scenery kit, rebuilt Workshop exterior, floor alignment, interior
dressing; commits up to `5fbcb2d`) was merged into `claude-branch-one`. Only notes conflicted, both sides kept. The truck
accessories and the GPT `BossTruck.cs` changes merged cleanly. Compiled with the stand-in: zero errors and warnings. The village
pieces are still unplaced; the owner's set-dressing focus is trackside facades. The owner brought GPT's Workshop rebuild
and interior in on purpose: they are the current Workshop assets. Don't rework the Workshop on your own until set dressing.

**GPT Arctic assets merged (2026-12-04):** `gpt-branch-one` commit `ae13c8e` (Arctic ice, Berkshire consist, North Pole
platform, effects, train sounds, sleigh rig) was merged into `claude-branch-one`. Only notes conflicted, both sides kept.
Compiled with the stand-in: zero errors and warnings. The Arctic and sleigh pieces are still unplaced.

**Arctic finale (0.0.21-dev, 2026-12-04):** The owner said to continue the plan; no report on 0.0.20-dev yet. `ArcticFinale` plays
the reward on each machine for its own driver (cosmetic): once the driver is 350 units down the exit road (past the Frozen Lake
turn-off) and the Yeti is beaten, or there is no local fight (a room of two humans), the North Pole train (locomotive, tender,
three coaches) runs in from the east on the rail beside the straight, cruising at 70 units/s and braking at 5 units/s², timed
from the driver's distance and speed to stand 2.5 s before they cross: locomotive 45 units past the finish stripe, middle coach
at the platform. Whistle at the start and at the stop, chuff quickening with speed, bell while braking, pixel steam puffs from the
stack. Santa's sleigh and five bucks follow the line in `FinaleTimeline.SleighLine`: in over the rail, low over the coaches (33
units, coach roofs 13), across the platform, down the road toward the arriving cars at about 40 units and up to the north-west,
at 55 units/s, beside the locomotive 1.5 s after it stops. After an escape there is no train. The rail now runs 2,000 units
past the finish (the train starts out of sight) with a clear 9-unit corridor reserved in `DressingPlan`.
Checked: both 0.419 compiles (stand-in) with zero errors and warnings; `tools/routecheck` (stop at the finish and platform, start
on laid rail, nothing within 9 units of the rail, rail 78 units from every road, the train halts on time and never backs up for
five driver speeds, the sleigh at least 29 units up and 19 above any scenery within 20 units of its line); `tools/bosssim`.
Rendered in the three.js preview and looked at ([sheet](docs/arctic-finale.jpg)). Not run in game: the results screen may cut
the scene short after the finish, sound levels (plain AudioSources, no mixer group) and the sleigh's bank are unseen.

**Arctic start (0.0.22-dev, 2026-12-05):** The owner said to continue the plan; no report on 0.0.21-dev yet. `ArcticStart` builds the
breakaway ice wall (GPT's eight fragments, 1.15× so it covers the 44-unit road and stands 18 units tall) across the staging road at
−134, between the parked truck (bumper at −149) and the back row of the grid (rear at −91). It breaks when the local truck's bumper
reaches it, 0.11 s after green (`BossChase.TruckDistance`; without a local chase, after the same delay from green). `IceWallPlan`
gives each fragment a fixed-seed ballistic flight, a slide, a rest and a sink: the middle pieces go high and wide over the cab, all
land behind the back row and are gone after 10.5 s. No colliders, cosmetic per machine, no ice sound yet. The aurora (`aurora.png`)
is a 220° ribbon 700 units round the camera, 140–420 units up, centred 35° left of the grid's heading, so the camera's far plane
doesn't clip it. It is full over the Arctic start (x ≤ 2,200) and over the Frozen Lake and exit (x ≥ 10,100), faded between, with a
slow brightness swell. Checked: both 0.419 compiles (stand-in) with zero errors and warnings; `tools/routecheck` (wall on the
staging straight and across the road, truck behind it, break delay, fragments rest by −99 against the back row's −91, nothing in
the truck's path at 0.5 s, nothing showing at removal, dressing 94 units clear); `tools/bosssim`. Rendered in the three.js preview
and looked at ([sheet](docs/arctic-start.jpg)). Not run in game: whether fog hides the aurora on the sprite shader, its
brightness, and the burst at pixelization 4.

**Owner playtest (2026-12-05, 0.0.22-dev, solo with AI):** "The phases don't work properly: I got to the last phase and he just drove
off." The owner suspected the Workshop change. Cause found offline (no log attached): the five-minute escape clock
(`BossBrain.TimeLimit` = 300 s), not the Workshop. With six cars the health is 4.0× (owner, 2026-12-04), and `tools/bosssim` with a
six-car field shows the clock running out around the Frozen Lake: at 5 raw damage/s the Yeti reaches the lake at 289 s and escapes at
300 s with 18% left, and the truck then drives off to the exit (`Escape` → `DriveTransfer`, board "YETI ESCAPED"); at 2.5/s it escapes
in the Workshop; it only clears at about 8/s. One car clears in 162–270 s. The clock also runs through the leads between loops, the
Workshop drive and extra laps. Nothing in 0.0.22-dev changed phase logic (only constants were exposed for the ice wall). The 4.0×
scale and the 3–5 minute escape conflict: asked the owner which to change before fixing. Owner's answer: the clock counts only in combat.

**Combat-only escape clock (0.0.23-dev, 2026-12-05):** Owner's pick: the five-minute escape clock counts only while fighting
(`BossBrain.CombatTime`, `State.Chasing`), not during the leads between loops, the Toy Works road, the Workshop or after a clear. The
board's `CHASE Ns` counter shows the combat time left (`BossBrain.TimeLeft`), so it pauses between zones. Health stays 4.0× for six
cars. Checked: both 0.419 compiles (stand-in) with zero errors and warnings; `tools/bosssim` with a new six-car run (4 and 6 raw
damage/s clear every zone with 115 s and 81 s of combat in 387 s and 327 s runs; the clock never moves outside combat) and the old
timeout, late-clear and full-run checks; `tools/routecheck`. Whole six-car runs may now pass five minutes of driving (the owner's
3–5 minute target): tuning waits on the owner's run. Not run in game.

**Owner feedback (2026-12-05, fight tuning):** (1) Too easy: the Yeti can't stop you tailgating the truck and shooting his health
down. Cause: `BossBrain.Tick` only starts an attack when the player is 72–240 units behind (`gap >= 72f && gap <= 240f`), so a
tailgater gets no attacks at all. (2) The truck is jittery and too slow; you can pass it in third gear with a moderate loadout.
Causes: the combat pace is deliberately capped at the player's speed − 20 (`PassingHeadroom`, from the 0.0.4 request to make
overtaking for a ram possible) and at 105 units/s (`CombatSpeedLimit`); the jitter is the truck's visuals and kinematic bodies being
moved only in `FixedUpdate` (50 Hz) with no interpolation, while the camera follows the player's car every frame. Owner's wish: find
the slowest equipped car and make the truck perform slightly worse than it. Game fact: a car's top speed comes from
`CarLink.speedMultiplier` (`Stats.Get(Stat.TopSpeed, carStats.speedMultiplier)`, base 100) and its acceleration from
`CarLink.engineAccel`; `NAutomaticShifter` puts the redline at forward speed / speedMultiplier × gear ratio = 1. Remote players'
loadouts aren't sent by the Multiplayer mod, so in a room each machine must send its own. (3) The Workshop Yeti needs animating. Owner's
idea: two Yetis; the truck picks up the one in the Workshop, who jumps onto the trailer roof and joins the fight with ice magic (no
barrels). Note: no Blender in the cloud session (the rig and clips in `tools/yeti/` were authored in Blender). Questions asked
before building.
Owner's answers (2026-12-05), **recorded as notes only: the owner said not to build them yet**:
- Tailgaters: close-range attacks. A car within about five car lengths of the rear for about 2 s gets a warned (dash light) barrel
  dropped straight off the back or a brake-check: the existing attacks, used up close, instead of none below 72 units.
- Truck pace: from the slowest equipped car's **pace on this track** (what it can actually hold through the loops' corners, not its raw
  top speed on a straight), about 10% slower than that. Not 10% under the raw maximum. Acceleration likewise a little worse.
- Passing: with the truck slower than the slowest car, every car can pass, so passing is not rare (the agent's question assumed it
  would be). The front-pass freeze and ram stay as they are unless the owner says otherwise.
- Roof Yeti's ice magic: both frost bolts at a lane (dash light, lane warning; a hit frosts the screen and cuts grip) and short ice
  walls across one or two lanes behind the truck.
- Also from the same feedback, still to build when the owner says: smooth the truck's motion (pose it every frame or interpolate the
  kinematic bodies) and the two-Yeti Workshop pickup (the second Yeti jumps from the Workshop onto the trailer roof). The jump and
  magic clips need Blender, which the cloud session lacks: ask the owner how to author them before starting.

**BossRoom, host authority (0.0.24-dev, 2026-12-05):** The owner said to continue the plan (fight tuning stays unbuilt). In a room
the host runs the fight as before and every other machine now builds a **follower** chase instead of none (`BossChase` role
Solo/Host/Follower, `BossRoom` messages on the mod's `ctx.Net` channel, pattern copied from Open World's `DeerRoom` at `008ce30`).
The host sends a state ten times a second (truck distance and speed, health, phase, zone, door, combat time, field size, CFG
scale and the road's fork decisions; reliably when phase, zone, forks or field change) and each attack as it starts, aimed at one
of the humans 0–260 units behind the truck in turn (kind, start on the shared race clock, the target's distance, speed and
lane). A follower replays the forks (`LoopCourse.Decide`), eases its truck toward the host's (`BossBrain.Follow`/`FollowTick`)
and plays wind-ups, releases, dash lights and lane marks from the cue. Its gun and ram hits go to the host as claims
(the host applies them; the next state carries the health), gift stacks break locally and through the host for all, and a taken
ammo barrel is cleared everywhere. Follower barrel blasts are visual only (the host's blast should reach the follower's car
through its stand-in: unverified). The host's AI ignore the other humans' stand-ins, which count in the pack and the field; the truck paces the
furthest-forward human. Late loaders say Hello (repeated every 2 s until a state comes). Rescue, ice and the front-pass brakes
stay per machine; only the host's driver is rammed. **Checked:** both 0.419 compiles (stand-in and the real HalfGripTools 1.0.6,
built from its `v1.0.6` tag) with zero errors and warnings; `tools/bosssim` room replay (host and follower brains through the real
messages, 60–180 ms late, every seventh plain state lost, half the hits as claims: same forks and finish, phase within 0.28 s,
truck within 9 units and no step more than 0.76 units off its speed, 8/8 attacks, 685 claims settled, both cleared);
`tools/routecheck`. **Not run in game; never tried with two humans.** Known gaps: if the host finishes or leaves first, the
follower's truck coasts on its last state; the host's front-ram swerve isn't sent; a follower's front pass brings frost and brakes
but no ram. Two-human checklist in `docs/TESTING.md` ("Two-human room").

**Truck pace (0.0.25-dev, 2026-12-05):** The owner said to fix the truck speed now ("fix the truck speed immediately"), building their
2026-12-05 answer: the truck performs a little worse than the slowest equipped car **on this track**. `TruckPace` takes every car's
figures (`CarPace.From`: top speed, grip, downforce and a pull table from the equipped stats, see *Game facts*): this machine's
driver, the host's AI, and each other player's car (sent to the host as a `BossRoom` `Car` message, since loadouts aren't sent by
the Multiplayer mod). In combat the truck's limit is 90% of the slowest car's speed for the road ahead: its top speed on straights,
its bend speed (radius plus the road's 22-unit half width) through corners, with a 40 units/s² approach to each bend over the next
300 units. Its pull is 85% of the weakest car's at the same point (never under 1.5 units/s²). The old caps (player speed − 20,
105 units/s) only apply without any car figures (the offline sims' old runs). The launch through the ice wall is capped the same
way. Gap control is unchanged: the truck still eases off to keep 130 units ahead of a slower player, but a player can only close
on it by driving faster than 90% of the slowest car. Checked: both 0.419 compiles (stand-in and the real HalfGripTools 1.0.6)
with zero errors and warnings; `tools/bosssim` new pace check (a stock car tops out at 98 units/s; with a slower car in the
field the truck runs 61–75, never above 90% of that car's bend speed, never out-pulls it, and that car flat out passes it) and
every earlier check; `tools/routecheck`. The verbose log names each car's figures and the truck's limits. Not run in game:
whether the grip model's bend speeds match how fast cars really take the loops (the pace may need a calibration factor), and AI
with weak kits slowing the truck. Tailgating attacks and smooth motion are still unbuilt.

**Room fixes (0.0.26-dev, 2026-12-05):** The owner said to continue the plan (fight tuning stays unbuilt). Closed two of the
0.0.24-dev room gaps. (1) The host's chase stopped for everyone when the host crossed the line: the game sets `RaceTracker.Ended` at
the crossing (see *Game facts*, Multiplayer room races) and the chase only ran while it was false, so the follower's truck coasted on
the last state; the host's finish also made the Yeti escape. Now, in a room, the host's chase carries on past its own finish while
any other player's stand-in is short of the finish (its driver leaves the pack, targets and rams; the host sees `THE PACK FIGHTS ON`),
and the Yeti escapes, if still standing, only once every player is done, with one last reliable state so the followers show the same
ending. (2) The follower's truck lagged up to 9 units behind the host's under hard braking: it now reads the truck's acceleration from
two states in a row and carries it through the gap (no message change). Checked: both 0.419 compiles (stand-in and the real
HalfGripTools 1.0.6 from its `v1.0.6` tag) with zero errors and warnings; `tools/bosssim` room replay now within 7.0 units (was 9.0)
and 0.47 units a step (was 0.76), its bounds tightened to 8 and 0.6; every other bosssim check; `tools/routecheck`. The finish and room
end paths were checked in the 0.419 decompile (`TrackManager.EndAfterFinishLine`, `EndRace`, `RaceTracker.Ended`) and the Multiplayer
mod at `47d3bab` (`RaceSync.LocalRaceEnded`, `Room.CheckRaceEnd`). Not run in game; still never tried with two humans. Still open:
the host's front-ram swerve isn't sent and a follower's front pass gets frost and brakes but no ram.

**Owner report (2026-12-05, build not named, no log):** "Why is the truck still waiting for everyone when we deliberately switched to
a loop to avoid that?" Causes found in the code (nothing changed yet): the loops removed only the stop at the next zone's start. The
truck still paces the people behind it in three places. (1) In combat `BossBrain.Tick` aims for 130 units (`WantedGap`) ahead of the
human it focuses on (anchor clamped to the pack median, player −32 to +52): target speed = that driver's speed + the gap error, down
to 0, so a slow or stopped driver slows or stops the truck. (2) During the reindeer tow the focus is still this machine's towed car
(`BossChase.Focus`, solo has no other human), so the truck slows to the tow; the AI hold formation behind the truck
(`WorkshopAllies`), so the whole pack crawls with it. (3) Between loops `DriveLead` holds 230 units ahead of the first car and its
speed clamps to 0, so it stops when the leader stops (its comment says crawl; the code doesn't). The 0.0.25 pace limit (90% of the
slowest car) only caps it from above. PLAN "Path and gap" still says the truck eases off when everyone falls behind. Proposed to the
owner: the truck drives its own track pace in combat and between loops and never slows for anyone (brake-checks and the front-pass
ram aside); a car that falls back catches up on the loop, attacks come when it is in range. Owner's answer: never slow.

**Truck never waits (0.0.27-dev, 2026-12-05):** built the owner's answer. `BossBrain.Tick` drops the gap control (the 130-unit
`WantedGap`, the median anchor, the hit surge): in combat the truck's target speed is its own `Cruise()`, `TruckPace.Limit` (90% of
the slowest car for the road ahead) or 85 units/s without car figures (90% of a stock car's 98, was 105). Between phases `DriveOn`
drives at the same cruise with the doors shut (no leader term, never stops). After a gate, forks are exits only until the truck
reaches the next loop (`WantsExit`), so a truck there before the pack laps it until the first car arrives. After the finale clear
the truck flees at sprint speed (165) to the Arctic exit. Only brake-checks, the front-pass ram and gift debris still slow it. The
pack median is no longer used (`SamplePack` returns the leader). Checked: the 0.419 compile (stand-in) with zero errors and
warnings; `tools/bosssim` with its gap-control checks rewritten (a stopped pack: the truck never drops below 85 and is 1,747 units
ahead after 20 s; between loops the first car stops for 20 s and the truck laps the Pole loop, then the fight opens on arrival;
pretend packs now tag along behind the truck out of combat): full runs 325–346 s with 3 extra laps, six-car runs 395–446 s, room
replay within 7.0 units, the pace check; `tools/routecheck`. Not run in game. Runs are now longer than five minutes in the sim
(slower fallback truck, laps while waiting for arrivals): tuning waits on the owner's run.

**Owner report (2026-12-05, after 0.0.27-dev):** (1) "The workshop Yeti never got onto the truck; the truck [should] create a bigger
gap before this point." Cause: the Workshop zone starts only 160 units before the hall and the truck drove the lead-out at its
cruise, so it reached the hall with the pack on its tail; the present grab was triggered by the player's approach while the truck
was already past, and `WorkshopStage.Finish` snapped the Yeti back into the bay (`BossTruck.ReturnYeti`) wherever the truck was.
(2) Barrels should all be physics bodies and larger: only the red underhand roll was a rigidbody (since 0.0.5); the ammo, explosive
and sap rollouts were scripted along the lane, at a 0.75 m drum. (3) Ammo fuse 1 s (was 1.5). (4) One more minute: the combat
escape clock 300 → 360 s.

**Workshop boarding, physics barrels (0.0.28-dev, 2026-12-05):** built the report. `BossBrain.DriveToWorkshop`: after the Village
gate the truck sprints (165 units/s, uncapped pull) and brakes to a 45 units/s crawl (`WorkshopStageLayout.BoardSpeed`) that starts
when the tractor is 27 units into the hall (`BoardStart`) and lasts the scene (9.2 s, `SceneDuration`), to `BoardPoint` (hall
anchor + 440), then cruises on. `BossBrain.WorkshopScene` is the scene's time from the truck's distance alone, so it plays alike on
every machine and the Yeti always meets the bay. `WorkshopStage.PoseScene`: grab at the counter, run to the loading passage, run
out behind the passage screen and past the hall's far end to the take-off (hall frame x 34, z 362), then `BossTruck.LeapYeti`, a 1 s
arc (10 units up) into the moving rear bay; the present goes with him. All barrels (`ChaseBarrel.Release`) become rigidbodies once
they leave the scripted drop behind the rear: heavy 650 kg at 44 units/s with light damping, the rollouts 260 kg slowing to a stop
near the old stop point (damping 2/0.9). Fuse, ammo touch, blast and sap slick use the barrel's real position. Barrels are shown at
1.6× (`ChaseBarrel.Size`, about 1.2 m across; collider and ammo reach scaled). Ammo fuse 1 s. `BossBrain.TimeLimit` 360.
Checked: the 0.419 compile (stand-in) with zero errors and warnings; `tools/bosssim` (complete runs now assert the truck is crawling
at 45 units/s when the scene starts with more than 400 units on the car, and the Yeti lands as the tractor reaches the board point
with the car still behind: 643/598/462 units at the start and 185/104/105 at the landing for 95/100/115 units/s packs; the
slowest pretend pack is now 95, since a pack at exactly the truck's 85 can never close the lead; timeout at 360 s; every other
check); `tools/routecheck` (new: the road stays within 0.0 units of the hall's line to the board point, nothing within 25 units of
the take-off). Not run in game: the leap has no authored clip (it reuses the carry-run pose in an arc), the blast warning ring stays
where the barrel was expected to stop even if a car shoves it, a big barrel may poke through the trailer doors at release, and the
crawl lets a fast car (115) catch the truck in the hall. The paused lamp work was finished next (0.0.29-dev).

**Street lamps (0.0.29-dev, 2026-12-05):** the owner said to continue after 0.0.28-dev; finished the paused plan step. Open World's
decorated street lamp (`StreetLampMesh`, copied from `gpt-christmas-branch` `e3abf22` with the parts of `SignalMesh.Builder` it uses;
the plain lamp and its Christmas trim in one model) stands on the North Pole and Village kerbs: `DressingPlan.Lamps` after the
shopfront rows, every 33 units on alternating sides, 4.9 units past the asphalt, kept only where it fits (clearance 3.5, overlap pad
0.3): 56 on the Pole loop and 64 in the Village, about 45% of the spots, in the gaps between shopfronts and cottages. The front
points left of travel, so the wreath faces the oncoming cars on both kerbs (the roads are one-way). `RouteDressing.PlaceLamps`
builds all 120 as one mesh (UInt32 indices): a point-filtered palette texture for the iron, brass, pine and ribbon, one warm
emissive material for the lantern glass and bulbs, and a 0.33 × 15.8 capsule round each post. Checked: the 0.419 compile
(stand-in) with zero errors and warnings; `tools/routecheck` (the model stays inside its footprint, at least a third of each kerb's
spots filled, nearest dressing 3.6 units beyond the road edge); `tools/bosssim`; rendered in the three.js preview from the exported
mesh (routecheck's fifth file) and looked at ([sheet](docs/street-lamps.jpg)). Not run in game: frame rate (about 124k triangles
more), how bright the bulbs read at night at pixelization 4.

**Ice wall sounds (0.0.30-dev, 2026-12-05):** the owner said to continue the plan (stay on `claude-branch-one`); no report on
0.0.28/0.0.29 yet. Closed the 0.0.22-dev gap "no ice sound": `tools/arctic/effects.py` synthesizes `arctic/ice-crack.wav` (1.8 s:
a bright noise crack, six inharmonic shard tones, a 52/83 Hz groan and a thinning crumble of small clicks) and `ice-thud.wav`
(0.6 s: a thump falling 74 → 44 Hz with a short crunch), 24 kHz mono like the train cues; the existing sprites and train cues
regenerate byte for byte. `ArcticStart` plays the crack from the wall's middle at the break and each fragment's thud at
`IceWallPlan.LandTime` (now shared with `Pose`), on the piece, pitched 0.82–1.10 by index; 3D, linear roll-off, no mixer group (as
the finale). A sound failure leaves the wall breaking silently. The house-lights plan item needed nothing: the Village kit's
facades and cottages already carry eaves bulbs. Checked: the 0.419 compile (stand-in) with zero errors and warnings;
`tools/routecheck` (new: each fragment is in the air 0.05 s before its thud and down at it, landings 0.37–1.23 s); `tools/bosssim`;
waveforms and spectrograms plotted and looked at ([plot](docs/ice-wall-sounds.png)); not listened to (no audio in the cloud
session). Not run in game: loudness against the engines and music.

**Owner report (2026-12-05, North Pole Crossing):** "North Pole Crossing loop is exactly what I don't want, it's just a basic
circle." Cause (layout, no log needed): the figure eight is two 560-unit squares with 250-unit corner setbacks
(`CourseLayout.PoleCorners`), so each lobe has only about 60 units of straight between corners and drives as one constant-radius
circle, twice; the two lobes are mirror images. The owner's 2026-12-04 wish ("a loop per zone, each a unique mini track with its own
personality, never a basic circle") stands: the loop is being redrawn.

**North Pole Crossing redrawn (0.0.31-dev, 2026-12-05):** `CourseLayout.PoleCorners` is now a lopsided figure eight with two halves
of different character, still crossing at 90° at the Pole and keeping the fork, the Glacier road's merge onto the diagonal and the
Pole road: east of the Pole a **dogleg** (right off the fork, then a left against the grain at radius 138, a fast run south, a long
bottom straight and a 45° turn onto the diagonal); west of it a narrow **paperclip** (a climb north beside the plaza, a tight hairpin
of radius about 150 and a 930-unit drag strip home). Lap 5,131 (was 4,469; the Lake is 4,992). The merge now names the loop's last two
corners instead of fixed indices (a corner added broke it once). Checked: the 0.419 compile (stand-in) with zero errors and warnings;
`tools/routecheck` (radius ≥ 138, 64-unit clearance, 90° crossing, round trip 0.11, 70 lamps, the Pole and market tree still in the
plaza, dressing 3.6 units clear); `tools/bosssim` (the phase-transfer test's deadline 65 → 80 s, since a gate cleared just after the
commit now costs a 5,131-unit quiet lap; full runs 330–342 s, about 8 s longer; six-car runs 381–384 s); the [layout](docs/chase-layout.png)
and dressing renders from above and the driver's seat ([sheet](docs/pole-crossing.jpg)) looked at. Not run in game: whether it still
reads as circles, AI at the hairpin and the left-hander.


**Owner report (2026-12-05, after 0.0.31-dev, no log):** (1) respawns don't work ("in multiplayer?"); (2) ammo barrels don't sync in
multiplayer, players can't collect them; (3) roads too slippery; (4) wanted: a player far behind the pack when a phase ends is brought
back by the reindeer; (5) the truck rammed the player off the start and carried them away from the pack for a long time; (6) the
wall-breaking sound is too glassy. Causes found (nothing changed yet):
1. The owner launches from the multiplayer map picker, so even a solo run is a room, and in a room the Multiplayer mod runs its own
   wreck flow (`RaceSync.WatchWreck` at `47d3bab`: WRECKED, then a respawn at the wreck spot after its countdown, or spectating, by the
   room's rule) beside the reindeer tow: the tow starts at 1.2 s, then the mod's respawn snaps the car back to the wreck spot. And on
   every machine the rescue also "towed" the mod's stand-ins (a wrecked player's or AI's stand-in is killed by the mod), revived them
   as AI (`InsideTrackState`) and kept dead ones from being destroyed (`KeepAllyCar`), beside the mod's fresh stand-in and its own AI
   respawn (`RespawnAi`).
2. Each machine rolls its own physical barrel. The host's AI took the host's barrel whenever they reached it first (only the host's own
   driver had first claim), which cleared it on every machine; stand-ins (kinematic, infinite mass) shoved each machine's barrel away
   from where the car it stands for actually was; and the ammo fuse is 1 s (owner, 0.0.28), about 0.64 s on the road.
3. No surface of its own on the road: Mountain Night's snow weather takes it to 1.0^1.1 × 0.95 = 0.95 of a dry road, and the snow
   shoulder to 0.64; the Workshop ice patch only applies during frost, sap and slicks.
5. The truck starts at its 96 units/s launch speed down the road's centre at green. Its tractor is a kinematic body: a car that drifts
   in front of the plow is pushed ahead of it at the truck's speed with nothing to let it go.
6. `tools/arctic/effects.py` `ice_crack`: a high-passed noise crack, six ringing shard tones at 1.9–7.4 kHz and 90 crumble clicks at
   1.9–6.4 kHz: glass, not ice.

**Respawns, barrels, grip, start, ice sound (0.0.32-dev, 2026-12-05):** built the report above.
1. `RoomWrecks` patches the Multiplayer mod's `RaceSync.WatchWreck` (by name, prefix) to stand aside while a Workshop chase runs here,
   so in a room the reindeer recover this machine's driver as in solo, and the other machines see the stand-in follow the tow (no
   wreck message, no stand-in killed). If the patch can't be applied the room's rule handles the wreck and the fetch (4) brings the
   driver back. The rescue no longer touches enemies in a room at all (stand-ins are their owners'; the host's AI follow the room's
   respawn or spectate rule), and `KeepAllyCar` only holds wrecked cars outside rooms.
2. The host's AI leave an ammo barrel to any human (the host's driver or a measured stand-in) who can reach it as soon
   (`WorkshopAllies.CollectAmmo(humans)`); each machine's barrel ignores collisions with the room's stand-ins (`ChaseBarrel.StandIns`).
   The 1 s fuse stays (owner's).
3. The road has its own surface, grip 1.2 (`Track.RoadGrip`, a `HandlingModifier`: 1.2^1.1 × 0.95 = 1.16 after the weather, about 22%
   better than before); the waypoints carry it for the stock line's AI corner speeds, and the truck's pace reads car grip through it.
4. Between phases (`State` not `Chasing`) a driver more than 400 units (`TowRules.CatchUpGap`) behind the pack's tail is fetched by the
   reindeer to 25 units behind it, not healed, at most once per 12 s after a tow lets go. The pack's tail for every tow is now the
   rearmost car within 250 units of the leader (`TowRules.PackTail`), not the rearmost car on the road.
5. `BossTruck.Contact`: while the truck launches through the grid every local car ignores its colliders, and each gets them back once
   it no longer overlaps the truck (`Physics.ComputePenetration`; car bodies are convex). Any time after, a car touching the tractor's
   nose and moving with it for 0.6 s is pushed 9 units/s sideways and ghosted the same way until clear.
6. `ice_crack` redone: a low-passed crack, a 95 → 38 Hz whump, nine splitting cracks under 2.4 kHz, 70 low chunk grains, a roar and the
   groan, all through a 3.2 kHz low-pass; `ice_thud` lost its high tones. Energy above 2.5 kHz: crack 40% → 6%, thud 9% → 0.1%.
Checked: both 0.419 compiles (stand-in and the real HalfGripTools 1.0.6 from its `v1.0.6` tag) with zero errors and warnings;
`tools/bosssim` (new pack-tail and fetch checks, everything else unchanged); `tools/routecheck`; the other generated Arctic files
regenerate byte for byte; [waveforms and spectra](docs/ice-wall-sounds.png) of old and new sounds looked at, not listened to.
`WatchWreck` checked in the Multiplayer mod at `47d3bab`, `HandlingModifier`, the line's grip scale and convex car colliders in the
0.419 decompile and Tokyo scene dump. Not run in game; never tried with two humans.

**Owner report (2026-12-05, after 0.0.32-dev):** "we literally have this problem solved in the open world" (item 2, the barrels). Right:
0.0.32 still had each machine roll its own barrel and only tried to keep them apart. Open World's rooms share a physics body by
having one machine hold it and the others play back its states (`TrafficStandIns.cs`, `TrafficRoom.Playback`).

**Room barrels the Open World way (0.0.33-dev, 2026-12-05):** the host alone simulates the barrel (it is the authority on projectiles)
and sends its body 15 times a second, unreliably (`BossRoom.Msg.Barrel`, layout `Version` 2: attack number, the host's real-clock
stamp, position, rotation, velocity). A follower's barrel (`ChaseBarrel.Echo`) is scripted from the Yeti's hand to the road as before,
then a kinematic copy without a collider played back from those states by `BodyPlayback` (Open World's `Playback` copied from
`008ce30`, unchanged but its name and the traffic's lying-still flag). Touches and shots on the copy are the follower's ammo claim to
the host (already there: the host clears it everywhere); a follower's car moves the real barrel through its stand-in on the host, so
0.0.32's "barrels ignore stand-ins" is taken out again. The host's AI still leave a barrel to a human who can reach it as soon. Follower
fuse blasts stay visual (the host's blast reaches stand-ins). Checked: both 0.419 compiles (stand-in and real HalfGripTools 1.0.6) with
zero errors and warnings; `tools/bosssim` with a new playback check (the host's rollout sent through the real messages, 40–160 ms late,
every fifth lost: the follower's copy within 2.7 units of the host's body, steps within 0.61) and every other check; `tools/routecheck`.
Not run in game; never tried with two humans. Watch for: a follower's car passing through the copy while the host's stand-in shoves
the real one about 0.1–0.2 s later.

**Owner report (2026-12-05, after 0.0.33-dev):** "Why would you [give the copy no collision] when, again, we solved this in open world"
and "the parked cars have collision detectors". Cause: 0.0.33 copied only half of Open World's pattern (the holder and the playback) and
left the copy without a collider. Open World keeps the copy solid and kinematic, and its contact physics turns a drawn car into a
real body on the machine whose car is about to touch it (`TrafficPhysics.Contact`, `Sweeps`, 0.3 s ahead and 2 units more).

**Barrel taken on contact (0.0.34-dev, 2026-12-05):** built that. In a room the barrel is one physics body on one machine
(`BossRoom.BarrelHold`): the host holds it from the throw; every other machine draws a solid kinematic copy played back from the
holder's states (`BodyPlayback`, sent by whoever holds it, 15 a second). A machine whose driver (on the host, an AI car too) is about to
touch the copy (`ChaseBarrel.AboutToTouch`, Open World's `Sweeps` copied into `BarrelRules`) takes the body at once
(`TakeHere`/`FromRemote`, at the newest state's velocity) and claims the take from the host (`Msg.Take`); the host settles first come
(`Msg.Holder` to all, layout `Version` 3) and answers a losing claim with the holder, so that machine lets go (`ToRemote`). The
holder's fuse blast is the real one (the others' visual); touches and shots still claim ammo through the host. Checked: both 0.419
compiles (stand-in and real HalfGripTools 1.0.6) with zero errors and warnings; `tools/bosssim` (new: a take race of two claims settled
first come and followed by the loser, later takes and another barrel's, touch sweeps in, beside and short; the playback check);
`tools/routecheck`. Not run in game; never tried with two humans.

**Threat targeting (0.0.35-dev, 2026-12-05):** the owner said to continue the plan (stay on `claude-branch-one`); no report on 0.0.34-dev
yet. Built the owner's decision "Threat targeting" (PLAN "The Yeti and his truck"), which had stayed at plain turns since 0.0.24:
`Threat` (no Unity types) keeps each human's accepted hits for 20 s and picks each attack's target from the humans in reach (this
machine's driver, then the stand-ins 0–260 units behind the truck): with a seeded 50% roll the top damage dealer of the last 20 s,
otherwise one of the others at random, never the same driver twice running while another is in reach. Drivers are named by room peer
id: the sender of a hit claim on the host, `RemoteCar.PeerId` for a stand-in (read by name; checked at the Multiplayer mod's `47d3bab`:
the same id `ModBus` hands HalfGripTools as the sender), 0 alone. AI teammates' hits lower the Yeti's health but don't count as threat.
Alone nothing changes (one candidate). Checked: both 0.419 compiles (stand-in and the real HalfGripTools 1.0.6 from its `v1.0.6` tag)
with zero errors and warnings; `tools/bosssim` new `CheckThreat` (a lone driver always, nobody in reach none, three humans with one
dealing most: 44% of 400 attacks to the top dealer, 109 and 113 to the others, never twice running, the same seed repeats, damage
forgotten after 20 s, two humans alternate) and every earlier check; `tools/routecheck`. Not run in game; never tried with two humans.

**Owner (2026-12-05, after 0.0.35-dev):** "do all of these things immediately": the RPG mod's explosives (source
`4l3x4nd3r0/HalfGripMods` `mods/RPG`; "reduced damage if it's too much, just calculate the ammo × damage compared to a shotgun"),
tailgating attacks, smooth truck motion, the room ram cue, the two-Yeti pickup with the roof Yeti's ice magic, the Workshop building
rework, and the per-car results **last**. This lifts the 2026-12-05 "notes only, don't build yet" on the fight-tuning answers.

**RPG rockets (0.0.36-dev):** `RpgBlasts` patches the RPG mod by name at scene load (`HalfGripRpg.RpgProjectile`, checked at `47d3bab`:
private `Update`, `Explode(Vector3, Vector3, EnemyController)`, `spent`, public static `Falloff(float)`). A rocket whose step crosses the
trailer's rear face (`BossTruck.RearCrossing`, the gun shots' outline) goes off there, since the rear has no collider; after every
`Explode` a Yeti reachable from the blast (door open, blast in the bay or behind with a straight line through the open half,
`BossTruck.BlastReach`) takes `Stats.Get(WeaponDamage, rpg.damage)` × the RPG's falloff × `RpgBlasts.Scale` × the guns' 0.34. The scale
is the shotgun card's damage × capacity × loads over the RPG card's, at most 1 (logged once). The stock gun-ray patch skips the
launcher (`IsRocket`), so a trigger pull doesn't also count as a bullet. Followers' blasts go to the host as claims. Rockets don't
break gift stacks or take ammo barrels. Checked: the 0.419 compile (stand-in) with zero errors and warnings. Not run in game, and
the actual numbers (the shotgun card's capacity and loads) are only known at run time: the verbose log's `Workshop RPG:` line.

**Tailgating attacks (0.0.36-dev):** the owner's 2026-12-05 answer, built. `BossBrain.Tick`: a car (the truck's focus: this machine's driver
alone, the furthest-forward human in a room) 58–125 units behind the tractor (the trailer's rear is about 55 behind it, so from just off
the rear doors out to five car lengths) for 2 s (`CloseGap`, `CloseMinGap`, `CloseHold`) gets a close attack, up to 1.5 s before the next
ordinary one would be due: the heavy barrel off the back (`Underhand`, its usual dash light and lane mark), alternating with a brake-check
in the zones that have them (Village and finale). `CloseAttack`/`CloseTarget` aim it at the car close behind (`BossChase.CloseCandidate`),
not by threat. Checked: `tools/bosssim` new `CheckTailgate` (60 and 115 units: 7 and 4+ close attacks in 24 s, drops only in the Arctic and
at the Pole, drops and brake-checks in the Village; none at 30 units alongside or 130 at range) and every earlier check; the 0.419
compile. Not run in game.

**Smooth truck (0.0.36-dev):** the owner's jitter report (2026-12-05), built. The rig is still posed in the physics step (`BossTruck.Pose`,
its kinematic bodies with it), which also keeps the last two step poses; `BossChase.LateUpdate` draws it each frame the way the player's
car body is drawn (`BossTruck.Render`, read from the car's `Rigidbody.interpolation` at run time since the scene dumps don't show it):
between the steps when the car interpolates (Unity's own `(Time.time − fixedTime) / fixedDeltaTime`), one step ahead when it
extrapolates, unchanged without either. `ToStep` puts the exact step pose back at the start of each physics step, so the fight's own reads
are unchanged; reads between steps (gun rays, rockets) see what the player sees. A jump over 40 units (a follower's snap, the truck
reappearing) isn't drawn as a slide. Checked: the 0.419 compile. Not run in game.

**Owner question (2026-12-05, during the 0.0.36-dev list):** "why can't the AI claim the ammo barrels?" Causes found in
`WorkshopAllies.CollectAmmo` and `ChaseBarrel` (nothing changed yet):
1. Almost no time: the 1 s ammo fuse (owner, 0.0.28) counts from the throw, and the first 0.36 s is the scripted drop
   (`RollEntryTime`), so a barrel is on the road for about 0.64 s. A teammate is only sent if it can arrive before
   `timeLeft − 0.35` s, re-checked every step: at release it must already be within about 0.3 s (some 30 units) of the barrel's stop
   point and near its lane, and the window shuts entirely after about 0.3 s. Teammates hold 36–67 units behind the trailer (+25 per row).
2. Humans first: while any human can reach it within 0.7 s (a solo player close behind almost always can) no teammate is sent.
3. Only nearly empty teammates go (`LowAmmo` 2 of 7); they only spend ammo on the shared shot cooldown, so few ever get there.
4. Teammates aim at the old scripted stop point (`StopDistance`), not the physics barrel's real place (barrels are bodies since 0.0.28),
   and the claim needs a real touch.
Proposed (keeps the 1 s fuse): pick the collector at the wind-up (about 1 s before the throw) and keep it committed, drop the 0.35 s
margin, let a teammate below full go when no human is closer, steer it to the barrel's real position. Or count the fuse from landing
(changes the owner's fuse: needs the owner's answer).

**Room ram cue (0.0.36-dev):** closes the last 0.0.24 room gaps (the host's swerve wasn't sent, a follower's front pass got no
ram). Where the fight is decided (alone or the host), `BossChase.DecideRam` gives whoever passes the truck (this machine's driver, or on
the host any human's stand-in) one ram per pass, one at a time (`passUsed` per driver, cleared once they drop behind the rig;
`BossBrain.BeginFrontPass`/`FrontPassWindow`); `Focus` returns the target, so the truck matches and lunges at them. The state carries
`RamSeq`/`RamTarget`/`RamActive`/`RamLane` (layout `Version` 4, reliable on change), so every machine draws the same swerve
(`BossTruck.Pose(ramming:)`). The target's own machine runs the frost, the brakes (`IceBrakes` reads `LocalIced`, so the host's car no
longer brakes for another player's ram) and the strike: a follower starts its ram from the state (`FollowRam`), works out its lunge
(`BossBrain.FollowFrontRam`) and tells the host it struck (`Msg.RamDone`), and the host lets the truck pull away. Checked: both 0.419
compiles (stand-in and the real HalfGripTools 1.0.6) with zero errors and warnings; `tools/bosssim` new `CheckRoomRam` (the state's ram
fields, RamDone and Burst round trips; a follower's ram winds up, lunges only at its stopped car and ends on the strike) and every
earlier check; `tools/routecheck`. Not run in game; never tried with two humans.

**Owner report (2026-12-05, answer to the AI ammo question):** "the barrel already barely does anything because the fuse is too long,
the bots are avoiding the barrels and it seems like they just drive right through them when they don't." So: don't lengthen any fuse.
Causes: the explosive's fuse was 2.35 s, so it went off well after the cars had passed; nothing but the physics contact made a barrel
act on a car, and the AI cars (scale 1.5, a box collider riding on raycast suspension; the barrel lies about 4 units tall) evidently
ride over or punt it with no consequence (the layer matrix couldn't be read here to rule out a missing contact). The bots dodging
marked lanes is the plan's design (PLAN "AI teammates").

**Barrels act on touch, AI take ammo (0.0.36-dev):** `ChaseBarrel.TouchCars`, on the machine holding the barrel, for the player's car
and (alone or on the host) the AI's: a touch (the same segment test as the ammo touch, a longer body for the AI) sets the barrel off
whatever the physics did. The explosive blows at once (real `AreaBlast`), its fuse is now 1 s like the ammo's; the sap splashes its
slick under the car; the heavy roll does 14 crash damage and a 7 units/s jolt to each car it hits, once per car, and is knocked on;
an AI teammate below full takes an ammo barrel. A blast or slick set off by a car goes to the room (`Msg.Burst`, holder to all,
reliably) so every machine shows it and clears its copy. `WorkshopAllies.CollectAmmo`: the collector is picked during the wind-up
from the expected stop (`ChaseBarrel.AmmoPickup` with the time to the throw), from every teammate below full (emptiest first, no more
2-of-7 rule), kept once picked while it can make it, judged against the fuse with no margin, steered at the barrel's real place once it
is on the road, and a human who can reach it as soon still goes first. Checked: the 0.419 compile (stand-in) with zero errors and
warnings, `tools/bosssim`, `tools/routecheck`. Not run in game.

**Owner (2026-12-05, two-Yeti phase):** "2 yeti phase, 1st yeti hides and can't take damage, slightly opens doors to drop barrels at reduced
rate." So after the Workshop pickup (the finale, P5) the roof Yeti is the one to hit and casts the ice magic (frost bolts at a lane, short
ice walls across one or two lanes behind the truck); the Yeti in the trailer stays behind the doors, immune, and only opens them a crack
to drop a barrel, less often than before.

**Two Yetis (0.0.36-dev):** built the owner's two-Yeti phase. The Workshop Yeti's run now ends with a leap onto the trailer's **roof**
(a second rig, `BossTruck.roofYeti`, 14 units in from the rear at roof height), seated there for the finale (P5, the Frozen Lake) on every
machine (`SeatRoofYeti`; at once on one that missed the scene). In the finale (`BossBrain.TwoYeti`): the bay Yeti can't be hurt
(`BayExposed` false) and the doors open only to `DoorAjar` (0.4) and only for a barrel, which comes through the crack at the leaf's free
edge (`ReleasePoint(ajar)`); the roof Yeti is open to shots, rams don't reach him, RPG blasts and allied shots aim at him
(`ShotRoof`, `RoofBlastReach`, `RoofCrossing`; `RoofExposed`). The finale's rotation (`TwoYetiAttacks`) is frost bolt, barrel, ice
wall, brake-check, frost bolt, barrel, ice wall, side swipe: barrels 2 of 8 (5 of 21 in the sim against every one before), alternating
ammo and a hazard (explosive, sap, heavy roll). A tailgater there gets a frost bolt or brake-check, no extra barrel. `RoofMagic` (new):
the **frost bolt** is a glowing ice block thrown from the roof Yeti's hand at the target's lane (lane mark, dash light with the snow
cloud's socket, frost breath at 0.62 s), landing after 0.45 s; a driver in that lane gets the frosted view and the ice grip for 3 s
(`ChaseEffects.FrostHit`, "FROZEN!"). The **ice wall** pops up one block (9 wide, 7 tall, 3 deep) across the target's lane, every
other time two lanes side by side, ahead of the target and at least 75 units behind the truck (dash light with the ice slick's socket);
it stands 6 s and sinks; a car driven on this machine that meets it shatters it for 10 damage and loses 40% of its speed. The AI
steer round standing walls as round marked lanes. The roof Yeti plays the chest-beat and ground-pound clips (no new clips: no Blender
here). Checked: both 0.419 compiles (stand-in and real HalfGripTools 1.0.6) with zero errors and warnings; `tools/bosssim` new
`CheckTwoYeti` (bay never exposed, doors never past 0.4, roof open except in the front-pass freeze, about one barrel in four) and the
finale's attack set; `tools/routecheck`. Not rendered (the roof rig uses the approved sculpt and clips, the ice pieces are plain boxes;
no Blender in the cloud session) and not run in game: the roof Yeti's place and scale on the trailer, the bolt and wall at night.

**Workshop hall rework (0.0.36-dev):** the owner's list item (the old hall shell "looks horrible", 2026-12-04). The hall's shell is now
`WorkshopHall` (no Unity types): a timber barn with a gable roof (ridge 24 units over the factory side's x 17, timber planks, a snow
layer, rafters every 18 units, tie beams, king and queen posts at the lamp rows, stepped red gable boards at both ends), red board walls
over a green wainscot with cream trim, moonlit four-pane windows in the outer wall's bays without a sign, a wreath above each of GPT's
striped pilasters, pine garlands swagged pilaster to pilaster along both sides of the aisle with red, green, gold and blue bulbs (above
the GLB's own bulb strings), red, green and gold pennants on four lines across the aisle, gold-framed lanterns, a plank floor on the
factory side. `WorkshopStage.BuildHall` builds it as one mesh with a submesh per palette colour (623 boxes) and a collider on each solid
box (the same walls, floor, sill, lintel and partitions as before); the conveyor, counter, lights and GPT's interior and exterior GLBs
are unchanged. Checked: both 0.419 compiles (stand-in and real HalfGripTools 1.0.6) with zero errors and warnings; `tools/routecheck`
new hall check (nothing over the road below 14.2, lowest 14.27 against the trailer's 13.56; nothing beside it nearer than 0.72 past
the road edge; the factory windows open); `tools/bosssim`; rendered with the new three.js preview `tools/workshop/hall.mjs` together
with GPT's dressing GLB and factory front, and looked at ([sheet](docs/workshop-hall.jpg)). Not run in game: brightness at night
with the game's lights and pixelization, frame rate (one mesh, about 15k vertices).

**Per-car results (0.0.36-dev):** the last item of the owner's list (PLAN "Results"). `RunStats` (no Unity types) keeps a row per car:
damage it did the Yeti (this machine's accepted hits alone or on the host, the hits it sent as a follower; each AI teammate's shots on
the host), dodges (an attack aimed at the driver, ammo rolls aside, that leaves the car unhurt 2.5 s after its release), respawns (the
car's health reaching zero; AI wrecks on the host) and its time on the race clock at the finish (AI: when their drive distance passes
the finish). Medal by time, only when the Yeti was beaten: gold to 5:45, silver to 6:45, bronze beyond (`RunStats.GoldTime`/
`SilverTime`; the offline runs finish in 330–395 s; tuning waits on the owner). `ResultsCard` draws the table with IMGUI on the left of
the screen 4 s after this machine's driver crosses the line (the train and sleigh stay in view) for 40 s, updating as the others finish:
this driver on top, the other humans, then the AI as Elf 1 to 5. In a room every machine sends its own row every 3 s (`BossRoom.Msg.Result`,
reliably; its name read from the Multiplayer mod's Steam persona by name), the host also the AI's; a human's row is taken only from that
human's machine, the AI's only from the host. Checked: both 0.419 compiles (stand-in and real HalfGripTools 1.0.6) with zero errors and
warnings; `tools/bosssim` new `CheckResults` (row order, Elf names, medals, the clock, the message round trip, a long name cut, a broken
row refused) and every earlier check; `tools/routecheck`; the card's layout mocked in Chromium with the same columns and colours and
looked at ([mock](docs/results-card.png); IMGUI itself can't be drawn outside the game). Not run in game: whether the stock results
screen or the room's scene change cuts the card short, the font and size at pixelization 4.

