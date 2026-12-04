"""Paint the in-game atlas and render the six-light column at dashboard scale."""

from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[2]
SIZE = 16
SHAPE = [(5, 1), (10, 1), (14, 5), (14, 10), (10, 14), (5, 14), (1, 10), (1, 5)]
GLYPHS = [
    ("#71c9ff", (  # Ammo
        "..##...", ".####..", ".####..", "#######",
        "#######", ".####..", ".####..",
    )),
    ("#f98f68", (  # Rolling barrel
        ".#####.", ".#...#.", "#######", ".#...#.",
        ".#...#.", "#######", ".#####.",
    )),
    ("#ffa03f", (  # Explosion
        "..#...#", "#..#.#.", ".#.#.#.", "..###..",
        "#######", ".#####.", "..###..",
    )),
    ("#9bdd60", (  # Sap
        "...#...", "..###..", "..###..", ".#####.",
        "#######", "#######", ".#####.",
    )),
    ("#e7f3ff", (  # Snow cloud
        "..##...", ".####..", "####.#.", "#######",
        ".#####.", ".......", ".#.#.#.",
    )),
    ("#55e0ef", (  # Ice
        "...#...", "..###..", ".#####.", "#######",
        ".#####.", "..###..", "...#...",
    )),
    ("#ff6574", (  # Brake-check or side swipe
        ".#####.", "##...##", "##.#.##", "##.#.##",
        "##...##", "##.#.##", ".#####.",
    )),
]


def socket():
    cell = Image.new("RGBA", (SIZE, SIZE))
    draw = ImageDraw.Draw(cell)
    draw.polygon(SHAPE, fill="#201a1d")
    draw.line([(1, 7), (1, 5), (5, 1), (10, 1), (13, 4)], fill="#5e4c49")
    draw.ellipse((3, 3, 12, 12), fill="#0e1116")
    draw.arc((3, 3, 12, 12), 5, 170, fill="#64534d")
    return cell


def lens(color, glyph):
    cell = Image.new("RGBA", (SIZE, SIZE))
    draw = ImageDraw.Draw(cell)
    draw.ellipse((3, 3, 12, 12), fill=color)
    draw.line((6, 4, 9, 4), fill="#fff2d1")
    for y, row in enumerate(glyph):
        for x, pixel in enumerate(row):
            if pixel == "#":
                draw.point((x + 4, y + 5), fill="#211b26")
    return cell


def main():
    base = socket()
    lit = [lens(*glyph) for glyph in GLYPHS]
    atlas = Image.new("RGBA", (SIZE * (1 + len(lit)), SIZE))
    for i, cell in enumerate([base, *lit]):
        atlas.paste(cell, (i * SIZE, 0))
    atlas.save(ROOT / "SantasWorkshop/textures/dash.png")

    # Pair the ammo and rolling-barrel states in the top socket. The other five
    # rows stay fixed. Each column shows one possible active warning.
    preview = Image.new("RGB", (172, 138), "#332b2a")
    panel = ImageDraw.Draw(preview)
    for i, cell in enumerate(lit):
        x = 6 + 24 * i
        panel.rounded_rectangle((x - 2, 8, x + 17, 129), radius=4,
                                fill="#423635", outline="#594943")
        for row in range(6):
            preview.paste(base, (x, 13 + 19 * row), base)
        preview.paste(cell, (x, 13 + 19 * max(0, i - 1)), cell)
    preview.resize((688, 552), Image.Resampling.NEAREST).save(ROOT / "docs/dash-preview.png")


if __name__ == "__main__":
    main()
