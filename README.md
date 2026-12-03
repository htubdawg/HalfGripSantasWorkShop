# HalfGripSantasWorkShop

**Version 0.0.1** · for Half Grip 0.419 · needs [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6+

A Christmas track for [Half Grip](https://store.steampowered.com/app/4163270/): one lap at night through the Arctic, the North Pole,
Santa's Village and Santa's Workshop, raced as a team. Six cars (players through the Multiplayer mod, the rest AI) chase a Yeti who
fights them from the back of a souped-up tractor trailer, through five phases, before the pack rolls out into the Arctic to see a steam
train pull into the North Pole with Santa's sleigh close behind.

**In development.** The first test course is a flat 0.95 km loop with one lap and five stock AI cars in solo play. Set `TestMode = true`
under `[Map]` in the mod's config to start a solo race, or select Santa's Workshop in multiplayer. See the [course preview](docs/test-course.png) and [plan](docs/PLAN.md).
In either mode, the boss truck is parked on the right shoulder by the starting straight. Its left rear door cycles automatically
and reveals the Yeti peeking out beside the closed door. See the [truck preview](docs/trailer-preview.jpg).

## Install

1. Install [HalfGripTools](https://github.com/4l3x4nd3r0/HalfGripTools) 1.0.6 or later.
2. Copy the `SantasWorkshop` folder into `<game>\BepInEx\HalfGripMods\`.
3. Optional: the RPG mod's explosives also hurt the Yeti.

If something does not work, `BepInEx\LogOutput.log` in the game folder should have `Loaded Santa's Workshop 0.0.1`.
