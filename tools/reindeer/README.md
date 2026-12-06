# Workshop reindeer rescue

The winter buck data comes from `OpenWorld/src/DeerModel.cs` in [HalfGripOpenWorld at e3abf22](https://github.com/htubdawg/HalfGripOpenWorld/tree/e3abf22fee80d1deac9aeefc391f863dfa99f1fa).
The rig and palette follow `OpenWorld/src/Deer.cs` and the gallop follows `OpenWorld/src/SantaFlyover.cs` at that revision.
The Workshop ships the mesh, skeleton and poses in `SantasWorkshop/src/DeerModel.cs`.

For model changes, regenerate the data with the pinned Open World `tools/deer/export_cs.py`, update the Workshop namespace and
its provenance header, then render the formation and driver view. Run this from the Workshop checkout with Blender and the
pinned Open World checkout beside it.

```sh
blender -b -P tools/reindeer/preview.py -- ../HalfGripOpenWorld/tools/deer docs
```

The images use a scale car proxy for framing. The road surface, game lighting, and actual cockpit are checked in Half Grip.
The cockpit preview uses the camera position and vertical FOV in the HalfGripRefs 0.419 Tokyo dump. Pass `--lead` and `--lift`
after the output directory to render another clearance pose using the dimensions reported by `tools/routecheck`.
