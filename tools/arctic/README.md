# Arctic and North Pole rail assets

The [editable GLBs](models/) and the generated [game meshes](../../SantasWorkshop/src/ArcticModels.cs) share the same geometry. Models are in metres, Y up, +Z forward. The game mesh loader applies 3.3 units per metre. The existing Village kit supplies the [striped pole and snowy fir](../village/README.md).

| Asset | Contents |
| --- | --- |
| Breakaway ice wall | Eight closed fragments and separate pivots in `BreakawayIceWall.glb`. The intact wall spans about 14 m and reaches 4.8 m. `ArcticModels.WallPieces` gives its fragment centres relative to the ground pivot. |
| Arctic scenery | Snowbank, stepped ice shelf and an ice-spire cluster. Each has a ground pivot. |
| Berkshire train | Original low-poly interpretation of Pere Marquette 1225 with a 2-8-4 wheel arrangement, tender and repeatable passenger coach. The assembled GLB shows two coaches. Individual GLBs include the rolling stock bodies, axle sets and coupling rods. |
| North Pole railway | Repeatable 6 m straight rail section with 1.435 m gauge and railheads at 0.30 m. The station is an 18 m platform with a heated shelter. Its open boarding edge is on the local −X side. |
| Atmosphere and train effects | A horizontally tileable aurora curtain, three snow sprites and three steam puffs, plus original bell, whistle and chuff recordings and the ice wall's crack and fragment thud, synthesized as 24 kHz mono PCM ([waveforms](../../docs/ice-wall-sounds.png)). |

## Assembly

Use `VillageAssets.Add(ArcticAsset, ...)` for ice pieces, the rail mesh or the platform. The ice wall's fragments are rigid visual meshes. Bring their local pivots over from `ArcticModels.WallPieces` when building an intact wall and use the same meshes for the moving pieces when the scene triggers the break.

`BerkshireConsist.Create` assembles two to four coaches, the tender and the locomotive. Its `Cars` are independent transforms at railhead height. Call `TurnWheels` with signed distance travelled in game units to turn the axles and move the coupling rods. The locomotive has a warm headlamp and exposes `SteamOutlet` for a particle emitter. The reference GLB shows a straight, coupled train with its wheels sitting on the railhead plane.

The [effect files](../../SantasWorkshop/arctic/) are ready to load when the stage is wired. Sample the aurora with horizontal repeat and vertical clamp on a sky ribbon. Use the snow and steam images as single-row, three-frame sprite sheets. Read the train cues with `SleighAssets.ReadPcm`. The chuff cycle has four pulses in 1.8 s so playback can follow one cycle of the drivers.

The [sleigh source kit](../santa/README.md) covers the companion flyover asset and its five-buck harness.

## Rebuild and preview

Run from the repository root with Blender 4.3+ and Python 3 with Pillow.

```sh
blender -b --python-exit-code 1 -P tools/arctic/build.py -- /tmp/arctic-renders
python3 tools/arctic/effects.py docs/arctic-effects.jpg
python3 tools/santa/export_sleigh.py
```

The mesh generator checks triangle areas, fragment closure, railhead height and the wheel arrangement. See the [ice kit](../../docs/arctic-ice.jpg), [engine](../../docs/arctic-engine.jpg), [train](../../docs/arctic-train.jpg), [station platform](../../docs/arctic-platform.jpg) and [effect textures](../../docs/arctic-effects.jpg).
