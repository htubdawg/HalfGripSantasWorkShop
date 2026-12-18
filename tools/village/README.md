# Village scenery kit

The 21 original [GLBs](models/) import as individual meshes in Blender or any glTF editor. The same source builds the packed
mesh data used by HalfGripTools. The [buildings and landmarks](../../docs/village-buildings.jpg) and
[holiday props](../../docs/village-props.jpg) sheets show all the models.

| Set | Pieces |
| --- | --- |
| Trackside facades | Bakery, toy shop and post office. Shallow models with front signage and snow-topped sides. |
| Elf homes | Gingerbread, mint and plum cottages. Full-depth models with front doors and side windows. |
| Landmarks | Santa's Workshop toy factory with an open loading bay and a clear 16.4 m wide × 5.65 m high opening, and a 12.4 m North Pole centerpiece. |
| Candy canes | Red-and-cream and mint-and-cream striped canes with rounded hooks. |
| Trees | Snowy fir, decorated Christmas tree and a 10.5 m market-square tree. |
| Presents | Four wrapped boxes and a loaded pallet. |
| Street dressing | Lantern, market stall and a fence section. |

## Placement

The GLBs are in metres, Y up, with their front along +Z and placement pivots at ground level. The canes pivot at the stem,
the workshop pivots in the centre of its offset loading bay and other assets pivot at their base centre. The fence post centres are
4.12 m apart. The workshop roof is about 7.2 m deep. Place it in front of the drive-through hall far enough
forward to clear the existing building geometry.

The game source is [VillageModels.cs](../../SantasWorkshop/src/VillageModels.cs). Use
`VillageAssets.Create(parent, shader)` with the course's existing lit shader, then
`Add(VillageAsset.BakeryFacade, localPosition, localRotation)` on the returned library. The position takes game units.
The loader scales each mesh at 3.3 units per metre and shares meshes and palette materials between the copies. Destroy the
library root to release them. Add colliders during route dressing wherever gameplay calls for them.

## Rebuild

From the repository root with Blender 4.3+ and Pillow. Omit the arguments after the script path to skip rendering.

```sh
blender -b --python-exit-code 1 -P tools/village/build.py -- /tmp/village-renders
python3 tools/village/sheets.py /tmp/village-renders docs
```

The generator checks ground pivots, face validity, triangle budgets and the workshop opening. Runtime mesh packing reuses
the in-repo trailer exporter.
