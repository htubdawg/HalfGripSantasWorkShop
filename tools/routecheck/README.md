# Route check

Builds the course from `CourseLayout`, `LoopCourse`, `TestRoute`, `DressingPlan` and the other no-Unity route code in
`SantasWorkshop/src/` and checks it offline. It needs the game DLLs from the sibling `HalfGripRefs` checkout (or
`-p:GameDir=<refs>/game`) for the game's own spline sampler and lane solver.

```bash
dotnet run --project tools/routecheck -c Release
```

It checks lap lengths, corner radii, clearance between roads outside the forks, merges and the Pole crossing, unrolled distance over
many laps, the grid, racing line, road mesh and finish crossing, every scenery piece's clearance, the village frontage and walls,
the Workshop hall, the Arctic start's ice wall, the finale's train and sleigh, Santa's flyovers and the reindeer tows.

Optional arguments write files for the previews (use `-` to skip one):

| Argument | File |
|---|---|
| 1 | `legs.csv`: road centrelines for `plot.py` and `tools/dressing` |
| 2 | dressing placements JSON for `tools/dressing/render.mjs` |
| 3 | Arctic finale JSON (train and sleigh) |
| 4 | Arctic start JSON (grid, truck, ice wall fragments) |
| 5 | street lamp mesh JSON |
| 6 | Workshop hall boxes JSON for `tools/workshop/hall.mjs` |

```bash
dotnet run --project tools/routecheck -c Release -- /tmp/legs.csv
python3 tools/routecheck/plot.py /tmp/legs.csv docs/chase-layout.png
```
