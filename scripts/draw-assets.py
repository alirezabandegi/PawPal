# SPDX-License-Identifier: Apache-2.0
"""Draw PawPal's original indexed sprites. Requires Pillow 13.0.0."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
INK = "#442f43"
EYE = "#382638"
CREAM = "#ffe4bf"
LIGHT = "#fff1ea"
ROSE = "#e29194"


def companion(species, pose, frame):
    image = Image.new("RGBA", (48, 48))
    draw = ImageDraw.Draw(image)
    cat = species == "cat"
    asleep = pose == "sleep"
    walk = pose == "walk"
    coat, sun, shade = ("#e6a06b", "#ffc68c", "#b86453") if cat else (
        "#d89050", "#ffba72", "#ad6549")
    bob = (0, -1, -2, -1, 0, 0)[frame] if walk else (0, 0, 0, -1, -1)[frame]
    if asleep:
        bob = (0, 0, -1, -1)[frame]
    drop = 8 if asleep else 0
    y = bob + drop

    def shape(points, fill, offset=0, outline=None):
        draw.polygon([(x, z + offset) for x, z in points], fill=fill, outline=outline)

    def rect(box, fill, offset=0):
        x1, y1, x2, y2 = box
        draw.rectangle((x1, y1 + offset, x2, y2 + offset), fill=fill)

    draw.ellipse((4, 40, 43, 45), fill="#30223965")
    if cat:
        tail = (0, 1, 2, 1, 0, -1)[frame] if walk else (0, 1, 1, 0, -1)[frame]
        if asleep:
            shape([(19, 34), (11, 33), (6, 33), (3, 35), (3, 39),
                   (7, 42), (17, 42), (22, 38)], coat, bob, INK)
            rect((4, 38, 6, 39), shade, bob)
        else:
            shape([(18, 30), (13, 30), (10, 28), (9, 23 + tail),
                   (10, 17 + tail), (9, 14 + tail), (6, 13 + tail),
                   (4, 15 + tail), (3, 21), (3, 27), (6, 33), (13, 37),
                   (18, 36)], coat, bob, INK)
            rect((4, 22, 8, 24), shade, bob)
            rect((5, 16 + tail, 8, 18 + tail), shade, bob)
    else:
        wag = (0, 1, 3, 3, 1, 0)[frame] if walk else (1, 0, 2, 1, 0)[frame]
        shape([(15, 33), (10, 31), (6, 28 + wag + drop // 2),
               (4, 24 + wag + drop // 2), (5, 21 + wag + drop // 2),
               (8, 23 + wag + drop // 2), (12, 27), (17, 28)], CREAM, bob, INK)

    if asleep:
        shape([(9, 35), (13, 30), (22, 29), (32, 30), (37, 37), (35, 41),
               (29, 43), (13, 43), (9, 40)], coat, bob, INK)
        rect((14, 33, 22, 34), sun, bob)
    else:
        stride = (-2, -1, 1, 2, 1, -1)[frame] if walk else 0
        body = [(10, 30), (15, 26), (24, 25), (34, 28), (38, 33),
                (35, 38), (31, 40), (15, 39), (10, 36)] if cat else [
                    (8, 31), (13, 27), (24, 27), (34, 29), (39, 33),
                    (38, 37), (31, 40), (14, 40), (9, 37)]
        shape(body, coat, bob, INK)
        shape([(12, 34), (19, 36), (30, 36), (34, 34), (32, 38),
               (17, 38), (13, 37)], shade, bob)
        rect((16, 29, 23, 30), sun, bob)
        for index, foot in enumerate((13 + stride, 20 - stride, 29 - stride, 35 + stride)):
            bottom = 43 - ((frame + index * 2) % 4 == 0) if walk else 43
            shape([(foot - 2, 37), (foot + 3, 37), (foot + 4, bottom - 1),
                   (foot + 3, bottom), (foot - 2, bottom), (foot - 3, bottom - 1)],
                  CREAM if index % 2 else shade, 0, INK)
        if cat:
            rect((16, 28, 17, 32), shade, bob)
            rect((20, 27, 21, 31), shade, bob)

    if cat:
        shape([(20, 24), (20, 13), (22, 10), (28, 16), (34, 16), (38, 11),
               (40, 11), (42, 14), (43, 22), (45, 25), (45, 30), (42, 34),
               (37, 36), (28, 36), (22, 33), (19, 29)], sun, y, INK)
        shape([(22, 14), (23, 14), (27, 18), (22, 20)], ROSE, y)
        shape([(37, 17), (39, 14), (40, 19)], ROSE, y)
        rect((29, 17, 30, 21), shade, y)
        rect((33, 17, 34, 20), shade, y)
        rect((21, 25, 23, 26), shade, y)
        rect((21, 28, 22, 29), shade, y)
        shape([(29, 29), (34, 28), (42, 29), (43, 31), (39, 34),
               (30, 34), (27, 32)], CREAM, y)
    else:
        shape([(17, 23), (16, 16), (18, 12), (22, 10), (26, 13), (28, 17),
               (34, 17), (37, 10), (41, 11), (43, 16), (43, 23), (46, 26),
               (47, 29), (47, 32), (43, 35), (37, 37), (28, 37), (22, 34),
               (18, 30)], sun, y, INK)
        shape([(17, 20), (17, 15), (21, 12), (24, 15), (24, 20),
               (22, 23), (19, 24)], shade, y, INK)
        shape([(37, 17), (39, 13), (41, 14), (41, 19)], ROSE, y)
        shape([(33, 18), (35, 18), (36, 23), (40, 25), (46, 27),
               (46, 32), (42, 35), (29, 35), (24, 30), (24, 27),
               (30, 24)], CREAM, y)
    blink = asleep or (pose == "idle" and frame == 2)
    for x, eye_y in ((28, 25), (39, 24)):
        if blink:
            rect((x, eye_y + 1, x + 3, eye_y + 1), EYE, y)
            rect((x + 1, eye_y + 2, x + 2, eye_y + 2), EYE, y)
        else:
            rect((x, eye_y - 1, x + 2, eye_y + 2), EYE, y)
            rect((x, eye_y - 1, x, eye_y - 1), LIGHT, y)
    rect((24, 29, 26, 29), ROSE, y)
    nose = 35 if cat else 40
    rect((nose, 28, nose + (2 if cat else 4), 29), "#a24f62" if cat else EYE, y)
    rect((nose + 1, 30, nose + 1, 31), EYE, y)
    rect((nose - 1, 32, nose + 2, 32), EYE, y)
    if not cat and not asleep and walk:
        rect((nose - 1, 33, nose + 1, 34), ROSE, y)
    if asleep:
        sx, sy = 22 - frame * 2, 18 - frame * 2
        draw.line([(sx, sy), (sx + 3, sy), (sx, sy + 3), (sx + 3, sy + 3)], "#b49adf")
        if frame > 1:
            draw.line([(sx - 6, sy - 5), (sx - 2, sy - 5), (sx - 6, sy - 1), (sx - 2, sy - 1)], "#e3a1b6")
    if pose == "eat":
        bite = frame % 2
        draw.ellipse((35, 38, 46, 44), fill="#a88cce", outline=INK)
        draw.rectangle((38, 38, 44, 39), fill=CREAM)
        draw.rectangle((36, 34 + bite, 37, 35 + bite), fill="#dc8d60")
        if frame > 0:
            draw.point((42 + frame, 34 - frame), fill=CREAM)
    if pose == "greet":
        x, y = 31 + frame, 6 - frame
        shape([(x, y + 2), (x + 1, y), (x + 2, y + 1), (x + 3, y),
               (x + 5, y + 2), (x + 2, y + 5)], ROSE)
        if frame:
            draw.point((x - 3, y + 3), fill=LIGHT)
    if pose == "yawn":
        draw.ellipse((nose - 2, 29, nose + 3, 32 + frame), fill=EYE)
        draw.line((28, 25, 30, 25), fill=EYE)
        draw.point((14 - frame, 17 - frame), fill="#b49adf")
    if pose == "nudge":
        x = 33 + frame
        draw.ellipse((x, 38, x + 7, 44), fill="#92d7b4", outline=INK)
        draw.point((x + 2, 39), fill=LIGHT)
    if pose == "trick":
        if cat:
            lifted = Image.new("RGBA", (48, 48))
            lifted.alpha_composite(image, (0, -(1, 5, 2)[frame]))
            image = lifted
            draw = ImageDraw.Draw(image)
            draw.line((19 - frame, 42, 30 + frame, 42), fill="#b49adf")
        else:
            draw.line((4, 17 - frame, 9 + frame, 16), fill="#b49adf", width=1)
            draw.line((3, 13 + frame, 7, 12 + frame), fill=LIGHT, width=1)
            draw.rectangle((38, 33, 41, 34 + frame), fill=ROSE)
    return image


def branding():
    directory = ROOT / "assets/branding"
    image = Image.new("RGBA", (32, 32))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((1, 1, 30, 30), radius=8, fill="#252532", outline="#9c7bc8")
    draw.polygon([(7, 21), (10, 19), (12, 16), (16, 15), (20, 16),
                  (22, 19), (25, 21), (25, 24), (22, 26), (18, 25),
                  (14, 25), (10, 26), (7, 24)], fill="#b49adf")
    for x, y in ((7, 12), (12, 8), (19, 8), (24, 12)):
        draw.rectangle((x - 1, y - 1, x + 1, y + 2), fill="#e3a1b6")
        draw.rectangle((x, y - 2, x, y + 3), fill="#e3a1b6")
    image.resize((128, 128), Image.Resampling.NEAREST).save(directory / "pawpal.png")
    image.resize((256, 256), Image.Resampling.NEAREST).save(
        directory / "pawpal.ico", sizes=[(i, i) for i in (16, 24, 32, 48, 64, 128, 256)])


if __name__ == "__main__":
    for species in ("cat", "dog"):
        directory = ROOT / "assets/pets" / species
        directory.mkdir(parents=True, exist_ok=True)
        for pose, count in (("idle", 5), ("walk", 6), ("sleep", 4), ("eat", 3), ("greet", 3), ("yawn", 3), ("nudge", 3), ("trick", 3)):
            for frame in range(count):
                companion(species, pose, frame).save(directory / f"{pose}-{frame}.png")
    branding()
