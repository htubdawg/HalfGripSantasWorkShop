# Workshop interior

The drive-through hall and action are assembled by `WorkshopStage.cs` and `WorkshopStageLayout.cs`. The factory
dressing is authored in `dressing.py` and is available as [WorkshopDressing.glb](WorkshopDressing.glb). Its four meshes
share the hall origin, with +Z down the driving aisle, Y up and dimensions in metres. The game loads the same meshes
from `WorkshopDressingModels.cs` and scales them to its 3.3 units per metre.

From the repository root with Blender 4.3+:

```sh
blender -b --python-exit-code 1 -P tools/workshop/dressing.py
blender -b --python-exit-code 1 -P tools/workshop/preview.py -- tools/yeti/YetiRig.glb docs
```

The mesh generator checks the full driving corridor and the Yeti's path through the loading bay. The preview reimports
the existing Yeti rig, samples both action clips for floor clearance and uses the same dressing geometry. The renders show
the [entry](../../docs/workshop-entry.jpg), [present grab](../../docs/workshop-grab.jpg),
[toy assembly](../../docs/workshop-assembly.jpg) and [dispatch](../../docs/workshop-escape.jpg) from the driving aisle.

## Hall shell preview

The hall's walls, roof, windows, garlands and bunting are boxes in `SantasWorkshop/src/WorkshopHall.cs` (no Unity types).
`tools/routecheck` checks them against the road and the trailer and, given a sixth file, writes them out; `hall.mjs` renders
them with this folder's dressing GLB and the Village kit's factory front in the preinstalled Chromium (no Blender needed):

```bash
npm install --prefix /tmp/three three@0.170.0
dotnet run --project tools/routecheck -c Release -- /tmp/legs.csv /tmp/placements.json - - - /tmp/hall.json
node tools/workshop/hall.mjs /tmp/three/node_modules/three /tmp/hall.json tools/workshop/hall-views.json /tmp/hall-renders
```

The white box in the aisle is the trailer, for scale. [docs/workshop-hall.jpg](../../docs/workshop-hall.jpg) is the current sheet.
