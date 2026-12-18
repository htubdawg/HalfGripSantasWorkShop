# Yeti sculpt and coat

The Blender source and GLB show the 2.47 m tall boss in a neutral stance. The model is built in metres, with its soles at ground
level. In Blender the Yeti faces −Y. In the GLB he faces +Z with Y up. The eyes and canines are separate meshes.

The body uses [Yeti-coat.png](Yeti-coat.png), a 512×512 sRGB base-color atlas with nearest-neighbour sampling. The pale chest and
ruff contrast with slate-blue flanks, forearms, shins and back. Fur strokes are painted in rest space, so they carry across
chart seams. The texture is packed into both model files. The original `Coat` vertex colors are retained in Blender as a paint
guide.

## Rebuild the coat

Use Blender 4.3. To rebake the current model using its saved UVs, run from this directory.

```sh
blender -b Yeti.blend --python-exit-code 1 --python paint_coat.py -- /tmp/yeti
blender -b /tmp/yeti/Yeti.blend --python-exit-code 1 --python render.py -- /tmp/yeti
```

If you rebuild the sculpt, install `xatlas==0.0.11` and NumPy in a regular Python environment and pass that environment's Python
executable to the bake step. This generates new UVs for the new geometry.

```sh
blender -b --factory-startup --python-exit-code 1 --python sculpt.py -- /tmp/yeti-sculpt
blender -b /tmp/yeti-sculpt/Yeti.blend --python-exit-code 1 --python paint_coat.py -- /tmp/yeti "$(command -v python3)"
```

The sculpt follows Claudeinoid's `sculpt/sculpt.py` workflow at `505618f8f90c5e61e271b7708d51b759052645a0`. Surface extraction
uses `HalfGripOpenWorld/tools/deer/meshtools.py` at `008ce305da0c8991e85a5bee0bd0cc6b51bfc48e`.

The painted model retains the approved 7,000-triangle body. The atlas raster was checked for overlaps, the GLB was checked
against the standalone PNG, and the model was inspected from four angles. The small-size comparison uses 64- and 32-pixel
figures in Blender as a proxy for the game's pixel grid.

[Model and pixel-scale preview](../../docs/yeti-preview.jpg)

## Throw rig

[YetiRig.blend](YetiRig.blend) binds the painted sculpt and facial details to a 16-bone armature. It opens with the
`Overhand throw` action active. Switch actions in the Action Editor to see the heavy roll, low ammo rollout, explosive lift,
sap toss, chest beat and ice pound. These clips start and end in the same guarded pose. The Yeti moves through the trailer’s
open left leaf while both feet stay planted.

[YetiRig.glb](YetiRig.glb) contains the skin, packed coat, seven attack clips, and the Workshop present grab and carry run. Blender starts actions at frame 1 at 24 fps.
The GLB starts at time zero. The original overhand throw releases at frame 25 (1.000 s). The other clips release at frame 24
(0.958 s). The Blender actions mark these frames with a `Release` marker.

Rebuild and check from the repo root with Blender 4.3.

```sh
blender -b tools/yeti/Yeti.blend --python-exit-code 1 --python tools/yeti/rig.py -- /tmp/yeti-rig
blender -b tools/trailer/TrailerRear.blend --python-exit-code 1 --python tools/trailer/check_throws.py -- /tmp/yeti-rig/YetiRig.blend /tmp/yeti-rig/preview
blender -b tools/trailer/TrailerRear.blend --python-exit-code 1 --python tools/trailer/check_throws.py -- /tmp/yeti-rig/YetiRig.glb /tmp/yeti-rig/glb-preview
```

The check samples the meshes and foot positions at 96 samples per second with the left leaf fully open and the right leaf shut.
It checks 15 mm of clearance from the rigid bay panels and allows the soles to contact the deck. Run it with `--check-only`
to skip renders or `--new` to inspect the five new attacks. Rebuild the runtime data with [the trailer exporter](../trailer/README.md#rebuild-the-in-game-meshes).

[Original throws](../../docs/yeti-throws-preview.jpg) · [New wind-ups and releases](../../docs/yeti-attack-windups.jpg)

The factory clips play on a separate floor beside the road. The grab uses frame 17 to align the gift with the right hand,
then the carry run cycles until the Yeti reaches the loading passage. See the [Workshop preview instructions](../workshop/README.md).
