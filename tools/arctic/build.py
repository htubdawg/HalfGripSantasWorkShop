"""Build the Arctic scenery and North Pole rail kit in metres, with -Y forward in Blender."""
from math import cos, pi, sin
from pathlib import Path
import random
import sys

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "village"))
from build import GLYPHS, Model, aim, board, gable, make_materials, pack, setup_render


GLYPHS.update({"1": (2, 6, 2, 2, 7), "2": (6, 1, 2, 4, 7), "5": (7, 4, 6, 1, 6)})


def ice_chunk(model, face, depth, paint):
    """A closed fragment with two jagged fracture faces."""
    points = [(x, y, z) for y in (-depth / 2, depth / 2) for x, z in face]
    x0, z0 = face[0]
    x2, z2 = face[2]
    points.append((x0 * .42 + x2 * .58, -depth * .64, z0 * .42 + z2 * .58))
    model.add(points, [(7, 6, 5, 4), (0, 1, 8), (1, 2, 8), (2, 3, 8), (3, 0, 8)], paint)
    model.paints[-3:] = [paint, "Snow" if paint == "Frost" else "Frost", paint]
    offset = len(model.vertices) - len(points)
    model.faces.extend(tuple(offset + j for j in ((i + 1) % 4, i, i + 4, (i + 1) % 4 + 4))
                       for i in range(4))
    model.paints.extend(("Frost", "Blue", "Snow", "Ice"))


def wall():
    """Matching seams leave a small dark reveal between breakaway pieces."""
    rows = (
        ((-7.10, 0), (-3.8, 0), (-.52, 0), (3.05, 0), (7.10, 0)),
        ((-7.04, 2.5), (-4.14, 2.1), (.32, 2.48), (3.53, 1.79), (7.05, 2.3)),
        ((-6.58, 4.31), (-3.46, 4.78), (-.10, 4.23), (3.00, 4.65), (6.73, 3.97)),
    )
    for row in range(2):
        for col in range(4):
            a, b = rows[row], rows[row + 1]
            corners = (a[col], a[col + 1], b[col + 1], b[col])
            x, z = (sum(axis) / 4 for axis in zip(*corners))
            model = Model()
            paint = ("Frost", "Ice", "Frost", "Blue")[(row * 3 + col) % 4]
            ice_chunk(model, [((px - x) * .984, (pz - z) * .991) for px, pz in corners],
                      .74 + .18 * ((col + row) % 3), paint)
            yield f"IceWallPiece{row * 4 + col + 1}", model, (x, 0, z)


def mound(model, centre, radii, height, seed, snow=False):
    x, y, z = centre
    w, d = radii
    rng = random.Random(seed)
    sides = 7
    outline = [(cos(a * 2 * pi / sides) * w * rng.uniform(.76, 1.13),
                sin(a * 2 * pi / sides) * d * rng.uniform(.84, 1.12)) for a in range(sides)]
    rings = []
    for factor, level in ((1, 0), (.75, .53), (.26, .98)):
        rings.extend((x + u * factor + .22 * w * level, y + v * factor - .22 * d * level,
                      z + height * level * rng.uniform(.81, 1.06)) for u, v in outline)
    model.add(rings, [tuple(reversed(range(sides)))], "Frost" if snow else "Blue")
    start = len(model.vertices) - len(rings)
    for ring in range(2):
        for k in range(sides):
            i, j = ring * sides + k, ring * sides + (k + 1) % sides
            model.faces.extend(((start + i, start + j, start + i + sides),
                                (start + j, start + j + sides, start + i + sides)))
            paints = ("Snow", "Frost", "Snow") if snow else ("Blue", "Frost", "Ice")
            model.paints.extend((paints[(k + ring) % 3], paints[(k + ring + 1) % 3]))
    model.faces.extend(tuple(start + 2 * sides + k for k in (0, i, i + 1)) for i in range(1, sides - 1))
    model.paints.extend(["Snow"] * (sides - 2))


def bank(model):
    mound(model, (0, 0, 0), (2.15, 4.8), .96, 41, snow=True)
    mound(model, (-.80, 1.12, 0), (1.72, 2.60), .59, 204, snow=True)


def shelf(model):
    mound(model, (0, 0, 0), (3.25, 2.1), 2.36, 117)
    mound(model, (-1.23, .92, 0), (1.72, 1.25), 1.6, 45)
    mound(model, (1.55, -.71, 0), (1.73, 1.42), .88, 76, snow=True)


def spires(model):
    for x, y, w, h, seed in ((0, 0, .91, 3.72, 54), (-.92, .39, .60, 2.31, 62),
                              (.81, -.41, .61, 1.7, 52), (.91, .68, .64, 2.75, 13)):
        mound(model, (x, y, 0), (w, w * .87), h, seed)


def cylinder(model, paint, centre, axis, radius, length, sides=16, top=None):
    """Build a flat-shaded cylinder along the requested axis, centred on its pivot."""
    if top is None:
        top = radius
    temp = Model()
    temp.frustum(paint, (0, 0, -length / 2), radius, top, length, sides=sides)
    mapping = {"X": lambda x, y, z: (z, x, y), "Y": lambda x, y, z: (y, z, x),
               "Z": lambda x, y, z: (x, y, z)}[axis]
    model.add([tuple(a + b for a, b in zip(centre, mapping(*v))) for v in temp.vertices],
              temp.faces, paint)


def axle(model, radius, spokes=0, crank=False):
    # Back-to-back wheel faces sit inside the 1.435 m rail gauge. Pivot is the axle centre.
    cylinder(model, "Steel", (0, 0, 0), "X", .105, 1.77, 10)
    for side in (-1, 1):
        x = side * .77
        if spokes:
            ring(model, x - side * .091, radius + .023, radius * .83, .062, "Steel")
            ring(model, x, radius, radius * .83, .14, "Mortar")
            for j in range(spokes):
                angle = j * 2 * pi / spokes
                mid = radius * .48
                model.box("Basalt", (x, -sin(angle) * mid, cos(angle) * mid),
                          (.13, .052, radius * .81), angle, "X")
        else:
            cylinder(model, "Steel", (x - side * .091, 0, 0), "X", radius + .023, .062, 24)
            cylinder(model, "Mortar", (x, 0, 0), "X", radius, .14, 24)
            cylinder(model, "Basalt", (x + side * .078, 0, 0), "X", radius * .78, .035)
        cylinder(model, "Steel", (x + side * .075, 0, 0), "X", .18 if spokes else .13, .12)
        if crank:
            model.box("Basalt", (x + side * .081, 0, -radius * .51), (.12, .36, .30))
            cylinder(model, "Wood", (x + side * .171, 0, .235), "X", .078, .12, 12)


def ring(model, x, outer, inner, width, paint):
    n = 24
    vertices = [(x + side * width / 2, r * cos(i * 2 * pi / n), r * sin(i * 2 * pi / n))
                for side in (-1, 1) for r in (outer, inner) for i in range(n)]
    faces = []
    for i in range(n):
        j = (i + 1) % n
        faces.extend(((i, j, j + 2*n, i + 2*n), (i + n, i + 3*n, j + 3*n, j + n),
                      (i, i + n, j + n, j), (i + 2*n, j + 2*n, j + 3*n, i + 3*n)))
    model.add(vertices, faces, paint)


def coupler(model, y):
    model.box("Steel", (0, y, .87), (.34, .49, .19))
    model.box("Basalt", (.105, y, .87), (.21, .36, .25))


def locomotive(model):
    model.box("Basalt", (0, -.35, 1.26), (2.73, 12.65, .34))
    model.box("Basalt", (0, 2.05, 1.94), (2.53, 4.04, 1.54))
    cylinder(model, "Basalt", (0, -1.28, 2.74), "Y", 1.13, 7.51, 24)
    cylinder(model, "Steel", (0, -5.11, 2.74), "Y", 1.07, .22, 24, top=1.10)
    for y in (-4.12, -2.60, -1.28, .67, 1.87):
        cylinder(model, "Steel", (0, y, 2.74), "Y", 1.142, .084, 24)
    for y, z, radius, height in ((-4.16, 3.66, .34, .77), (-1.04, 3.77, .43, .37), (.60, 3.77, .44, .39)):
        cylinder(model, "Basalt", (0, y, z + height / 2), "Z", radius, height, 16, top=radius * .84)
        cylinder(model, "Steel", (0, y, z + height), "Z", radius * .96, .086, 16)
    cylinder(model, "Basalt", (0, -4.16, 4.44), "Z", .25, .015)
    cylinder(model, "Gold", (0, -2.78, 3.94), "Z", .16, .29, 12, top=.089)
    cylinder(model, "Steel", (0, -5.16, 3.24), "Y", .26, .32)
    cylinder(model, "Amber", (0, -5.33, 3.24), "Y", .192, .035)
    model.box("Scarlet", (0, -5.27, 2.51), (.72, .09, .35))
    board(model, "1225", 0, -5.32, 2.51, .69, .23, "Scarlet", "Cream")
    model.box("Basalt", (0, 3.62, 2.03), (2.80, 2.19, 1.65))
    for side in (-1, 1):
        model.box("Steel", (side * 1.36, 2.95, 3.34), (.17, .57, 1.53))
        model.box("Basalt", (side * 1.36, 4.20, 3.34), (.17, .42, 1.53))
        model.box("Amber", (side * 1.26, 3.62, 3.47), (.07, .91, .64))
        model.box("Basalt", (side * 1.39, 3.60, 3.17), (.22, 1.18, .10))
        model.box("Steel", (side * 1.18, -1.03, 2.03), (.098, 7.8, .32))
        model.box("Mortar", (side * 1.22, -1.12, 2.04), (.052, 7.8, .057))
        model.box("Steel", (side * 1.05, -4.71, 1.24), (.69, 1.0, .68))
        model.box("Steel", (side * 1.28, 3.3, .91), (.43, 1.05, .13))
        model.box("Scarlet", (side * 1.452, 3.47, 2.68), (.037, 1.30, .072))
        model.box("Steel", (side * 1.35, 1.64, .65), (.33, 1.04, .44))
    gable(model, 0, 2.40, 4.79, 1.57, 4.03, 4.31, "Basalt", snow=False)
    model.box("Steel", (0, -6.01, .75), (2.76, 1.13, .24))
    for i in range(13):
        x = (i - 6) * .19
        model.box("Steel", (x, -6.44 + .18 * abs(x), .43), (.105, .65, .115), -.46, "X")
    coupler(model, 4.98)
    coupler(model, -6.68)


def running_gear(model):
    for side in (-1, 1):
        x = side * 1.01
        model.box("Mortar", (x, 0, 0), (.10, 5.58, .11))
        for y in (-2.7, -.9, .9, 2.7):
            cylinder(model, "Steel", (x, y, 0), "X", .115, .15, 10)


def tender(model):
    model.box("Basalt", (0, 0, 1.49), (2.81, 7.47, 1.93))
    model.box("Steel", (0, 0, 1.0), (2.66, 7.72, .18))
    for side in (-1, 1):
        model.box("Steel", (side * 1.39, -.56, 2.59), (.17, 6.71, .55))
        model.box("Gold", (side * 1.42, .32, 1.92), (.035, 4.84, .043))
        model.box("Scarlet", (side * 1.42, .32, 1.79), (.035, 4.84, .067))
    model.box("Steel", (0, 3.22, 2.42), (2.65, 1.03, .23))
    coal_face = len(model.paints)
    mound(model, (0, -1.19, 2.43), (1.23, 2.34), .68, 122)
    model.paints[coal_face:] = ["Basalt" if p in ("Ice", "Snow", "Blue") else "Steel" for p in model.paints[coal_face:]]
    for y in (-3.87, 3.87):
        coupler(model, y)
    model.box("Ember", (0, 3.755, 2.01), (.16, .083, .22))


def coach(model):
    model.box("Steel", (0, 0, .99), (2.86, 14.29, .26))
    model.box("Crimson", (0, 0, 2.10), (2.94, 14.01, 2.10))
    gable(model, 0, -7.21, 7.21, 1.56, 3.20, 3.62, "Basalt")
    gable(model, 0, -6.97, 6.97, 1.15, 3.62, 3.83, "Basalt", snow=False)
    for side in (-1, 1):
        x = side * 1.486
        model.box("Gold", (x, 0, 1.80), (.06, 13.90, .06))
        for y in (-5.8, -4.35, -2.90, -1.45, 0, 1.45, 2.90, 4.35, 5.80):
            model.box("Timber", (x, y, 2.47), (.072, 1.12, .97))
            model.box("Amber", (x + side * .04, y, 2.47), (.042, .87, .75))
            model.box("Timber", (x + side * .073, y, 2.47), (.043, .058, .77))
        model.box("Snow", (side * 1.52, 0, 3.29), (.15, 13.89, .095))
    for y in (-7.22, 7.22):
        side = 1 if y > 0 else -1
        coupler(model, y)
        model.box("Timber", (0, y + side * -.10, 2.01), (1.01, .40, 1.98))
        for x in (-.75, .75):
            model.box("Ember", (x, y, 2.25), (.14, .12, .22))


def railway(model):
    mound(model, (0, 0, 0), (1.22, 3.24), .14, 85, snow=True)
    for i in range(10):
        y = -2.70 + .60 * i
        model.box("Timber", (0, y, .087), (2.36, .23, .174))
        for x in (-.75, .75):
            model.box("Steel", (x, y, .184), (.187, .17, .036))
    for x in (-.75, .75):
        model.box("Steel", (x, 0, .214), (.135, 6.0, .08))
        model.box("Mortar", (x, 0, .275), (.065, 6.0, .050))


def station(model):
    model.box("Stone", (0, 0, .27), (6.1, 18.0, .54))
    model.box("Wood", (0, 0, .57), (5.98, 17.85, .12))
    for side in (-1, 1):
        model.box("Snow", (side * 2.95, 0, .65), (.10, 17.89, .045))
    model.box("Teal", (1.50, .08, 1.95), (2.76, 7.23, 2.63))
    model.box("Timber", (1.50, .08, 3.29), (2.90, 7.29, .20))
    gable(model, .22, -3.93, 4.06, 2.86, 3.3, 4.27, "Crimson")
    for y in (-3.54, 0, 3.71):
        model.box("Timber", (-2.23, y, 1.95), (.24, .25, 2.68))
        model.box("Gold", (-2.23, y, .88), (.32, .34, .36))
        model.gem("Amber", (-2.14, y, 2.92), .17)
    for y in (-2.52, -.90, .90, 2.52):
        model.box("Timber", (.067, y, 2.04), (.105, 1.13, 1.28))
        model.box("Amber", (-.003, y, 2.04), (.071, .92, 1.06))
        model.box("Timber", (-.055, y, 2.04), (.047, .072, 1.09))
    for y in (-3.24, 3.24):
        model.box("Scarlet", (1.52, y, 1.47), (.96, .81, 1.85))
    board(model, "NORTH POLE", .23, -4.04, 3.68, 2.74, .39, "Teal", "Cream")
    for y in (-6.1, 6.1):
        model.box("Timber", (1.3, y, .98), (.62, 1.94, .13))
        for off in (-.69, .69):
            model.box("Steel", (1.3, y + off, .79), (.38, .12, .37))


MODELS = {
    "Snowbank": bank, "IceShelf": shelf, "IceSpires": spires,
    "Locomotive": locomotive, "DriveAxle": lambda m: axle(m, .87, 13, True),
    "PilotAxle": lambda m: axle(m, .42), "TrailingAxle": lambda m: axle(m, .52),
    "CoachAxle": lambda m: axle(m, .44), "SideRods": running_gear,
    "Tender": tender, "Coach": coach, "RailSection": railway, "NorthPolePlatform": station,
}


AXLES = {
    "Engine": (("PilotAxle", .42, (-5.08,)), ("DriveAxle", .87, (-3.45, -1.65, .15, 1.95)),
               ("TrailingAxle", .52, (3.06, 4.10))),
    "Tender": (("TrailingAxle", .52, (-2.56, -1.58, 1.58, 2.56)),),
    "Coach": (("CoachAxle", .44, (-5.50, -4.51, 4.51, 5.50)),),
}
TENDER_OFFSET = 9.10
FIRST_COACH_OFFSET = 20.34
COACH_PITCH = 14.66
ROD_PIVOT = (0, -.75, .87 + .235)


def export_glb(path, instances):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in instances:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = instances[0]
    bpy.ops.export_scene.gltf(filepath=str(path), use_selection=True, export_animations=False, export_texcoords=False)


def write_source(payloads, pieces):
    target = HERE.parents[1] / "SantasWorkshop/src/ArcticModels.cs"
    lines = ["// Generated by tools/arctic/build.py.", "namespace HalfGripSantasWorkshop", "{",
             "\tinternal enum ArcticAsset", "\t{"]
    lines.extend(f"\t\t{name}," for name in payloads)
    lines.extend(["\t}", "", "\tinternal static class ArcticModels", "\t{",
                  "\t\t// Fragment centres in metres, Y up, relative to an intact wall's ground pivot.",
                  "\t\tinternal static readonly (ArcticAsset Asset, float X, float Y)[] WallPieces =",
                  "\t\t{"])
    lines.extend(f"\t\t\t(ArcticAsset.{name}, {x:.4f}f, {z:.4f}f)," for name, _, (x, _, z) in pieces)
    lines.extend(["\t\t};", "",
                  f"\t\tinternal const float TenderOffset = {-TENDER_OFFSET:.2f}f;",
                  f"\t\tinternal const float FirstCoachOffset = {-FIRST_COACH_OFFSET:.2f}f;",
                  f"\t\tinternal const float CoachPitch = {COACH_PITCH:.2f}f;",
                  f"\t\tinternal const float RodHeight = {ROD_PIVOT[2]:.3f}f;",
                  f"\t\tinternal const float RodZ = {-ROD_PIVOT[1]:.2f}f;",
                  "\t\tinternal const float PinRadius = 0.235f;"])
    for name, axles in AXLES.items():
        lines.extend(["", f"\t\tinternal static readonly (ArcticAsset Asset, float Radius, float Z)[] {name}Axles =", "\t\t{"])
        for asset, radius, positions in axles:
            lines.extend(f"\t\t\t(ArcticAsset.{asset}, {radius:.2f}f, {-y:.2f}f)," for y in positions)
        lines.append("\t\t};")
    lines.extend(["", "\t\tinternal static string Data(ArcticAsset asset) => asset switch", "\t\t{"])
    lines.extend(f"\t\t\tArcticAsset.{name} => {name}," for name in payloads)
    lines.extend(["\t\t\t_ => throw new System.ArgumentOutOfRangeException(nameof(asset)),", "\t\t};"])
    for name, data in payloads.items():
        lines.extend(["", f"\t\tprivate const string {name} ="])
        chunks = [data[i:i + 112] for i in range(0, len(data), 112)]
        lines.extend(f'\t\t\t"{part}"' + (" +" if i < len(chunks) - 1 else ";")
                     for i, part in enumerate(chunks))
    target.write_text("\n".join([*lines, "\t}", "}", ""]))


def instance(source, name, locate):
    obj = source.copy()
    obj.name = name
    obj.location = locate
    bpy.context.collection.objects.link(obj)
    return obj


def preview(scene, camera, lights, name, group, output, centre, span, direction):
    for obj in scene.objects:
        if obj.type == "MESH" and obj.name != "Preview ground":
            obj.hide_render = obj not in group
    centre = Vector(centre)
    camera.location = centre + Vector(direction) * span * 2.5
    aim(camera, centre)
    camera.data.ortho_scale = span
    for light, offset, energy in zip(lights, [(-.55,-.85,1.55), (.65,.6,1.1), (1,-1,.48)], (175,125,42)):
        light.location = centre + Vector(offset) * span
        light.data.size = span * 1.1
        light.data.energy = energy * span ** 2
        aim(light, centre)
    scene.render.resolution_x, scene.render.resolution_y = 1150, 575
    scene.render.filepath = str(output / name)
    bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    materials = make_materials()
    out = HERE / "models"
    out.mkdir(exist_ok=True)
    pieces = list(wall())
    assets = {name: (model, position) for name, model, position in pieces}
    for name, build in MODELS.items():
        model = Model()
        build(model)
        assets[name] = model, (0, 0, 0)
    payloads, objects = {}, {}
    for name, (model, _) in assets.items():
        obj = model.make(name, materials)
        objects[name] = obj
        payloads[name], count = pack(obj)
        assert 0 < count < 6000, (name, count)
        print(f"{name}: {count} triangles", flush=True)
        if not name.startswith("IceWallPiece"):
            export_glb(out / f"{name}.glb", [obj])
    for name, _, (x, _, z) in pieces:
        fragment = objects[name]
        assert min(v.co.z + z for v in fragment.data.vertices) >= 0, name
        edges = {}
        for polygon in fragment.data.polygons:
            for edge in polygon.edge_keys:
                edges[edge] = edges.get(edge, 0) + 1
        assert all(count == 2 for count in edges.values()), name
    assert tuple(2 * len(offsets) for _, _, offsets in AXLES["Engine"]) == (2, 8, 4)
    assert abs(max(v.co.z for v in objects["RailSection"].data.vertices) - .30) < 1e-6
    write_source(payloads, pieces)
    wall_objects = [instance(objects[name], name.replace("Piece", " fragment "), position)
                    for name, _, position in pieces]
    export_glb(out / "BreakawayIceWall.glb", wall_objects)

    # A neutral assembly shows wheel pivots and coupling, independent of route placement.
    engine = [instance(objects["Locomotive"], "Berkshire body", (0, 0, .30)),
              instance(objects["SideRods"], "Coupled side rods", (0, ROD_PIVOT[1], .30 + ROD_PIVOT[2]))]
    for wheel, height, offsets in AXLES["Engine"]:
        engine.extend(instance(objects[wheel], f"{wheel} {i + 1}", (0, y, height + .30))
                      for i, y in enumerate(offsets))
    train = list(engine)
    for car, centre in (("Tender", TENDER_OFFSET), ("Coach", FIRST_COACH_OFFSET),
                        ("Coach", FIRST_COACH_OFFSET + COACH_PITCH)):
        train.append(instance(objects[car], car, (0, centre, .30)))
        for wheel, radius, offsets in AXLES[car]:
            train.extend(instance(objects[wheel], f"{car} axle {i + 1}", (0, centre + y, radius + .30))
                         for i, y in enumerate(offsets))
    export_glb(out / "BerkshireConsist.glb", train)

    if args:
        output = Path(args[0]).resolve()
        output.mkdir(parents=True, exist_ok=True)
        camera, lights = setup_render(scene)
        scene.cycles.samples = 20
        banks = [instance(objects["IceShelf"], "Shelf preview", (-9, 2.3, 0)),
                 instance(objects["IceSpires"], "Spires preview", (9, 1.1, 0)),
                 instance(objects["Snowbank"], "Drift preview", (6, -2.8, 0))]
        preview(scene, camera, lights, "arctic-ice.png", wall_objects + banks, output, (0, 0, 1.6), 25,
                (.28, -1, .34))
        rails = [instance(objects["RailSection"], f"Preview rails {i}", (0, i * 6, 0)) for i in range(-1, 9)]
        platform = instance(objects["NorthPolePlatform"], "Station preview", (4.76, 10, 0))
        preview(scene, camera, lights, "arctic-train.png", train + rails + [platform], output, (0, 18, 1.3), 52,
                (-.96, -.46, .48))
        preview(scene, camera, lights, "arctic-platform.png", [platform], output, (4.76, 10, 1.65), 21,
                (-.92, -.45, .38))
        preview(scene, camera, lights, "arctic-engine.png", engine + rails[:3], output, (0, -.9, 1.82), 13.5,
                (.95, -.42, .27))


if __name__ == "__main__":
    main()
