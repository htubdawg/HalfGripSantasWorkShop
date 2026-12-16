# Truck livery

The Yeti's stolen Santa's Workshop rig: red cab, white trailer with gold lettering and claw marks, candy-cane skirts, icy-blue
flames (owner, 2026-12-04; no writing from the Yeti). Run from the repo root:

| Script | What it does |
|---|---|
| `paint.py` | Paints `SantasWorkshop/textures/truck.png` over `truck-warp.png` (Open World's atlas, source and commit in the script) |
| `accessories.py` | Writes `SantasWorkshop/src/TruckAccessories.cs`: stacks, roof horns, plow and trailer bulbs. Never edit the output by hand |
| `preview.py` | Renders the shell and accessories with the painted atlas, full size and 4× pixelated, without Blender |

```bash
python3 tools/livery/paint.py
python3 tools/livery/accessories.py > SantasWorkshop/src/TruckAccessories.cs
python3 tools/livery/preview.py docs/truck-livery.png
```

Look at the preview before handing a change over. [docs/truck-livery.png](../../docs/truck-livery.png) is the current one.
