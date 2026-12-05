# SPDX-License-Identifier: Apache-2.0
"""Draw the five alternate PawPal styles. Requires Pillow 13.0.0."""
from io import BytesIO
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

from PIL import Image, ImageColor, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
STYLES = ("cozystorybook", "deskdoodle", "papercutout", "retrolcd", "soft3d")
POSES = {"idle": 5, "walk": 6, "sleep": 4, "eat": 3, "greet": 3,
         "yawn": 3, "nudge": 3, "trick": 3}
ROOM = ("cushion", "toybasket", "scratchingpost", "dogbed", "windowperch", "ramp",
        "shelf", "hideout", "tunnel", "blanket", "door", "foodbowl", "waterbowl",
        "cardboardbox", "plant")
PALETTES = {
    # Fur, fur shadow, light fur, blush, dark detail, habitat accent.
    "cozystorybook": ("#dd9b73", "#b98165", "#f7e5c4", "#cd8991", "#584249", "#7d9e8a"),
    "deskdoodle": ("#fff2d6", "#eadbc6", "#fff9eb", "#ebacbe", "#342c4c", "#e7d4f4"),
    "papercutout": ("#ce907a", "#9d6573", "#fce2be", "#c36783", "#55394f", "#77a7ae"),
    "retrolcd": ("#acbf80", "#718653", "#d9dfa3", "#9bad73", "#263f30", "#82955e"),
    "soft3d": ("#e6a16c", "#bd795d", "#ffe6c8", "#eb999d", "#573741", "#a38ace"),
}


class Art:
    def __init__(self, style):
        self.style = style
        self.scale = 1 if style == "retrolcd" else 3
        self.image = Image.new("RGBA", (48 * self.scale, 48 * self.scale))
        self.draw = ImageDraw.Draw(self.image)
        self.fur, self.shade, self.cream, self.rose, self.ink, self.accent = PALETTES[style]

    def shape(self, kind, coords, fill, *, outline=True):
        scale = self.scale
        if self.style == "papercutout" and kind == "ellipse" and outline:
            x1, y1, x2, y2 = coords
            w, h = x2 - x1, y2 - y1
            coords = [(x1 + w * x, y1 + h * y) for x, y in (
                (.02, .38), (.24, .07), (.66, 0), (.95, .19), (1, .58),
                (.80, .91), (.41, 1), (.12, .77))]
            kind = "polygon"
        if kind == "polygon":
            xy = [(round(x * scale), round(y * scale)) for x, y in coords]
        else:
            xy = tuple(round(n * scale) for n in coords)
        draw = self.draw
        if self.style == "papercutout":
            shift = 1.25 * scale
            moved = [(round(x + shift), round(y + shift)) for x, y in xy] if kind == "polygon" else tuple(round(n + shift) for n in xy)
            shadow = Image.new("RGBA", self.image.size)
            getattr(ImageDraw.Draw(shadow), kind)(moved, fill="#452f5366")
            self.image.alpha_composite(shadow)
        edge = self.ink if outline and self.style in ("deskdoodle", "retrolcd") else None
        width = scale if self.style == "retrolcd" else 2
        if self.style in ("soft3d", "cozystorybook") and outline:
            mask = Image.new("L", self.image.size)
            getattr(ImageDraw.Draw(mask), kind)(xy, fill=255)
            base = ImageColor.getrgb(fill)
            sample = mask.getbbox()
            top, bottom = sample[1], sample[3]
            surface = Image.new("RGB", self.image.size)
            shade = ImageDraw.Draw(surface)
            for y in range(top, bottom):
                for x in range(sample[0], sample[2]):
                    progress = (y - top) / max(1, bottom - top)
                    horizontal = (x - sample[0]) / max(1, sample[2] - sample[0])
                    if self.style == "soft3d":
                        light = 1.15 - .39 * progress + .16 * max(0, 1 - abs(horizontal - .35) * 2)
                    else:
                        grain = ((x * 19 ^ y * 31 ^ x * y * 7) % 17 - 8) * .007
                        light = 1.08 - .17 * progress + grain
                    shade.point((x, y), tuple(min(255, round(channel * light)) for channel in base))
            self.image.paste(surface, (0, 0), mask)
        else:
            getattr(draw, kind)(xy, fill=fill, outline=edge, width=width)

    def oval(self, xy, fill, **kwargs):
        self.shape("ellipse", xy, fill, **kwargs)

    def poly(self, xy, fill, **kwargs):
        self.shape("polygon", xy, fill, **kwargs)

    def line(self, points, fill=None, width=.7):
        self.draw.line([(round(x * self.scale), round(y * self.scale)) for x, y in points],
                       fill=fill or self.ink, width=max(1, round(width * self.scale)), joint="curve")

    def box(self, xy, fill):
        x1, y1, x2, y2 = xy
        self.poly([(x1, y1), (x2, y1), (x2, y2), (x1, y2)], fill)


def pet(style, species, pose, frame):
    a = Art(style)
    cat = species == "cat"
    asleep = pose == "sleep"
    step = (-2, -1, 1, 2, 1, -1)[frame] if pose == "walk" else 0
    lift = (1, 5, 2)[frame] if pose == "trick" else 0
    bob = (0, 0, -.5, -1, -.5, 0)[frame]
    if pose == "eat":
        bob += (3, 5, 4)[frame]
    head = (8 if asleep else 0) + bob - lift
    body = bob * .5 - lift
    fur = a.fur if cat or style in ("retrolcd", "deskdoodle") else a.shade
    a.oval((4, 41, 46, 45), "#32304766", outline=False)
    if cat and not asleep:
        move = (0, -2, 0, 2, 1, 0)[frame]
        a.line([(17, 35 + body), (10, 34 + body), (6, 30 + body), (5, 23 + move + body),
                (6, 17 + move + body), (8, 15 + move + body)], a.ink if style == "deskdoodle" else a.shade, 3.8)
        a.oval((5, 13 + move + body, 10, 19 + move + body), fur, outline=False)
    else:
        a.oval((5, 31 + body + step, 17, 40 + body + step), fur)
    if not asleep:
        for index, foot in enumerate((13 + step, 20 - step, 30 + step, 36 - step)):
            y = 41 + ((frame + index * 2) % 4 == 0) - lift
            a.oval((foot - 3, y - 7, foot + 3, y + 2), a.cream if index % 2 else a.shade)
    a.oval((8, 29 + body + (2 if asleep else 0), 39, 43 + body), fur)
    if cat:
        a.poly([(21, 22 + head), (21, 10 + head), (24, 10 + head), (30, 17 + head),
                (35, 17 + head), (41, 11 + head), (43, 13 + head), (43, 24 + head)], fur)
        a.poly([(23, 18 + head), (23, 12 + head), (28, 17 + head)], a.rose, outline=False)
        a.poly([(37, 17 + head), (41, 13 + head), (41, 19 + head)], a.rose, outline=False)
    a.oval((19, 17 + head, 45, 37 + head), a.fur)
    if not cat:
        a.oval((16, 15 + head, 27, 31 + head), fur)
        a.oval((38, 15 + head, 45, 26 + head), fur)
    a.oval((30, 25 + head, 46, 35 + head), a.cream)
    if asleep or pose == "idle" and frame == 2 or pose == "yawn":
        a.line([(27, 25 + head), (29, 26 + head), (31, 25 + head)])
        a.line([(36, 24 + head), (38, 25 + head), (40, 24 + head)])
    else:
        for x, y in ((29, 23), (38, 22)):
            a.oval((x - 1, y + head, x + 1, y + 3 + head), a.ink, outline=False)
    a.oval((39, 27 + head, 43, 29 + head), a.ink, outline=False)
    a.oval((24, 28 + head, 28, 30 + head), a.rose, outline=False)
    a.line([(41, 29 + head), (41, 31 + head), (39, 32 + head)])
    if pose == "yawn" or pose == "greet":
        a.oval((37, 31 + head, 42, 34 + head + frame * .5), a.ink, outline=False)
        a.oval((38, 33 + head, 41, 34 + head + frame * .5), a.rose, outline=False)
    if cat:
        for y in (28, 30):
            a.line([(22, y + head), (19, y + head - 1)], a.shade)
    if style == "deskdoodle":
        for x, y in ((12, 35), (15, 32), (18, 33), (22, 38), (26, 34)):
            a.line([(x, y + body + 2), (x + 2, y + body)], "#8b7896")
    if style == "papercutout":
        a.poly([(12, 33 + body), (20, 30 + body), (29, 33 + body), (22, 38 + body)], a.shade, outline=False)
        a.line([(22, 20 + head), (26, 18 + head), (31, 18 + head)], a.cream)
    if style == "soft3d":
        a.oval((23, 19 + head, 29, 21 + head), "#fff0db", outline=False)
        a.oval((12, 32 + body, 21, 35 + body), "#f6ba8b", outline=False)
        a.oval((40, 27 + head, 41, 28 + head), "#eecebd", outline=False)
    if asleep and frame > 0:
        a.line([(10, 22 - frame), (15, 22 - frame), (10, 26 - frame), (15, 26 - frame)], a.accent, 1.2)
    if pose == "eat" and frame != 1:
        a.oval((43, 36 + bob, 45, 38 + bob), a.accent, outline=False)
    if pose == "nudge":
        a.oval((35 + frame, 38, 42 + frame, 45), a.accent)
    if pose == "greet" or pose == "trick":
        y = 10 - frame * 2
        a.line([(10, y - 3), (10, y + 3)], a.accent, 1.1)
        a.line([(7, y), (13, y)], a.accent, 1.1)
    return a.image


def furniture(style, item):
    a = Art(style)
    a.oval((3, 38, 45, 44), "#3c344866", outline=False)
    match item:
        case "cushion" | "dogbed":
            a.oval((3, 22, 45, 42), a.accent)
            a.oval((8, 23, 40, 36), a.cream if item == "dogbed" else a.rose)
            a.line([(12, 33), (20, 35), (27, 35), (35, 33)], a.shade)
        case "foodbowl" | "waterbowl":
            a.poly([(5, 28), (43, 28), (38, 41), (10, 41)], a.accent)
            a.oval((5, 22, 43, 34), a.cream)
            a.oval((9, 25, 39, 32), a.shade if item == "foodbowl" else "#78b3bf")
            for x in (15, 22, 30):
                a.line([(x, 28), (x + 3, 27)], a.cream)
        case "toybasket" | "cardboardbox":
            a.poly([(7, 23), (40, 23), (37, 41), (11, 41)], a.fur)
            a.oval((7, 19, 40, 29), a.shade)
            if item == "toybasket":
                a.oval((13, 14, 25, 25), a.rose)
                a.oval((24, 12, 34, 24), a.accent)
            else:
                a.poly([(7, 22), (2, 16), (21, 16), (25, 22)], a.cream)
                a.poly([(25, 22), (24, 16), (44, 16), (40, 22)], a.fur)
            a.line([(17, 34), (31, 34)], a.cream)
        case "blanket":
            a.poly([(6, 27), (32, 22), (44, 35), (16, 42)], a.accent)
            for x in (10, 17, 24, 31):
                a.line([(x, 28), (x + 9, 37)], a.cream)
        case "plant":
            a.poly([(13, 28), (36, 28), (31, 42), (18, 42)], a.fur)
            a.line([(23, 33), (24, 12)], a.accent, 2)
            a.oval((12, 15, 25, 23), a.accent)
            a.oval((23, 8, 37, 19), a.accent)
            a.oval((23, 19, 38, 28), a.accent)
        case "ramp":
            a.poly([(5, 41), (42, 15), (43, 41)], a.fur)
            a.line([(10, 35), (42, 13)], a.cream, 2)
        case "scratchingpost" | "shelf":
            a.box((8, 35, 42, 41), a.accent)
            a.box((18, 12, 28, 36), a.fur)
            a.box((9, 10, 40, 16), a.cream)
            if item == "scratchingpost":
                for y in range(18, 35, 4):
                    a.line([(20, y), (26, y - 1)], a.shade)
        case "windowperch" | "door":
            a.box((10, 7, 38, 39), a.fur)
            a.box((14, 11, 34, 35), a.accent if item == "door" else a.cream)
            a.box((7, 37, 41, 42), a.shade)
            if item == "door":
                a.oval((27, 24, 31, 28), a.cream)
            else:
                a.line([(24, 12), (24, 35)], a.shade)
                a.line([(15, 23), (33, 23)], a.shade)
        case "tunnel" | "hideout":
            a.oval((6, 17, 42, 42), a.accent)
            a.oval((21, 21, 43, 41), a.fur)
            a.oval((26, 24, 40, 38), a.ink)
    return a.image


def write_image(archive, path, image):
    data = BytesIO()
    if image.width > 48:
        image = image.resize((96, 96), Image.Resampling.LANCZOS)
        image = image.quantize(colors=96, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)
    image.save(data, format="PNG", optimize=True)
    entry = ZipInfo(path)
    entry.compress_type = ZIP_DEFLATED
    archive.writestr(entry, data.getvalue())


if __name__ == "__main__":
    folder = ROOT / "assets/styles"
    folder.mkdir(exist_ok=True)
    for style in STYLES:
        with ZipFile(folder / (style + ".zip"), "w") as archive:
            for species in ("cat", "dog"):
                for pose, count in POSES.items():
                    for frame in range(count):
                        write_image(archive, f"{species}/{pose}-{frame}.png", pet(style, species, pose, frame))
            for item in ROOM:
                write_image(archive, f"room/{item}.png", furniture(style, item))
