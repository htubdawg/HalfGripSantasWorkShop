# HalfGripSantasWorkShop

Version **0.0.17-dev** · for Half Grip 0.419 · needs [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6+

A point-to-point Christmas track for [Half Grip](https://store.steampowered.com/app/4163270/) at night through the Arctic, the North Pole,
Santa's Village and Santa's Workshop, raced as a team. Six cars (players through the Multiplayer mod, the rest AI) chase a Yeti who
fights them from the back of a souped-up tractor trailer, through five phases, before the pack rolls out into the Arctic to see a steam
train pull into the North Pole with Santa's sleigh close behind.

The truck stays visible as it drives between zones. North Pole adds explosive and sap barrels. The Village adds snow clouds,
ice slicks, brake-checks and side swipes. The finale mixes them at a faster pace. Timed barrels mark a blast 1.5 lanes across,
then go off with a warm flash, flying sparks, smoke and a pale shock ring. Claim a blue barrel near its drop point to refill
the available ammo slots and cancel its fuse. See the [full-fight checks](docs/TESTING.md#full-fight-development-checks).

The [6.9 km test route](docs/chase-layout.png) runs from a six-car Arctic grid to a separate finish at the Arctic exit.
Amber shoulder stripes mark each zone entrance. Six cockpit lights signal the Yeti's attack wind-ups.
When HalfGripMiniMap 1.2.6 is installed, its GPS and screen map draw the Workshop road with separate endpoints.
The tractor and hinged trailer have solid collision bodies. Shoot a roadside gift stack ahead of the truck to scatter presents in
its path and briefly slow it down. Watch the trailer for distinct cues before the blue ammo roll, red explosive, green sap,
snow breath and ice pound. AI teammates take turns firing through the open rear bay and drive over blue barrels when low
on ammo. Set `[Yeti] HealthScale` in the mod CFG to change how much damage the shared bar takes to empty.
`1.0` is the default and a room uses its host's setting. Two reindeer tow wrecked drivers back behind the pack. In the Workshop, drive past the conveyor windows to see the Yeti
take a present and run through the loading passage. At green, the moving truck enters from behind the pack and passes between the
grid columns. Pulling ahead of the cab during combat frosts the view and brakes the car to a stop. The truck tries one ram, and the
ice holds until the trailer passes. The build logs `Loaded Santa's Workshop 0.0.17-dev`.

## Earlier short P1 prototype

Drive the 0.95 km Stadium loop with the moving Yeti truck. Dodge an overhand barrel and a rolling barrel, then shoot the
exposed Yeti through the open left rear door. Watch the health board, the phase gate and the truck's sprint. Finish the lap
for the chase outcome.

1. Install [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6 and copy the [checked 0.0.2 `SantasWorkshop` folder](https://github.com/htubdawg/HalfGripSantasWorkShop/tree/0a97d31609e961ed570f39653cff3a504114089a/SantasWorkshop)
   into `<game>\BepInEx\HalfGripMods\`.
2. Host a room as the only human and select Santa's Workshop in the Multiplayer map picker. Equip a gun before starting.
   For a solo run, set `[Map] TestMode = true` in the mod's config.
3. Follow the [short playthrough](docs/TESTING.md#short-p1-chase). The other phases, co-op synchronization and RPG damage are
   planned for later builds.

If something does not work, `BepInEx\LogOutput.log` in the game folder should have `Loaded Santa's Workshop 0.0.2`.
