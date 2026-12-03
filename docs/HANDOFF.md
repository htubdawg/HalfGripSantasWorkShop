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

- The owner approved the Yeti silhouette and asked for more coat variation so Half Grip's pixelization would preserve its form.
  The same 7,000-triangle sculpt now has a painted 512×512 atlas and nearest-neighbour sampling. The updated Blender source, GLB
  and standalone PNG are in [tools/yeti](../tools/yeti). The [preview](yeti-preview.jpg) includes four views and a side-by-side
  Blender comparison at 64 and 32 pixels tall. The body UVs were repacked to remove overlaps in the provisional unwrap.
  The coat has yet to be seen under the game's pixelization pass.

- The [trailer rear assembly](../tools/trailer) is modeled using Open World's 53-foot dry van dimensions. It has a fixed rear
  frame, a shallow blackout liner, a treaded platform and two separately hinged doors with modeled interior bracing. The GLB
  starts shut and includes one opening clip. The `Yeti stand` marker sets the boss 1.0 m in from the rear. The current sculpt
  fits in the neutral pose with about 12 cm of headroom. The [Blender preview](trailer-preview.jpg) shows the same model open
  with the Yeti, open with the bay exposed, and closed. The GLB was inspected and reimported to check its animation. The mod
  still compiles against Half Grip 0.419 and HalfGripTools 1.0.6 with zero warnings and errors.

- `BossTruckPreview` places a stationary tractor trailer on the right shoulder of the Workshop course near the grid. It uses
  Open World's truck shell and WARP livery with the flat rear face clipped away, the rear assembly in its place, and the neutral
  Yeti standing in the bay. The doors cycle automatically every 14 seconds, holding six seconds at each end. The preview is
  scenery-only. The owner launches from the multiplayer map picker, so the preview now follows the Workshop scene build in
  both multiplayer and solo. Each client runs the cosmetic door loop locally. `tools/trailer/export_cs.py` regenerates the
  packaged mesh data. The change compiles against Half Grip 0.419 and HalfGripTools 1.0.6. The multiplayer scene still needs
  an in-game check. See the [test checklist](TESTING.md).

## Next

Check the parked preview in Half Grip for door clearance, silhouette and coat readability. Rig the Yeti next and check
clearance during wind-ups and throws. Then move on to the scripted chase. See [PLAN.md](PLAN.md).
