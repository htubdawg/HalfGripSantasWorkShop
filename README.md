# Santa's Workshop

Version **0.0.111-dev** · for Half Grip 0.419 · needs [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6

A cooperative Christmas chase at night for [Half Grip](https://store.steampowered.com/app/4163270/). Six cars (players through the
Multiplayer mod, the rest AI) chase a Yeti who fights from the back of a souped-up tractor trailer, from the Arctic through the
North Pole, Santa's Village and Santa's Workshop, where a second Yeti jumps onto the trailer roof. Beat the Yetis and destroy their truck within 6:30 of combat.

> **Early release.** The whole run plays, from the Arctic ice wall through both Yetis, Santa's resupply and the truck crash to
> the train at the finish, but the mod is still being worked on. It is made for **Multiplayer rooms**; solo play isn't supported
> yet. Expect rough edges, and please report them with your log (see Troubleshooting).

## Features

- **One shared boss fight.** The Yeti's health and the current zone show on the standings board. Health gates at 80%, 55% and 30%
  close the trailer door and the truck drives on. Reindeer pull every car to the next zone's start and release the pack together.
- **Readable attacks.** Blue-banded ammo barrels with a cartridge stencil, red explosive barrels and sky-blue ice barrels, snow clouds, ice slicks, brake-checks and side
  swipes. Watch the Yeti and truck for wind-ups and the road for marked hazards.
- **Ammo on the road.** Shoot or drive into a blue-banded ammo barrel near its drop point to refill the free slots of your gun and cancel its
  fuse. Unclaimed ammo barrels damage cars within 18.7 game units. Red barrels blast two lanes across, and sky-blue ice barrels leave a slippery ice spill.
- **Damage through the open rear.** Shoot the Yeti through the open left door, or ram the rear frame with a plow or spikes.
  Overtake the cab in combat and the truck ices you and tries one ram.
- **AI teammates** follow the truck in lanes, take turns firing into the bay and pick up ammo barrels when low on ammo.
- **Reindeer rescue.** Two winter bucks bring wrecked drivers back to the pack. They also pick up healthy drivers who fall
  more than half of a combat loop behind the boss.
- **Workshop set piece.** Drive through the hall as the second Yeti grabs a present and leaps onto the trailer roof. In the
  next fight he is the one to hit, with frost bolts and ice walls, while the Yeti in the bay stays out of reach.
- **Final truck fight.** Once the roof Yeti falls, Santa drops ammo presents at the quarter- and three-quarter-lap marks each lap. Target the truck while dodging its rams and the
  temporary ice strip it leaves behind.
- **Shootable gift stacks.** Hit any box or the brace to scatter solid presents across one side of the road. The truck breaks
  the pieces it hits.
- **Arctic start.** The truck bursts through an ice wall behind the grid at green, under the northern lights.
- **A loop per zone.** Each zone is a short track of its own, joined by roads, from a six-car Arctic grid to a separate finish
  line. The optional HalfGripMiniMap 1.2.6 draws the open road.
- **The North Pole train.** Destroy the truck and take the Arctic tow. A steam train runs in beside the finish road and stands
  at the station as you cross the line.

## Install

1. Install [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6.
2. Copy the `SantasWorkshop` folder into `<game>\BepInEx\HalfGripMods\`, or install it with the
   [jMods](https://github.com/htubdawg/jMods) pack.
3. Start the game. `BepInEx\LogOutput.log` should contain `Loaded Santa's Workshop 0.0.111-dev`.

Play it in a room of the [Multiplayer mod](https://github.com/4l3x4nd3r0/HalfGripMods), which adds the room and map picker.
Every player needs the same build of this mod. No other mod is required; the optional RPG mod's rockets also hurt the Yeti.

## Play

- **Room.** Host a room and pick Santa's Workshop in the Multiplayer map picker. Use the same build on both machines. The host
  runs the fight and the AI and settles hits and ammo claims.
- Solo play isn't supported in this release. (`[Map] TestMode` puts solo races on the course for development only.)
- Equip a gun before starting.

## Settings

In `BepInEx\config\` (the mod's CFG):

| Setting | Default | What it does |
|---|---|---|
| `[Map] TestMode` | `false` | Development only: starts solo races on the Santa's Workshop course. Solo play isn't supported yet. |
| `[Yeti] HealthScale` | `1.0` | Scales boss health, `0.25` to `4.0`, on top of the automatic 60% per car past the first (AI included). Six cars give 4×. A room uses its host's setting. |
| `[Truck] CruiseSpeed` | `158` | Maximum combat cruise on the stock speedometer scale. The truck brakes for bends. Read at the start of each chase. A room uses its host's setting. |
| `[Debug] VerboseLog` | `false` | Writes detailed lines, including phase transitions, to the BepInEx log. |

The mod adds no keys.

## Troubleshooting

If the track is missing or misbehaves, check `BepInEx\LogOutput.log` for the `Loaded Santa's Workshop` line and any warnings from
Santa's Workshop. Turn on `[Debug] VerboseLog` and send the log with the report.

## For developers

The mod ships as C# source that HalfGripTools compiles at game start. `CLAUDE.md` describes the layout and rules,
[docs/HANDOFF.md](docs/HANDOFF.md) where work stands, [docs/PLAN.md](docs/PLAN.md) the design and
[docs/TESTING.md](docs/TESTING.md) the in-game checks. Offline checks are in `tools/` (`check.sh`, `bosssim`, `routecheck`).
