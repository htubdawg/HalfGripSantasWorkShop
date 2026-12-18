"""Pack nonoverlapping Yeti coat charts with xatlas."""

from pathlib import Path
import sys

import numpy as np
import xatlas


def unwrap(path):
    with np.load(path) as mesh:
        vertices = mesh["vertices"]
        triangles = mesh["triangles"]

    atlas = xatlas.Atlas()
    atlas.add_mesh(vertices, triangles)
    charts = xatlas.ChartOptions()
    charts.fix_winding = True
    charts.max_cost = 0.09
    charts.max_iterations = 2
    packing = xatlas.PackOptions()
    packing.resolution = 512
    packing.padding = 8
    atlas.generate(chart_options=charts, pack_options=packing)
    mapping, indices, uvs = atlas[0]
    if atlas.atlas_count != 1 or not np.array_equal(mapping[indices], triangles):
        raise ValueError("The atlas did not preserve the sculpt's triangle mapping.")

    # Use a square image without stretching an atlas whose packed dimensions differ.
    frame = np.array([atlas.width, atlas.height], dtype=float)
    uv_per_face = uvs[indices] * (frame / max(frame))
    np.save(path.with_name("coat-uv.npy"), uv_per_face)
    print(f"Packed {atlas.chart_count} UV charts ({atlas.width}×{atlas.height}).")


if __name__ == "__main__":
    unwrap(Path(sys.argv[1]))
