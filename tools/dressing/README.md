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
