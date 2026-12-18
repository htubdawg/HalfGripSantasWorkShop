# Route dressing preview

`SantasWorkshop/src/DressingPlan.cs` decides every scenery piece along the loops and roads (no Unity types). The game builds
it with `RouteDressing.cs` from the Village and Arctic kits. `tools/routecheck` checks the final list independently (clearance
from every road, the factory front over the Toy Works road) and writes it out for this preview.

The preview loads the kit GLBs into three.js in the preinstalled Chromium (no Blender needed) and renders the views in
[views.json](views.json): driver's-eye shots along each loop and a few overviews. Game coordinates are left-handed, so the page
negates z and turns each piece by `180° − yaw`; signs reading the right way round confirm the mapping.

```bash
npm install --prefix /tmp/three three@0.170.0
dotnet run --project tools/routecheck -c Release -- /tmp/legs.csv /tmp/placements.json
node tools/dressing/render.mjs /tmp/three/node_modules/three /tmp/legs.csv /tmp/placements.json tools/dressing/views.json /tmp/dressing-renders
```

The lighting is a flat night stand-in, not the game's: check placement, scale and facing here, and colours and readability in
the game at pixelization 4. [docs/route-dressing.jpg](../../docs/route-dressing.jpg) is the current sheet.

The Arctic finale has its own views: pass a third file to routecheck and to the renderer, which then draws the standing train,
the sleigh's flight line (red) and the sleigh at the line sample each view names. The preview's sleigh facing is approximate;
in the game the team faces along the line. [docs/arctic-finale.jpg](../../docs/arctic-finale.jpg) is the current sheet.

The Arctic start has its own views too: a fourth file from routecheck holds the grid, the parked truck, the ice wall and each
fragment's pose over time (`IceWallPlan`). Each view in [views-start.json](views-start.json) names a time after the break
(`"wall"`, negative for the intact wall). Cars and the truck are boxes; the aurora ribbon follows the camera as in the game.
[docs/arctic-start.jpg](../../docs/arctic-start.jpg) is the current sheet.

The street lamps are built in code (`StreetLampMesh`), not from a GLB: give routecheck a fifth file and the renderer an eighth
(`-` skips the finale and start files). [docs/street-lamps.jpg](../../docs/street-lamps.jpg) is the current sheet.

```bash
dotnet run --project tools/routecheck -c Release -- /tmp/legs.csv /tmp/placements.json - - /tmp/lamp.json
node tools/dressing/render.mjs /tmp/three/node_modules/three /tmp/legs.csv /tmp/placements.json tools/dressing/views.json /tmp/lamp-renders - - /tmp/lamp.json
```

```bash
dotnet run --project tools/routecheck -c Release -- /tmp/legs.csv /tmp/placements.json /tmp/finale.json
node tools/dressing/render.mjs /tmp/three/node_modules/three /tmp/legs.csv /tmp/placements.json tools/dressing/views-finale.json /tmp/finale-renders /tmp/finale.json
```

```bash
dotnet run --project tools/routecheck -c Release -- /tmp/legs.csv /tmp/placements.json /tmp/finale.json /tmp/start.json
node tools/dressing/render.mjs /tmp/three/node_modules/three /tmp/legs.csv /tmp/placements.json tools/dressing/views-start.json /tmp/start-renders - /tmp/start.json
```
