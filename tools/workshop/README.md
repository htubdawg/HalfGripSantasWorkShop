# Workshop interior preview

The hall covers an open-road straight in the Workshop phase. The corridor and floor live in
`SantasWorkshop/src/WorkshopStage.cs` and `WorkshopStageLayout.cs`. The runtime uses the existing Yeti skin and two actions
authored in `tools/yeti/rig.py`.

Render from the repository root with Blender 4.3 after exporting the Yeti rig.

```sh
blender -b --python-exit-code 1 -P tools/workshop/preview.py -- tools/yeti/YetiRig.glb docs
```

The tool reimports the rig, samples its descent and running cycle for floor clearance and renders the counter and the route
to the loading passage. The preview represents the modeled openings and aisle. In-game lighting and moving cockpit readability
are checked in [the full-fight checklist](../../docs/TESTING.md#full-fight-development-checks).
