"""Build the original village meshes, GLBs and game data from the same flat-shaded geometry."""

from math import atan2, cos, pi, sin
from pathlib import Path
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE.parent / "trailer"))
from export_cs import Mesh as PackedMesh

# sRGB palette and night-time emission strength. Warm and cold accents read
# against the snow with the game's low-resolution postprocess.
PALETTE = {
    "Snow": ("DFEDF4", .16), "Frost": ("9DBDD0", .12), "Stone": ("45556A", .12),
    "Mortar": ("60778A", .12), "Timber": ("65394A", .13), "Wood": ("A66752", .12),
    "Cream": ("EAC0A1", .14), "Scarlet": ("C72E48", .18), "Crimson": ("862538", .12),
    "Brick": ("A94B4B", .13), "Teal": ("2E6669", .13), "Mint": ("6FAF9B", .18),
    "Steel": ("384053", .12), "Basalt": ("292638", .14), "Gold": ("F6B951", .24),
    "Amber": ("FFB860", 1.15), "Ember": ("FF663B", 1.20), "Ice": ("79D6EE", .78),
    "Berry": ("F14B82", .78), "Pine": ("245347", .15), "Needles": ("337961", .15),
    "Fir": ("163B38", .13), "Blue": ("476DB2", .18), "Plum": ("813F78", .16),
    "CandyCream": ("FFF6EA", .10), "CandyRed": ("B20B24", .10), "CandyMint": ("147F59", .10),
}

SMOOTHNESS = {"CandyCream": .66, "CandyRed": .66, "CandyMint": .66}


def linear(color):
    return tuple(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
                 for c in (channel / 255 for channel in bytes.fromhex(color)))


def make_materials():
    materials = {}
    for name, (color, emission) in PALETTE.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*linear(color), 1)
        material.use_nodes = True
        surface = material.node_tree.nodes["Principled BSDF"]
        surface.inputs["Base Color"].default_value = material.diffuse_color
        surface.inputs["Roughness"].default_value = 1 - SMOOTHNESS.get(name, .16)
        surface.inputs["Emission Color"].default_value = material.diffuse_color
        surface.inputs["Emission Strength"].default_value = emission
        materials[name] = material
    return materials


class Model:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.paints = []
        self.smooth_faces = set()

    def add(self, vertices, faces, paint):
        offset = len(self.vertices)
        self.vertices.extend(vertices)
        self.faces.extend(tuple(offset + i for i in face) for face in faces)
        self.paints.extend([paint] * len(faces))

    def box(self, paint, center, size, rotation=0, axis="Z"):
        x, y, z = (d / 2 for d in size)
        turn = Matrix.Rotation(rotation, 3, axis)
        vertices = (turn @ Vector(v) + Vector(center) for v in
                    [(-x,-y,-z), (x,-y,-z), (x,y,-z), (-x,y,-z),
                     (-x,-y,z), (x,-y,z), (x,y,z), (-x,y,z)])
        self.add(vertices, [(3,2,1,0), (4,5,6,7), (0,1,5,4),
                            (1,2,6,5), (2,3,7,6), (3,0,4,7)], paint)

    def profile(self, paint, section, front, back):
        """Extrude a counterclockwise X/Z silhouette from the front toward the back."""
        assert front < back
        count = len(section)
        vertices = [(x, y, z) for y in (front, back) for x, z in section]
        faces = [tuple(range(count)), tuple(reversed(range(count, 2 * count)))]
        faces.extend(((i + 1) % count, i, i + count, (i + 1) % count + count)
                     for i in range(count))
        self.add(vertices, faces, paint)

    def frustum(self, paint, center, base, top, height, sides=8, angle=0):
        x, y, z = center
        vertices = [(x + r * cos(a), y + r * sin(a), h) for r, h in ((base, z), (top, z + height))
                    for a in (angle + i * 2 * pi / sides for i in range(sides))]
        faces = [tuple(reversed(range(sides))), tuple(range(sides, 2 * sides))]
        faces.extend((i, (i + 1) % sides, (i + 1) % sides + sides, i + sides)
                     for i in range(sides))
        self.add(vertices, faces, paint)

    def gem(self, paint, center, radius):
        x, y, z = center
        v = [(x + radius,y,z), (x,y + radius,z), (x - radius,y,z), (x,y - radius,z),
             (x,y,z + radius), (x,y,z - radius)]
        self.add(v, [(i, (i + 1) % 4, 4) for i in range(4)] +
                 [((i + 1) % 4, i, 5) for i in range(4)], paint)

    def make(self, name, materials):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.vertices, [], self.faces)
        assert not mesh.validate(), name
        mesh.update()
        slots = list(dict.fromkeys(self.paints))
        for paint in slots:
            mesh.materials.append(materials[paint])
        slot = {paint: i for i, paint in enumerate(slots)}
        for polygon, paint in zip(mesh.polygons, self.paints, strict=True):
            polygon.material_index = slot[paint]
            polygon.use_smooth = polygon.index in self.smooth_faces
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        return obj


def window(m, x, front, z, width, height, frame="Timber", glow="Amber"):
    m.box(frame, (x, front - .055, z), (width + .19, .13, height + .19))
    m.box(glow, (x, front - .124, z), (width, .035, height))
    m.box(frame, (x, front - .15, z), (.075, .042, height))
    m.box(frame, (x, front - .15, z + height * .08), (width, .042, .075))
    m.box("Snow", (x, front - .16, z - height / 2 - .11), (width + .30, .30, .095))


def door(m, x, front, width, height, paint):
    m.box("Timber", (x, front - .07, height / 2), (width + .22, .17, height))
    m.box(paint, (x, front - .17, height * .48), (width, .065, height * .94))
    m.box("Wood", (x, front - .214, height * .25), (width * .69, .036, height * .30))
    window(m, x, front - .19, height * .72, width * .54, height * .24, "Timber")
    m.gem("Gold", (x + width * .33, front - .26, height * .43), .06)


def bulbs(m, a, b, number, size=.085):
    for i in range(number):
        t = i / (number - 1)
        x, y, z = Vector(a).lerp(Vector(b), t)
        paint = ("Amber", "Berry", "Ice", "Mint")[i % 4]
        m.box("Timber", (x, y, z + size * 1.18), (size, size, size * .7))
        m.gem(paint, (x, y, z), size)


def gable(m, x, front, back, half_width, eave, ridge, paint, snow=True):
    for side in (-1, 1):
        edge = x + side * half_width
        delta = ridge - eave
        length = (half_width ** 2 + delta ** 2) ** .5
        angle = side * atan2(delta, half_width)
        center = ((edge + x) / 2, (front + back) / 2, (eave + ridge) / 2)
        m.box(paint, center, (length + .12, back - front, .24), angle, "Y")
        if snow:
            m.box("Snow", (center[0], center[1], center[2] + .18),
                  (length + .10, back - front + .09, .17), angle, "Y")
            # Uneven snow fingers read on the shadowed eaves.
            for i in range(4):
                m.box("Frost", (edge, front + (back - front) * (.16 + .21 * i), eave - .03),
                      (.10, .12 + .11 * (i % 3), .18 + .11 * (i % 2)))


def wall_detail(m, front, half, high, seed, paint):
    rng = random.Random(seed)
    for _ in range(round(half * high * 1.1)):
        x = rng.uniform(-half + .25, half - .25)
        z = rng.uniform(.45, high - .25)
        m.box(paint, (x, front - .008, z), (rng.uniform(.16, .48), .026, rng.uniform(.075, .125)))


def storefront(m, kind):
    paint, accent, roof, w, h, sign = {
        "Bakery": ("Brick", "Cream", "Crimson", 8.4, 5.0, "BAKERY"),
        "ToyShop": ("Teal", "Mint", "Steel", 7.7, 5.55, "TOYS"),
        "PostOffice": ("Blue", "Cream", "Teal", 9.15, 5.8, "POST"),
    }[kind]
    front, back = -.82, .82
    m.box(paint, (0, 0, h / 2), (w, back - front, h))
    m.box("Stone", (0, 0, .24), (w + .16, 1.78, .48))
    wall_detail(m, front, w / 2, h, len(kind), accent)
    for side in (-1, 1):
        m.box("Timber", (side * (w / 2 - .1), front - .12, h / 2), (.28, .26, h))
        window(m, side * w * .28, front - .05, 1.55, w * .24, 1.75, accent)
        window(m, side * w * .26, front, h - .94, 1.05, 1.02, "Timber")
    door(m, 0, front - .02, 1.19, 2.43, "Crimson" if kind == "ToyShop" else "Teal")
    board(m, sign, 0, front - .215, 3.66, 3.25, .78, "Timber", "Gold")
    if kind == "Bakery":
        m.profile(paint, [(-w/2,h), (w/2,h), (0,h+1.67)], front, back)
        gable(m, 0, front - .4, back + .34, w / 2 + .31, h, h + 1.82, roof)
        # Alternating awning canvas in broad stripes.
        for i in range(9):
            m.box("Scarlet" if i % 2 == 0 else "Cream",
                  ((i - 4) * .74, front - .53, 2.84), (.735, .98, .12), .20, "X")
    elif kind == "ToyShop":
        for width, z in ((w + .42, h), (w * .79, h + .33), (w * .49, h + .67)):
            m.box(roof, (0, 0, z), (width, 2.0, .43))
            m.box("Snow", (0, 0, z + .235), (width + .14, 2.06, .12))
        star(m, (0, front - .26, h + .67), .49, "Gold")
    else:
        m.box(roof, (0, 0, h + .12), (w + .65, 2.34, .44))
        m.box("Snow", (0, 0, h + .39), (w + .77, 2.40, .15))
        m.box("Steel", (0, 0, h + .62), (2.95, 1.73, .81))
        board(m, "NP", 0, front - .15, h + .65, 1.6, .58, "Steel", "Cream")
        for x in (-w * .4, w * .4):
            m.box("Gold", (x, front - .24, 3.06), (.18, .22, 1.0))
            m.gem("Amber", (x, front - .38, 3.06), .21)
    bulbs(m, (-w * .46, front - .25, h - .16), (w * .46, front - .25, h - .16), 13)


def cottage(m, kind):
    paint, roof, width, depth, eave, ridge = {
        "GingerbreadCottage": ("Wood", "Crimson", 5.8, 4.8, 2.68, 4.94),
        "MintCottage": ("Mint", "Teal", 6.8, 4.55, 2.55, 4.28),
        "PlumCottage": ("Plum", "Steel", 4.95, 5.2, 3.32, 5.15),
    }[kind]
    front = -depth / 2
    m.box("Stone", (0, 0, .17), (width + .18, depth + .14, .34))
    m.profile(paint, [(-width/2,.33), (width/2,.33), (width/2,eave), (0,ridge), (-width/2,eave)],
              front, -front)
    gable(m, 0, front - .28, -front + .35, width / 2 + .33, eave, ridge + .15, roof)
    chimney_x = width * (.27 if kind != "MintCottage" else -.31)
    m.box("Brick", (chimney_x, depth * .24, eave + 1.37), (.87, .85, 2.25))
    m.box("Crimson", (chimney_x, depth * .24, eave + 2.54), (1.10, 1.08, .26))
    m.box("Snow", (chimney_x, depth * .24, eave + 2.71), (1.14, 1.12, .13))
    for side in (-1, 1):
        x = side * (width / 2 - .08)
        m.box("Cream", (x, front - .08, eave / 2), (.16, .21, eave))
        window(m, side * width * .30, front, 1.50, 1.04, .92, "Cream")
        for y in (-depth * .25, depth * .24):
            # Side glazing is shallow and shaded by the snow line.
            m.box("Timber", (side * width / 2, y, 1.55), (.13, 1.13, 1))
            m.box("Amber", (side * (width / 2 + .074), y, 1.55), (.038, .88, .72))
            m.box("Timber", (side * (width / 2 + .10), y, 1.55), (.052, .085, .73))
    m.box("Cream", (0, front - .065, eave - .04), (width, .19, .16))
    door(m, 0, front, 1.10, 2.12, "Teal" if paint == "Wood" else "Crimson")
    m.box("Stone", (0, front - .26, .12), (1.55, .57, .24))
    window(m, 0, front, eave + .55, .78, .68, "Cream")
    if kind == "PlumCottage":
        window(m, width * .22, front, eave - .31, .56, .46, "Cream")
    bulbs(m, (-width * .51, front - .29, eave + .05), (0, front - .29, ridge - .02), 7)
    bulbs(m, (0, front - .29, ridge - .02), (width * .51, front - .29, eave + .05), 7)
    if kind == "MintCottage":
        for x in (-1.94, 1.94):
            m.box("Teal", (x, front - .24, .85), (1.36, .48, .24))
            m.box("Snow", (x, front - .23, 1.01), (1.39, .49, .12))


# Five rows of pixels, stored as bit masks. Letter faces stay legible
# without depending on a runtime font, billboard or texture filtering.
GLYPHS = {
    "A": (2,5,7,5,5), "B": (6,5,6,5,6), "E": (7,4,6,4,7),
    "H": (5,5,7,5,5), "K": (5,5,6,5,5), "L": (4,4,4,4,7),
    "N": (9,13,11,9,9), "O": (7,5,5,5,7), "P": (6,5,6,4,4),
    "R": (6,5,6,5,5), "S": (7,4,7,1,7), "T": (7,2,2,2,2),
    "W": (17,17,21,21,10), "Y": (5,5,2,2,2), "'": (2,2,0,0,0),
    " ": (0,0,0,0,0),
}


def board(m, text, x, front, z, width, height, paint, ink):
    m.box("Gold", (x, front + .035, z), (width + .12, .15, height + .12))
    m.box(paint, (x, front, z), (width, .15, height))
    widths = [max(3, max(GLYPHS[char]).bit_length()) for char in text]
    total = sum(widths) + len(text) - 1
    pixel = min(height * .142, width * .90 / total)
    left = x - total * pixel / 2
    for char, columns in zip(text, widths, strict=True):
        for row, mask in enumerate(GLYPHS[char]):
            for column in range(columns):
                if mask & (1 << (columns - column - 1)):
                    x0 = left + column * pixel
                    z0 = z + (1.5 - row) * pixel
                    y = front - .077
                    m.add([(x0, y, z0), (x0 + pixel, y, z0),
                           (x0 + pixel, y, z0 + pixel), (x0, y, z0 + pixel)],
                          [(0, 1, 2, 3)], ink)
        left += (columns + 1) * pixel


def star(m, center, radius, paint):
    x, y, z = center
    outline = [(x + r * cos(a), z + r * sin(a))
               for i in range(10) for a in (pi / 2 + i * pi / 5,)
               for r in (radius if i % 2 == 0 else radius * .44,)]
    m.profile(paint, outline, y - radius * .20, y + radius * .20)


def tube(m, path, radius, sides, color):
    """Sweep a tube in the X/Z plane using radius and twist at each station."""
    start = len(m.vertices)
    for x, y, z, angle, turn, scale in path:
        for i in range(sides):
            phase = 2 * pi * i / sides + turn
            side = scale * radius * cos(phase)
            m.vertices.append((x + side * cos(angle), y + scale * radius * sin(phase), z - side * sin(angle)))
    for j in range(len(path) - 1):
        for i in range(sides):
            a, b = start + j * sides + i, start + j * sides + (i + 1) % sides
            m.smooth_faces.add(len(m.faces))
            m.faces.append((a, b, b + sides, a + sides))
            m.paints.append(color(i, j))
    m.faces.extend([tuple(start + i for i in reversed(range(sides))),
                    tuple(start + (len(path) - 1) * sides + i for i in range(sides))])
    m.paints.extend([color(0, 0), color(0, len(path) - 2)])


def cane(m, height, paint, radius):
    bend = height * .178
    straight = height - bend - radius
    turn = 2 * pi / (height * .185)
    path = [(0, 0, 0, 0, 0, .82), (0, 0, radius * .085, 0, radius * .085 * turn, .96)]
    for i in range(57):
        z = radius * .22 + (straight - radius * .22) * i / 56
        path.append((0, 0, z, 0, z * turn, 1))
    for i in range(1, 37):
        a = pi * i / 36
        distance = straight + bend * a
        path.append((bend * (1 - cos(a)), 0, straight + bend * sin(a), a, distance * turn, 1))
    for i in range(1, 6):
        a = i * pi / 10
        depth = radius * sin(a)
        distance = straight + bend * pi + depth
        path.append((2 * bend, 0, straight - depth, pi, distance * turn, max(.015, cos(a))))

    tube(m, path, radius, 18, lambda side, _: paint if side < 5 or side == 7 else "CandyCream")


def north_pole(m):
    m.frustum("Stone", (0, 0, 0), 2.63, 2.51, .32, 12)
    m.frustum("Frost", (0, 0, .32), 2.50, 2.37, .19, 12)
    m.frustum("Steel", (0, 0, .51), 1.22, .91, .29, 10)
    m.frustum("Gold", (0, 0, .80), .92, .86, .20, 10)
    path = [(0, 0, 1 + 9.0 * i / 84, 0, 2 * pi * i / 14, 1) for i in range(85)]
    tube(m, path, .64, 12, lambda side, _: "CandyRed" if side < 5 else "CandyCream")
    m.frustum("Gold", (0, 0, 9.89), .81, .73, .31, 12)
    m.frustum("Steel", (0, 0, 10.20), .54, .46, .42, 8)
    m.gem("Amber", (0, 0, 10.83), .61)
    star(m, (0, -.12, 11.58), .83, "Gold")
    for side in (-1, 1):
        m.box("Steel", (side * .84, -.53, 6.26), (.48, .35, .24))
    board(m, "NORTH POLE", 0, -.84, 6.55, 4.45, .82, "Teal", "Gold")
    for i in range(8):
        angle = pi * i / 4
        m.gem("Ice", (2.02 * cos(angle), 2.02 * sin(angle), .55), .12)


def tree(m, height, diameter, ornament):
    radius = diameter / 2
    m.frustum("Wood", (0, 0, 0), radius * .13, radius * .09, height * .29, 8)
    rng = random.Random(433)
    for layer, (low, tall, width) in enumerate(((.15,.38,1), (.34,.35,.79), (.53,.32,.56), (.72,.24,.36))):
        base, rise, spread = low * height, tall * height, width * radius
        angle = layer * .39
        count = 12
        rings = []
        for scale, lift in ((1, 0), (.72, .28), (.40, .61), (.06, 1)):
            rings.append([(spread * scale * (1 if i % 2 == 0 else .78) * cos(a),
                           spread * scale * (1 if i % 2 == 0 else .78) * sin(a),
                           base + rise * lift + (.085 * rise if i % 2 else 0))
                          for i in range(count) for a in (angle + i * 2 * pi / count,)])
        vertices = [v for ring in rings for v in ring]
        m.add(rings[0], [tuple(reversed(range(count)))], "Fir")
        m.add(rings[-1], [tuple(range(count))], "Pine")
        for band in range(3):
            for i in range(count):
                a, b = band * count + i, band * count + (i + 1) % count
                paint = ("Pine", "Needles", "Fir")[(i + band + layer) % 3]
                if not ornament and (i + layer) % 4 < 2 and band >= 1:
                    paint = "Snow" if band == 2 else "Frost"
                m.add([vertices[n] for n in (a, b, b + count, a + count)], [(0, 1, 2, 3)], paint)
                if ornament and band == 0:
                    x, y, z = Vector(vertices[a]).lerp(Vector(vertices[b]), .35)
                    bulb = ("Amber", "Ice", "Berry", "Gold")[rng.randrange(4)]
                    m.gem(bulb, (x * 1.015, y * 1.015, z - .075 * spread), .084 * radius)
                    if i % 2 == 0:
                        m.gem("Scarlet" if layer % 2 == 0 else "Gold",
                              (x * .89, y * .89, z + .19 * rise), .107 * radius)
    if ornament:
        star(m, (0, -.032 * height, height * 1.026), height * .095, "Gold")


def present(m, x, y, base, width, depth, height, paper, ribbon, rotation=0):
    def box(paint, local, size, roll=0):
        # Preserve the same pivot for the box, crossing ribbons and raised bow.
        a, b, z = local
        m.box(paint, (x + a * cos(rotation) - b * sin(rotation),
                      y + a * sin(rotation) + b * cos(rotation), base + z),
              size, rotation + roll)

    box(paper, (0, 0, height * .48), (width, depth, height * .96))
    box(paper, (0, 0, height * .91), (width * 1.045, depth * 1.045, height * .18))
    band = min(width, depth) * .16
    box(ribbon, (0, 0, height + .013), (width * 1.046, band, .030))
    box(ribbon, (0, 0, height + .031), (band, depth * 1.046, .030))
    for side in (-1, 1):
        for start, end, extent in ((0, height * .82, 1), (height * .82, height, 1.045)):
            z = (start + end) / 2
            box(ribbon, (side * (width * extent / 2 + .009), 0, z), (.021, band, end - start))
            box(ribbon, (0, side * (depth * extent / 2 + .009), z), (band, .021, end - start))
        box(ribbon, (side * band * .81, 0, height + band * .44),
            (band * 1.27, band * .71, band * .79), side * .35)
    box(ribbon, (0, 0, height + band * .24), (band * .69, band * .78, band * .63))


def gift_stack(m):
    m.box("Wood", (0, 0, .12), (3.10, 2.2, .22))
    for x in (-1.05, 0, 1.05):
        m.box("Timber", (x, 0, .055), (.21, 2.21, .11))
    present(m, -.69, .16, .23, 1.42, 1.17, 1.06, "Scarlet", "Gold", -.12)
    present(m, .69, -.14, .23, 1.23, 1.47, .68, "Teal", "Cream", .16)
    present(m, -.64, .18, 1.29, .87, .90, .61, "Blue", "Ice", .29)
    present(m, .69, -.12, .91, .67, .78, .72, "Plum", "Gold", -.22)


def workshop(m):
    """A clapboard toy factory built around an offset, open delivery passage."""
    front, back = -3.23, 3.20
    opening = 8.20
    wings = [(-14.05, 5.85, 7.78, 10.76, "Brick"),
             (11.94, 3.74, 6.48, 8.54, "Scarlet")]
    for x, half, eave, ridge, paint in wings:
        left, right = x - half, x + half
        body = [(left, 0), (right, 0), (right, eave), (x, ridge), (left, eave)]
        m.profile(paint, body, front, back)
        m.box("Wood", (x, 0, .25), (2 * half, 6.55, .50))
        gable(m, x, front - .38, back + .34, half + .25, eave + .04, ridge + .15, "Pine")
        for index in range(12):
            z = .68 + index * .48
            if z < eave - .25:
                m.box("Crimson", (x, front - .012, z), (2 * half - .02, .035, .047))
        for edge in (left + .12, right - .12):
            m.box("Cream", (edge, front - .066, (eave + .49) / 2), (.24, .17, eave - .49))
        m.box("Cream", (x, front - .10, eave - .13), (2 * half, .34, .22))
        for y in (-1.14, 1.14):
            outside = left - .035 if x < 0 else right + .035
            direction = -1 if x < 0 else 1
            m.box("Cream", (outside, y, 2.6), (.15, 1.50, 2.1))
            m.box("Amber", (outside + direction * .09, y, 2.6), (.05, 1.25, 1.85))
            m.box("Timber", (outside + direction * .125, y, 2.6), (.07, .065, 1.87))

    # The taller wing is the toy showroom. Its awning and display windows
    # establish the scale of the building beside the large delivery opening.
    for x in (-17.25, -14.50, -11.75):
        window(m, x, front - .03, 3.18, 2.15, 2.44, "Cream")
        window(m, x, front, 6.61, 1.65, 1.40, "Cream")
    for i in range(15):
        paint = "Scarlet" if i % 2 == 0 else "Cream"
        x = -14.50 + (i - 7) * .545
        m.box(paint, (x, front - .62, 4.92), (.547, 1.32, .12), .21, "X")
        m.box(paint, (x, front - 1.26, 4.62), (.547, .11, .38))
    door(m, -9.42, front, 1.25, 2.78, "Teal")
    m.box("Wood", (-9.42, front - .35, .11), (1.69, .74, .22))
    gift_stack_offset = -16.1
    present(m, gift_stack_offset, front - .77, 0, .72, .62, .67, "Teal", "Gold", .12)
    present(m, gift_stack_offset + .78, front - .62, 0, .80, .72, .44, "Scarlet", "Cream", -.11)
    window(m, 10.67, front, 2.65, 2.30, 2.20, "Cream")
    window(m, 13.20, front, 4.84, 1.44, 1.35, "Cream")
    door(m, 13.67, front, 1.40, 2.56, "Teal")
    m.box("Wood", (13.67, front - .32, .11), (1.88, .70, .22))

    # The delivery opening stays square behind a rounded ornamental arch.
    # All lintel stone starts outside or above the truck clearance envelope.
    m.box("Brick", (0, -.11, 7.57), (2 * opening, 6.0, 3.84))
    arch = [(8.15 * cos(a), 5.88 + .95 * sin(a))
            for i in range(17) for a in (pi * (16 - i) / 16,)]
    for i, (left, right) in enumerate(zip(arch, arch[1:])):
        x0, z0 = left
        x1, z1 = right
        m.profile("Cream" if i % 2 == 0 else "Gold",
                  [(x0,z0), (x1,z1), (x1,z1+.35), (x0,z0+.35)], front - .24, front - .035)
    for side in (-1, 1):
        m.box("Cream", (side * 8.46, front - .095, 2.94), (.51, .31, 5.88))
        m.box("Wood", (side * 8.56, front - .13, .28), (.71, .42, .56))

    # A centered gable and large wreath put the name above the loading bay.
    m.profile("Brick", [(-6.9,9.42), (6.9,9.42), (0,13.28)], front, back)
    gable(m, 0, front - .37, back + .33, 7.19, 9.39, 13.49, "Teal")
    for side in (-1, 1):
        m.box("Snow", (side * 7.24, -.04, 9.58), (1.67, 6.69, .20))
        window(m, side * 3.44, front - .03, 9.82, 1.40, 1.42, "Cream")
    board(m, "SANTA'S WORKSHOP", 0, front - .25, 8.20, 12.85, 1.36, "Teal", "Cream")
    for i in range(24):
        a = 2 * pi * i / 24
        x, z = 1.14 * cos(a), 11.00 + 1.14 * sin(a)
        m.gem("Fir" if i % 3 == 0 else "Needles", (x, front - .25, z), .32)
        if i % 4 == 0:
            m.gem("Berry", (x, front - .55, z), .111)
    for side in (-1, 1):
        m.box("Scarlet", (side * .23, front - .54, 10.03), (.53, .18, .26), side * .29, "Y")
        m.box("Scarlet", (side * .19, front - .52, 9.76), (.17, .17, .50), side * .26, "Y")
    m.gem("Gold", (0, front - .65, 10.02), .17)

    bulbs(m, (-19.67, front - .27, 7.57), (-8.44, front - .27, 7.57), 16, .10)
    bulbs(m, (8.44, front - .27, 6.34), (15.46, front - .27, 6.34), 10, .10)
    bulbs(m, (-6.50, front - .39, 7.29), (6.50, front - .39, 7.29), 19, .11)

    # A single brick chimney rises behind the right wing, with a snowy cap.
    m.box("Brick", (13.32, 1.96, 7.99), (1.22, 1.04, 3.2))
    for z in (8.29, 8.63, 8.97, 9.31):
        m.box("Crimson", (13.32, 1.96, z), (1.26, 1.08, .07))
    m.box("Cream", (13.32, 1.96, 9.67), (1.55, 1.41, .25))
    m.box("Snow", (13.32, 1.96, 9.85), (1.62, 1.49, .13))


def lantern(m):
    m.frustum("Stone", (0, 0, 0), .48, .42, .20)
    m.frustum("Steel", (0, 0, .20), .25, .16, .54)
    m.frustum("Steel", (0, 0, .74), .13, .095, 2.91)
    m.frustum("Gold", (0, 0, 3.58), .24, .38, .24)
    m.frustum("Amber", (0, 0, 3.82), .31, .43, .71, 4, pi / 4)
    for i in range(4):
        a = pi / 4 + i * pi / 2
        m.box("Steel", (.265 * cos(a), .265 * sin(a), 4.15), (.07, .07, .77))
    m.frustum("Steel", (0, 0, 4.49), .60, .13, .43, 4, pi / 4)
    m.frustum("Snow", (0, 0, 4.60), .50, .10, .38, 4, pi / 4)
    m.gem("Gold", (0, 0, 5.01), .16)


def stall(m):
    for side in (-1, 1):
        for y in (-.92, .95):
            m.box("Timber", (side * 1.57, y, 1.35), (.18, .19, 2.7))
    m.box("Teal", (0, -.86, .51), (3.08, .19, 1.01))
    for i in range(9):
        m.box("Mint" if i % 3 == 0 else "Teal", ((i - 4) * .342, -.96, .51), (.29, .039, .84))
    m.box("Wood", (0, -.86, 1.04), (3.46, .66, .16))
    m.box("Timber", (0, .94, 1.14), (3.16, .16, 1.64))
    for i in range(9):
        paint = "Scarlet" if i % 2 == 0 else "Cream"
        m.box(paint, ((i - 4) * .424, .06, 2.76), (.423, 2.52, .13), .24, "X")
        m.box(paint, ((i - 4) * .424, -1.17, 2.35), (.42, .085, .31))
    bulbs(m, (-1.67, -1.23, 2.16), (1.67, -1.23, 2.16), 10)
    present(m, -.88, -.86, 1.12, .65, .54, .40, "Blue", "Gold", .12)
    present(m, .78, -.86, 1.12, .73, .59, .40, "Plum", "Cream", -.12)


def fence(m):
    for x in (-2.06, 2.06):
        m.box("Timber", (x, 0, .71), (.26, .28, 1.42))
        m.box("Snow", (x, 0, 1.47), (.31, .32, .1))
    for z in (.43, .94):
        m.box("Wood", (0, 0, z), (4.18, .14, .19))
    for i in range(9):
        x = (i - 4) * .417
        m.profile("Cream", [(x-.09,.12), (x+.09,.12), (x+.09,1.10),
                             (x,1.24), (x-.09,1.10)], -.116, -.022)
    bulbs(m, (-1.93, -.145, 1.01), (1.93, -.145, 1.01), 10, .052)


MODELS = {
    "BakeryFacade": lambda m: storefront(m, "Bakery"),
    "ToyShopFacade": lambda m: storefront(m, "ToyShop"),
    "PostOfficeFacade": lambda m: storefront(m, "PostOffice"),
    "GingerbreadCottage": lambda m: cottage(m, "GingerbreadCottage"),
    "MintCottage": lambda m: cottage(m, "MintCottage"),
    "PlumCottage": lambda m: cottage(m, "PlumCottage"),
    "SantasWorkshop": workshop,
    "NorthPole": north_pole,
    "CandyCane": lambda m: cane(m, 2.45, "CandyRed", .127),
    "MintCandyCane": lambda m: cane(m, 3.68, "CandyMint", .176),
    "SnowyFir": lambda m: tree(m, 5.0, 3.1, False),
    "ChristmasTree": lambda m: tree(m, 4.3, 3.55, True),
    "SquareChristmasTree": lambda m: tree(m, 9.4, 6.0, True),
    "RedPresent": lambda m: present(m, 0, 0, 0, 1.20, 1.04, .83, "Scarlet", "Gold"),
    "TealPresent": lambda m: present(m, 0, 0, 0, .84, 1.15, 1.19, "Teal", "Cream"),
    "BluePresent": lambda m: present(m, 0, 0, 0, 1.67, 1.22, .55, "Blue", "Ice"),
    "PlumPresent": lambda m: present(m, 0, 0, 0, .66, .68, .64, "Plum", "Gold"),
    "PresentPallet": gift_stack,
    "VillageLantern": lantern,
    "MarketStall": stall,
    "FenceSection": fence,
}


def pack(obj):
    """Reuse the truck packer, with the same coordinate, index and normal convention."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    packed = PackedMesh()
    colors = list(PALETTE)
    for slot, material in enumerate(mesh.materials):
        vertices = {}
        positions, normals, indices = [], [], []
        for tri in mesh.loop_triangles:
            if tri.material_index != slot:
                continue
            assert tri.area > 1e-8, (obj.name, tri.index)
            for index, loop in zip(tri.vertices, tri.loops):
                nx, ny, nz = mesh.corner_normals[loop].vector
                normal = (nx, nz, -ny)
                key = (index, normal)
                if key not in vertices:
                    vertices[key] = len(positions)
                    x, y, z = mesh.vertices[index].co
                    positions.append((x, z, -y))
                    normals.append(normal)
                indices.append(vertices[key])
        assert 0 < len(indices) < 65536, obj.name
        packed.append(positions, normals, [(0, 0)] * len(positions), indices, colors.index(material.name))
    assert len(packed.vertices) < 65536
    return packed.encode(), len(mesh.loop_triangles)


def write_source(payloads):
    source = ROOT / "SantasWorkshop" / "src" / "VillageModels.cs"
    colors = ", ".join(f"0x{code}" for code, _ in PALETTE.values())
    emissions = ", ".join(f"{amount:.2f}f" for _, amount in PALETTE.values())
    smoothness = ", ".join(f"{SMOOTHNESS.get(name, 0):.2f}f" for name in PALETTE)
    lines = ["// Generated by tools/village/build.py.",
             "namespace HalfGripSantasWorkshop", "{", "\tinternal enum VillageAsset", "\t{"]
    lines.extend(f"\t\t{name}," for name in payloads)
    lines.extend(["\t}", "", "\tinternal static class VillageModels", "\t{",
                  f"\t\tinternal static readonly uint[] Colors = {{ {colors} }};",
                  f"\t\tinternal static readonly float[] Emission = {{ {emissions} }};",
                  f"\t\tinternal static readonly float[] Smoothness = {{ {smoothness} }};",
                  "", "\t\tinternal static string Data(VillageAsset asset) => asset switch", "\t\t{"])
    lines.extend(f"\t\t\tVillageAsset.{name} => {name}," for name in payloads)
    lines.extend(["\t\t\t_ => throw new System.ArgumentOutOfRangeException(nameof(asset)),", "\t\t};"])
    for name, data in payloads.items():
        lines.extend(["", f"\t\tprivate const string {name} ="])
        chunks = [data[i:i + 112] for i in range(0, len(data), 112)]
        lines.extend(f'\t\t\t"{part}"' + (" +" if i < len(chunks) - 1 else ";")
                     for i, part in enumerate(chunks))
    lines.extend(["\t}", "}", ""])
    source.write_text("\n".join(lines))


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def setup_render(scene):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 3
    scene.render.threads_mode = "FIXED"
    scene.render.threads = 6
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.world = bpy.data.worlds.new("Winter sky")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.17, .25, .42, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .33

    data = bpy.data.cameras.new("Catalog camera")
    data.type = "ORTHO"
    camera = bpy.data.objects.new(data.name, data)
    bpy.context.collection.objects.link(camera)
    scene.camera = camera

    def area(name, color):
        light = bpy.data.lights.new(name, "AREA")
        light.color = color
        obj = bpy.data.objects.new(name, light)
        bpy.context.collection.objects.link(obj)
        return obj

    lights = (area("Moonlit key", (.71, .84, 1)), area("Cool rim", (.44, .67, 1)),
              area("Soft fill", (1, .73, .54)))
    m = Model()
    m.box("Stage", (0, 0, -.11), (500, 500, .20))
    stage = bpy.data.materials.new("Blue-grey preview ground")
    stage.diffuse_color = (.092, .144, .228, 1)
    m.make("Preview ground", {"Stage": stage})
    return camera, lights


def render(obj, scene, camera, lights, output):
    for mesh in bpy.data.objects:
        if mesh.type == "MESH" and mesh.name != "Preview ground":
            mesh.hide_render = mesh != obj
    resolution = (1130, 430) if obj.name == "SantasWorkshop" else (660, 470)
    scene.render.resolution_x, scene.render.resolution_y = resolution
    corners = [Vector(v) for v in obj.bound_box]
    center = sum(corners, Vector((0, 0, 0))) / len(corners)
    span = max(obj.dimensions)
    direction = Vector((.49, -1, .51))
    if obj.name == "SantasWorkshop":
        direction = Vector((-.31, -1, .37))
    if obj.name == "NorthPole":
        direction = Vector((.29, -1, .33))
    camera.location = center + direction * 2.5 * span
    aim(camera, center)
    inv = camera.rotation_euler.to_matrix().transposed()
    points = [inv @ (v - center) for v in corners]
    width = max(p.x for p in points) - min(p.x for p in points)
    height = max(p.y for p in points) - min(p.y for p in points)
    camera.data.ortho_scale = max(width, height * resolution[0] / resolution[1]) * 1.065
    for light, direction, power in zip(lights, [(-.55,-.85,1.55), (.65,.6,1.1), (1,-1,.48)], (175,125,42)):
        light.location = center + Vector(direction) * span
        light.data.size = span * 1.1
        light.data.energy = power * span ** 2
        aim(light, center)
    scene.render.filepath = str(output / f"{obj.name}.png")
    bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    preview = Path(args[0]).resolve() if args else None
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    materials = make_materials()
    payloads, objects = {}, []
    export = HERE / "models"
    export.mkdir(exist_ok=True)
    for name, build in MODELS.items():
        model = Model()
        build(model)
        obj = model.make(name, materials)
        for v in obj.data.vertices:
            assert v.co.z >= -1e-5, name
        if name == "SantasWorkshop":
            for polygon in obj.data.polygons:
                face = [obj.data.vertices[i].co for i in polygon.vertices]
                assert (min(v.z for v in face) >= 5.64 or max(v.x for v in face) <= -8.19
                        or min(v.x for v in face) >= 8.19), "Workshop opening would be blocked"
        payloads[name], count = pack(obj)
        assert count < (5000 if name == "SantasWorkshop" else 4000), (name, count)
        print(f"{name}: {count} triangles", flush=True)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.gltf(filepath=str(export / f"{name}.glb"), use_selection=True,
                                  export_animations=False, export_texcoords=False)
        objects.append(obj)
    write_source(payloads)
    if preview:
        preview.mkdir(exist_ok=True, parents=True)
        camera, lights = setup_render(scene)
        selected = set(args[1:])
        for obj in objects:
            if not selected or obj.name in selected:
                render(obj, scene, camera, lights, preview)


if __name__ == "__main__":
    main()
