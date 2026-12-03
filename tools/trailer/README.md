# Trailer rear bay

[TrailerRear.blend](TrailerRear.blend) is the editable model. [TrailerRear.glb](TrailerRear.glb) starts with the doors closed
and includes the one-second `Open trailer doors` clip. Each leaf has its own hinge origin and swings 113° to the outside.
The fixed rear frame carries the sill and reflectors. Ribbed door interiors frame a 1.9 m deep blacked-out bay with a treaded
platform. `Yeti stand` marks the base of the Yeti at floor height, 1.0 m in from the rear and facing the pursuing cars.

The assembly fits the 53-foot van from `htubdawg/HalfGripOpenWorld/tools/truck/truck.py` at
`008ce305da0c8991e85a5bee0bd0cc6b51bfc48e`. Its origin is on the ground under the trailer kingpin. Blender uses +Y aft,
while the GLB is Y-up and +Z forward, with +X on the driver's side. The van's rear plane is 15.24 m aft. When adapting the
Open World shell, omit its full-width rear face and fit this assembly at the same origin. The preview uses a simple shell and
the existing Yeti sculpt for scale. Those objects are added by the render script.

## Rebuild and preview

Use Blender 4.3 and run from the repo root.

```sh
blender -b --factory-startup --python-exit-code 1 --python tools/trailer/build.py -- /tmp/trailer
blender -b /tmp/trailer/TrailerRear.blend --python-exit-code 1 --python tools/trailer/render.py -- /tmp/trailer
```

[Open, empty bay, and closed views](../../docs/trailer-preview.jpg)
