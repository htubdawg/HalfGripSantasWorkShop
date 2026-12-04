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
