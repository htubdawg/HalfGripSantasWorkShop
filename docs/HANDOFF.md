# Handoff

## Where things stand (2026-12-03)

- The owner wants ongoing track work pushed to `gpt-branch-one`. Pull requests are on hold until the owner requests one.
- Milestone 1 is implemented. `SantasWorkshop` is registered as track 29 and built in Stadium. The test loop is 3,125 game units
  (about 0.95 km), with stock AI, one lap, and Mountain Night weather and music. Turn on `[Map] TestMode` to try it in a solo run.
  The map is also listed for Multiplayer selection. Six-slot fill in a room is still governed by the Multiplayer mod's room settings.
- The owner confirmed the original course loaded and reported that its length put the finish out of reach for a quick test.
  The owner tested the 0.95 km loop in-game and reported that it looked good. The full Christmas route keeps the 3–5 minute design target.
- Compiled with `tools/check.sh` against the Half Grip 0.419 references and both HalfGripTools 1.0.6 and the stand-in, with zero
  errors and warnings. An offline check sampled the route with the game's Catmull–Rom method, tested the baked lanes and mesh
  winding, and ran the game's lap counter from all six slots. The [mesh and grid preview](test-course.png) was rendered and
  inspected. See [TESTING.md](TESTING.md) for the owner’s feedback and the detailed checklist. No release.
- Claudeinoid was readable at `505618f8f90c5e61e271b7708d51b759052645a0`. The Yeti's texture needs the UV exports from the actual
  Yeti sculpt. Keep the human source and the deer tools as references for that handoff.

- The owner's latest direction is to focus on the Yeti. The standalone signed-distance sculpt, Blender source and GLB are in
  [tools/yeti](../tools/yeti), with a [rendered preview](yeti-preview.jpg). The chest coat tapers to a single central point,
  the shoulders are rounded, and the back coat covers the hips. Its neutral pose, provisional UVs and vertex-colour coat
  are for model review. The 7,000-triangle body is closed and connected. The GLB was reopened in Blender and the four preview views were inspected.

## Next

Review the Yeti silhouette, then rig it and prepare the final texture atlas. The trailer's open interior and platform are
separate modeling work. Chase gameplay can follow the completed models. See [PLAN.md](PLAN.md).
