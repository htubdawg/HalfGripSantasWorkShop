"""Scenery for the active Workshop hall, authored in hall-local game units."""

from math import cos, pi, sin
from pathlib import Path
import sys
import textwrap

import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE.parent / "village"))
from build import Model, board, make_materials, pack, present


def wall_board(m, text, x, y, z, width, height, toward_road):
    first = len(m.vertices)
    board(m, text, 0, 0, 0, width, height, "Teal", "Cream")
    turn = Matrix.Rotation(toward_road * pi / 2, 3, "Z")
    offset = Vector((x, y, z))
    for i in range(first, len(m.vertices)):
        m.vertices[i] = turn @ Vector(m.vertices[i]) + offset


def light_string(m, x, start, end, z, count):
    for i in range(count):
        t = i / (count - 1)
        y = start + (end - start) * t
        sag = sin(t * pi) * .52
        m.gem(("Ember", "Amber", "Mint", "Ice")[i % 4], (x, y, z - sag), .19)


def route_aisle(m):
    # The left wall is a sequence of red-and-cream pilasters and green wall
    # panels. Bridge lights stay below the lintel and outside the driving lanes.
    for x in (-24.25, 23.72):
        side = 1 if x < 0 else -1
        m.box("Teal", (x, 151, 1.21), (.30, 397, 2.34))
        m.box("Gold", (x + side * .16, 151, 2.31), (.12, 397, .19))
        m.box("Wood", (x, 151, 12.0), (.28, 397, .46))
        m.box("Cream", (x + side * .16, 151, 12.08), (.11, 397, .12))
        m.box("Gold", (side * -22.65, 151, .025), (.37, 396, .04))

    for station in (-35, 10, 55, 100, 145, 190, 235, 280, 325):
        for i in range(10):
            m.box("Scarlet" if i % 2 == 0 else "Cream",
                  (-24.06, station, .57 + i * 1.05), (.58, 1.34, 1.04))
        m.box("Timber", (-24.02, station, 11.1), (.62, 1.77, .48))
        if station != 325:
            m.box("Timber", (-24.1, station + 22.5, 10.8), (.19, 43.9, .16))
            light_string(m, -23.86, station + 2.3, station + 42.7, 10.55, 19)
            light_string(m, 23.28, station + 2.3, station + 42.7, 11.7, 19)

    for y, text in ((23, "TOY WORKS"), (124, "WRAPPING"), (215, "DISPATCH"), (318, "EXIT")):
        wall_board(m, text, -23.78, y, 7.72, 25, 2.75, 1)
        for dx in (-13.6, 13.6):
            m.box("Wood", (-24.05, y + dx, 7.72), (.76, .82, 3.24))
            m.gem("Amber", (-23.55, y + dx, 7.72), .47)

    # Bottom edge at 14.15 game units, above the trailer.
    board(m, "SANTA'S WORKSHOP", 0, -22, 14.89, 25, 1.35, "Teal", "Cream")
    for x in (-9.6, 9.6):
        m.box("Gold", (x, -21.92, 15.78), (.22, .21, .44))


def crate(m, x, y, base, width, depth, height):
    m.box("Wood", (x, y, base + height / 2), (width, depth, height))
    for side in (-1, 1):
        end_x = x + side * (width / 2 + .045)
        for z in (base + .12 * height, base + .88 * height):
            m.box("Timber", (end_x, y, z), (.12, depth + .15, .21 * height))
        for end in (-1, 1):
            end_y = y + end * (depth / 2 - .11)
            m.box("Timber", (end_x, end_y, base + height / 2), (.12, .24, height))
        m.box("Cream", (end_x, y, base + .56 * height), (.14, .52 * depth, .27 * height))


def bench(m, x, y, width, length):
    for a in (-1, 1):
        for b in (-1, 1):
            m.box("Crimson", (x + a * (width / 2 - .28), y + b * (length / 2 - .32), 1.70),
                  (.36, .43, 2.94))
    m.box("Teal", (x, y, .93), (width - .20, length - .20, .26))
    m.box("Wood", (x, y, 3.27), (width, length, .40))


def axle(m, paint, center, radius, length):
    """An octagonal drum along the hall rather than upright."""
    x, y, z = center
    section = [(x + radius * cos(i * pi / 4), z + radius * sin(i * pi / 4)) for i in range(8)]
    m.profile(paint, section, y - length / 2, y + length / 2)


def wrapping(m):
    wall_board(m, "WRAPPING", 57.27, 106, 9.72, 25, 2.9, -1)
    bench(m, 43.5, 85.5, 4.7, 15.5)
    for i in range(5):
        paint = ("Scarlet", "Mint", "Cream", "Blue", "Plum")[i]
        y = 80 + i * 2.5
        m.box(paint, (43.08, y, 3.53), (3.15, 2.32, .12))
        axle(m, "Cream" if i % 2 else "Gold", (44.24, y, 3.89), .37, 2.30)
    crate(m, 44.05, 97.45, .24, 3.2, 3.7, 1.68)
    present(m, 44.05, 97.45, 1.92, 2.1, 2.3, 1.14, "Scarlet", "Gold", .10)

    # Floor-to-wall rack of large gift-wrap rolls in front of the plaster.
    for side in (-1, 1):
        m.box("Teal", (55.26, 96 + side * 9.8, 4.42), (2.34, .61, 8.36))
    for i, paint in enumerate(("Scarlet", "Cream", "Teal", "Plum")):
        z = 1.93 + 1.75 * i
        axle(m, paint, (54.95, 96, z), .70, 18.9)
        for side in (-1, 1):
            axle(m, "Gold", (54.95, 96 + side * 9.32, z), .80, .24)
        m.box(paint, (54.30, 96, z - .73), (.12, 18.0, 1.11))
    for y in (116.8, 121.7, 126.6):
        crate(m, 55.45, y, .24, 3.35, 4.1, 2.02)
    present(m, 55.43, 121.85, 2.26, 2.9, 2.56, 1.31, "Mint", "Cream", -.14)


def toy_train(m, x, y, base):
    m.box("Steel", (x, y, base + .58), (2.20, 6.20, .35))
    axle(m, "Scarlet", (x, y - .72, base + 1.32), .81, 3.63)
    axle(m, "Gold", (x, y - 2.53, base + 1.32), .59, .27)
    m.box("Teal", (x, y + 1.76, base + 1.62), (2.02, 1.83, 1.85))
    m.box("Snow", (x, y + 1.76, base + 2.60), (2.29, 2.13, .21))
    m.box("Amber", (x - 1.04, y + 1.76, base + 1.88), (.10, 1.01, .84))
    m.frustum("Steel", (x, y - 1.66, base + 1.80), .28, .36, .95)
    m.frustum("Gold", (x, y - 1.66, base + 2.73), .41, .39, .21)
    # In the hall model the wheel faces point toward the road, along -X.
    for i in (-1, 0, 1):
        for a in (-1, 1):
            turn = Matrix.Rotation(pi / 2, 4, "Z")
            start = len(m.vertices)
            axle(m, "Crimson", (0, 0, 0), .56, .25)
            center = Vector((x + a * 1.02, y + i * 1.83, base + .43))
            for j in range(start, len(m.vertices)):
                m.vertices[j] = turn @ Vector(m.vertices[j]) + center
            m.gem("Gold", (x + a * 1.16, y + i * 1.83, base + .43), .184)


def conveyor(m):
    # The near-side rail is layered onto the existing belt and hood casing.
    # The animated gifts retain the full width of the belt.
    for x in (45.35, 52.65):
        m.box("Gold", (x, 143, 2.21), (.17, 134, .28))
        for y in (89, 105, 121, 137, 153, 169, 185, 201):
            m.box("Steel", (x, y, 1.22), (.25, 1.22, 1.57))
        for y in (77, 83.2, 204, 212):
            m.box("Gold", (x, y, 4.07), (.22, .52, 3.16))
    for i in range(12):
        m.box("Mint", (45.26, 88 + i * 9.75, 1.31), (.19, 5.5, .30))

    wall_board(m, "TOY WORKS", 57.27, 174, 9.72, 25, 2.9, -1)
    bench(m, 43.03, 163.9, 4.0, 12.0)
    toy_train(m, 43.0, 163.6, 3.47)
    for x, y, paint in ((55.52, 153.9, "Scarlet"), (55.42, 167.6, "Blue"), (55.44, 193.7, "Teal")):
        crate(m, x, y, .24, 3.1, 6.9, 2.04)
        present(m, x, y, 2.28, 2.5, 3.95, 2.42, paint, "Cream", .13)

    # Capped store shelves are open to the camera and stand behind the belt.
    for y in (179, 202):
        for side in (-1, 1):
            m.box("Teal", (55.64, y + side * 4.15, 3.31), (3.90, .52, 6.14))
        for z in (.65, 2.7, 4.85):
            m.box("Wood", (55.64, y, z), (4.18, 8.80, .29))
        for i, z in enumerate((.80, 2.85, 5.0)):
            for j in (-1, 1):
                present(m, 55.25, y + j * 2.02, z, 2.20 + i * .22, 2.80, 1.48,
                        ("Scarlet", "Teal", "Blue")[(i + j) % 3], "Gold", j * .13)


def dispatch(m):
    wall_board(m, "DISPATCH", 57.24, 238.5, 9.72, 22, 2.9, -1)
    for i, y in enumerate((230.9, 239.4, 268.7)):
        x = 54.8
        m.box("Timber", (x, y, .47), (5.70, 7.20, .45))
        for j in (-1, 1):
            crate(m, x + j * 1.35, y, .70, 2.48, 5.6, 2.25)
        crate(m, x - .2, y + .35, 2.95, 3.30, 4.45, 1.72)
        present(m, x -.56, y + .44, 4.67, 2.29, 3.51, 1.16, ("Blue", "Scarlet", "Teal")[i], "Gold", -.12)
    for side in (-1, 1):
        x = 48.65 + side * 8.01
        m.box("Gold", (x + side * 1.06, 247.76, 9.10), (.52, .34, 2.20))
        m.gem("Amber", (x + side * 1.06, 247.46, 9.10), .47)
    for i in range(9):
        m.box("Gold" if i % 2 else "Crimson", (52.5 + i * .44, 247.74, 10.29),
              (.43, .21, 1.14))


SECTIONS = {
    "Drive aisle trim": route_aisle,
    "Wrapping station": wrapping,
    "Toy assembly": conveyor,
    "Loading and dispatch": dispatch,
}


def validate(name, model):
    # All geometry in a section stays clear of the live truck corridor and
    # the Yeti's swept body-width envelope through the factory.
    for face in model.faces:
        points = [model.vertices[i] for i in face]
        xs, ys, zs = zip(*points)
        assert min(ys) >= -48 and max(ys) <= 350, name
        assert min(zs) >= 0 and max(zs) <= 16, name
        assert (max(xs) <= -22.15 or min(xs) >= 22.15 or min(zs) >= 14.14), name
        if name != "Drive aisle trim" and max(ys) >= 108 and min(ys) <= 265:
            start = min(1, max(0, (min(ys) - 5 - 116) / 144))
            end = min(1, max(0, (max(ys) + 5 - 116) / 144))
            assert (max(xs) <= 34 + 13 * start * start - 3.65
                    or min(xs) >= 34 + 13 * end * end + 3.65
                    or min(zs) >= 8.35), (name, points)


def make_sections():
    materials = make_materials()
    result = []
    for name, build in SECTIONS.items():
        model = Model()
        build(model)
        validate(name, model)
        result.append(model.make(name, materials))
    return result


def export():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    sections = make_sections()
    payloads = {}
    # Hall authoring uses game units and +Y down the road in Blender. The
    # village exporter packs front-facing, metre-scale models for Unity.
    metre_and_forward = Matrix.Diagonal((-1 / 3.3, -1 / 3.3, 1 / 3.3, 1))
    for obj in sections:
        obj.data.transform(metre_and_forward)
        obj.data.update()
        payloads[obj.name], count = pack(obj)
        print(f"{obj.name}: {count} triangles, driving and actor clearance passed", flush=True)
        obj.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(HERE / "WorkshopDressing.glb"), use_selection=True,
                              export_animations=False, export_texcoords=False)

    lines = ["// Generated by tools/workshop/dressing.py.", "namespace HalfGripSantasWorkshop", "{",
             "\tinternal static class WorkshopDressingModels", "\t{",
             "\t\tinternal static readonly (string name, string mesh)[] Sections =", "\t\t{"]
    for name in payloads:
        lines.append(f'\t\t\t("{name}", {name.title().replace(" ", "")}),')
    lines.extend(["\t\t};", ""])
    for name, data in payloads.items():
        lines.append(f"\t\tprivate const string {name.title().replace(' ', '')} =")
        chunks = textwrap.wrap(data, 112)
        lines.extend(f'\t\t\t"{part}"' + (" +" if i < len(chunks) - 1 else ";")
                     for i, part in enumerate(chunks))
        lines.append("")
    lines.extend(["\t}", "}", ""])
    (ROOT / "SantasWorkshop/src/WorkshopDressingModels.cs").write_text("\n".join(lines))


if __name__ == "__main__":
    export()
