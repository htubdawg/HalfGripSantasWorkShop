"""Assemble the individual Blender renders into the handoff sheets with Pillow."""

from pathlib import Path
import sys

from PIL import Image, ImageDraw, ImageFont


ARCHITECTURE = [
    [("BakeryFacade", "Bakery"), ("ToyShopFacade", "Toy shop"), ("PostOfficeFacade", "Post office")],
    [("GingerbreadCottage", "Gingerbread cottage"), ("MintCottage", "Mint cottage"),
     ("PlumCottage", "Plum cottage")],
    [("SantasWorkshop", "Santa's Workshop"), ("NorthPole", "The North Pole")],
]
NARROW = {"CandyCane", "MintCandyCane", "SnowyFir", "ChristmasTree",
          "SquareChristmasTree", "NorthPole", "VillageLantern"}
PROPS = [
    [("CandyCane", "Candy cane"), ("MintCandyCane", "Mint candy cane"), ("SnowyFir", "Snowy fir"),
     ("ChristmasTree", "Christmas tree"), ("SquareChristmasTree", "Square Christmas tree")],
    [("RedPresent", "Red present"), ("TealPresent", "Tall present"), ("BluePresent", "Wide present"),
     ("PlumPresent", "Small present"), ("PresentPallet", "Present pallet")],
    [("VillageLantern", "Village lantern"), ("MarketStall", "Market stall"), ("FenceSection", "Fence section")],
]


def sheet(rows, title, source, target):
    width, row_height, gutter, header = 1560, 354, 12, 79
    page = Image.new("RGB", (width, row_height * len(rows) + header + gutter), "#141c2b")
    draw = ImageDraw.Draw(page)
    heading = ImageFont.truetype("DejaVuSans-Bold.ttf", 37)
    caption = ImageFont.truetype("DejaVuSans.ttf", 21)
    draw.text((gutter, 18), title, font=heading, fill="#f3f6f7")
    for row_index, row in enumerate(rows):
        y = header + row_index * row_height
        units = [2 if name == "SantasWorkshop" else 1 for name, _ in row]
        cell = (width - (len(row) + 1) * gutter) // sum(units)
        x = gutter
        for (name, label), span in zip(row, units, strict=True):
            w, h = cell * span, row_height - gutter
            with Image.open(source / f"{name}.png") as raw:
                art = raw.convert("RGB")
            if name in NARROW:
                margin = (art.width - art.height) // 2
                art = art.crop((margin, 0, art.width - margin, art.height))
            art.thumbnail((w, h - 34), Image.Resampling.LANCZOS)
            left, top = (w - art.width) // 2, (h - 34 - art.height) // 2
            page.paste(art, (x + left, y + top))
            if left:
                right = w - left - art.width
                page.paste(art.crop((0, 0, 1, art.height)).resize((left, art.height)), (x, y + top))
                page.paste(art.crop((art.width - 1, 0, art.width, art.height)).resize((right, art.height)),
                           (x + left + art.width, y + top))
            if top:
                end = y + top + art.height
                page.paste(page.crop((x, y + top, x + w, y + top + 1)).resize((w, top)), (x, y))
                page.paste(page.crop((x, end - 1, x + w, end)).resize((w, y + h - 34 - end)), (x, end))
            draw.rectangle((x, y + h - 34, x + w, y + h), fill="#202b3c")
            draw.text((x + w / 2, y + h - 17), label, font=caption, anchor="mm", fill="#f2e5cd")
            x += w + gutter
    page.save(target, quality=93, subsampling=0, optimize=True)


if __name__ == "__main__":
    source, output = (Path(arg) for arg in sys.argv[1:])
    sheet(ARCHITECTURE, "Village buildings & landmarks", source, output / "village-buildings.jpg")
    sheet(PROPS, "Christmas scenery", source, output / "village-props.jpg")
