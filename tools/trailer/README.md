# Trailer rear bay

[TrailerRear.blend](TrailerRear.blend) is the editable model. [TrailerRear.glb](TrailerRear.glb) starts with the doors closed
and includes the one-second `Open trailer doors` clip. Each leaf has its own hinge origin and swings 113° to the outside.
The P1 chase drives the left leaf and plays the Yeti's two throw clips through that opening.
The fixed rear frame carries the sill and reflectors. Ribbed door interiors frame a 1.9 m deep blacked-out bay with a treaded
platform. `Yeti stand` marks the base of the Yeti at floor height, 1.0 m in from the rear and facing the pursuing cars.

The assembly fits the 53-foot van from `htubdawg/HalfGripOpenWorld/tools/truck/truck.py` at
`008ce305da0c8991e85a5bee0bd0cc6b51bfc48e`. Its origin is on the ground under the trailer kingpin. Blender uses +Y aft,
while the GLB is Y-up and +Z forward, with +X on the driver's side. The van's rear plane is 15.24 m aft. The runtime exporter
omits its full-width rear face and trims its side, roof and underside to meet the new frame. The chase uses the same truck
geometry and livery and places the skinned Yeti at the stand marker.

## Rebuild and preview

Use Blender 4.3 and run from the repo root.

```sh
blender -b --factory-startup --python-exit-code 1 --python tools/trailer/build.py -- /tmp/trailer
blender -b /tmp/trailer/TrailerRear.blend --python-exit-code 1 --python tools/trailer/render.py -- /tmp/trailer
```

## Rebuild the in-game meshes

Use Python 3.11 or newer and run from the repo root.

```sh
python3 tools/trailer/export_cs.py > SantasWorkshop/src/BossModel.cs
cp tools/yeti/Yeti-coat.png SantasWorkshop/textures/yeti-coat.png
```

`open-world-truck.json` is copied from `tools/truck/truck.json` and `tools/livery/truck-warp.png` (the source of the
painted `SantasWorkshop/textures/truck.png`, see `tools/livery/`) from `OpenWorld/textures/truck.png` in `htubdawg/HalfGripOpenWorld` at `008ce305da0c8991e85a5bee0bd0cc6b51bfc48e`.
The exporter reads the rear assembly and animated `YetiRig.glb` and adapts them to Unity's coordinates using the same mirroring and
winding as Open World's `OpenWorld/src/TruckMesh.cs` at that commit. The packed data stores vertices, normals, UVs and
submeshes in little-endian order. The generated C# also carries four joint weights per Yeti vertex, the rest hierarchy and
the two clips sampled at 24 fps. The mod uses the two packaged PNG atlases.

[Assembled truck and rear views](../../docs/trailer-preview.jpg)
