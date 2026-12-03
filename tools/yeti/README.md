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
