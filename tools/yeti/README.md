# Yeti sculpt

The Blender source and GLB export show the 2.47 m tall boss in a neutral stance. The model is built in metres, with its soles at the origin
plane. In Blender the face points toward −Y, and in the GLB it points toward +Z with Y up. The body has UVs and a vertex-colour coat
for review. The face uses separate eye and canine meshes. The sculpt is ready for silhouette review before rigging and atlas painting.

Rebuild from this directory with Blender 4.3 (its Python includes NumPy).

```sh
blender -b --factory-startup --python-exit-code 1 --python sculpt.py -- /tmp/yeti
blender -b /tmp/yeti/Yeti.blend --python-exit-code 1 --python render.py -- /tmp/yeti
```

The build follows Claudeinoid's `sculpt/sculpt.py` workflow at `505618f8f90c5e61e271b7708d51b759052645a0`. Surface extraction
uses `HalfGripOpenWorld/tools/deer/meshtools.py` at `008ce305da0c8991e85a5bee0bd0cc6b51bfc48e`. The anatomy, carved face and
fur volumes are authored for this Yeti. Blender decimates and unwraps the resulting surface.

The body mesh has 7,000 triangles. It was checked for a single closed surface, consistent winding and nondegenerate faces.
The GLB was reimported into Blender to verify its UVs and vertex colours. All four preview angles were rendered and inspected.

[Model preview](../../docs/yeti-preview.jpg)
