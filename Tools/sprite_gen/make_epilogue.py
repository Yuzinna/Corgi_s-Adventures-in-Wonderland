"""
Generates the art of the exploration epilogue (scene World/MainMenu/Menu_Epilogue, progress.md 3-95).

The epilogue mirrors the prologue (make_prologue.py): the corgi wakes up in the same room the next morning, among the same
toys. So the room is painted by the prologue's own painters (same layout, pixel for pixel) and only re-lit:
  - every night material ramp is swapped for a daylight ramp (DAY_RAMPS, same five steps, darkest first);
  - the lamp is off, the moon and stars give way to a morning sky with the sun, the glow stickers are just pale paper;
  - the cool moonbeam becomes a warm sunbeam along the same slant.
The dream world, the characters and the rifts reuse existing sprites (TitleMenu/title_*.png, villagers, the slime).

Output (transparent PNGs unless noted) in <output_dir>:
  epilogue_room.png          640x270  opaque room in the morning
  epilogue_room_front.png    640x270  the front rim of the dog bed in the morning light (drawn over the corgi)
  corgi_wake_0.png           22x19    the in-game corgi lying in the bed with its eyes open (RetroCorgiCrouch frame 0,
                                      feet tucked like corgi_sleep_*, which stays the "eyes shut" frame)

Placement is the prologue's (see make_prologue.py): corgi (257, 205), slime (300, 211), toys at the same spots.
Characters are tinted with tint_for_day (EpilogueSetup.MorningTint uses the same formula).

Usage:  python -B make_epilogue.py <output_dir> [preview_png]
  Run from the repository root (reads the RetroCorgi sheet and, for the preview, the character sprites). Needs Pillow.
"""
import math
import os
import random
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_prologue as P  # noqa: E402

W, H = P.W, P.H
hexc, ramp, dither, pick, ell = P.hexc, P.ramp, P.dither, P.pick, P.ell

# --- daylight ramps (darkest 0 .. sunlit 4), one per night ramp ---------------------------------------------------------------
DAY_RAMPS = {
    id(P.WALL): ramp("443F6C", "5E5990", "807BB2", "A6A2CE", "BDB9DD"),
    id(P.WALL_STRIPE): ramp("3E3966", "56518A", "7672A8", "9A96C6", "B0ACD6"),
    id(P.WALL_DOT): ramp("4E4A80", "6C68A2", "908CC4", "B8B4DE", "D2CEEC"),
    id(P.BASEBOARD): ramp("463A50", "62546C", "807090", "A496B0", "CCC0D4"),
    id(P.FLOOR): ramp("4A3022", "6C4832", "906242", "B68258", "DCA874"),
    id(P.WOOD): ramp("4C3220", "6E4C32", "926A44", "B88C5C", "DEB27E"),
    id(P.FABRIC): ramp("463A7A", "5E4E9E", "7A68BC", "9C88D2", "C2AEE6"),
    id(P.RUG): ramp("254654", "35606C", "4C7C7E", "6E9C8E", "9CC0A6"),
    id(P.RUG_STRIPE): ramp("6C3A52", "8E4C62", "B26274", "D08484", "EAAC9E"),
    id(P.CUSHION): ramp("6E2636", "943646", "BA4E5A", "DA7072", "F49A8E"),
    id(P.CUSHION_IN): ramp("5C1E2E", "7E2E3C", "A0424E", "C05E64", "DE847E"),
    id(P.BRASS): ramp("6C5222", "926E2E", "B88E3E", "DAB05C", "F6D684"),
    id(P.PAPER): ramp("8C8478", "AAA092", "C8BEA8", "E4DAC2", "FAF2DC"),
    id(P.BOOKS[0]): ramp("6A2A34", "8E3844", "B44C58", "D46A70", "F09290"),
    id(P.BOOKS[1]): ramp("2A3E64", "3A5684", "50709E", "7090B8", "9CB6D2"),
    id(P.BOOKS[2]): ramp("2A5038", "3A6C4A", "528A5E", "74AA7A", "A0CCA0"),
    id(P.BOOKS[3]): ramp("6E5A26", "927A34", "B49C48", "D4BE66", "F0DC90"),
    id(P.BOOKS[4]): ramp("4A3070", "62428E", "7C5AAA", "9C7CC4", "C0A4DC"),
}
LAMP_SHADE = ramp("8C7044", "B08E58", "D2AE72", "EACC90", "FAE6B8")
BULB_OFF = ramp("8A8478", "A8A296", "C6C0B2", "DEDACE", "F2EEE4")

SKY = [hexc("7FB6EA"), hexc("9CCBF0"), hexc("BFDDF2"), hexc("E2EBEC"), hexc("FCE3BE")]
SUN = hexc("FFF8DE")
SUN_RIM = hexc("FFE6A6")
CLOUD = hexc("FFFFFF")
CLOUD_SHADE = hexc("E4ECF6")
STICKER_PAPER = hexc("E9EDD6")
STICKER_PAPER_DIM = hexc("D2D8C2")
SUNLIGHT = (255, 236, 194)
WINDOW = (192, 90)


class DayRoom(P.Room):
    """The prologue's room painted with daylight ramps and lit by the morning sun instead of the lamp and the moon."""

    def m(self, x, y, ramp_colors, shade=0.0):
        super().m(x, y, DAY_RAMPS.get(id(ramp_colors), ramp_colors), shade)

    def light(self, x, y):
        level = 2.2
        # the window: a broad soft brightness around it
        wd = math.sqrt((x - WINDOW[0]) ** 2 + ((y - WINDOW[1]) * 1.2) ** 2)
        level += 0.85 * max(0.0, 1.0 - wd / 230.0)
        # the far corners stay a little dim
        v = ((x - 300) / 330.0) ** 2 + ((y - 150) / 200.0) ** 2
        level -= 0.7 * max(0.0, v - 0.38)
        return level

    def render(self, transparent=False):
        img = Image.new("RGBA", (W, H), (0, 0, 0, 0) if transparent else (0, 0, 0, 255))
        for y in range(H):
            for x in range(W):
                if self.lit[y][x] is not None:
                    img.putpixel((x, y), self.lit[y][x])
                    continue
                cell = self.mat[y][x]
                if cell is None:
                    continue
                ramp_colors, shade = cell
                level = self.light(x, y) + shade
                sunlit = self.in_beam(x, y) and not self.beam_shadow(x, y) and y >= 136
                if sunlit:
                    level += 0.45
                color = pick(ramp_colors, level, x, y)
                if sunlit:
                    strength = 0.34 if y >= P.FLOOR_TOP else 0.22
                    if dither(x, y, 0.7):
                        color = tuple(int(color[i] * (1 - strength) + SUNLIGHT[i] * strength) for i in range(3)) + (255,)
                img.putpixel((x, y), color)
        return img


def paint_window_day(room, rng):
    for y in range(40, 131):
        for x in range(150, 235):
            room.m(x, y, P.WOOD, 0.25 if (x == 150 or y == 40) else (-0.5 if (x == 234 or y == 130) else 0.0))
    for y in range(45, 126):
        for x in range(155, 230):
            if 191 <= x <= 193 or 84 <= y <= 86:
                room.m(x, y, P.WOOD, 0.4 if (x == 191 or y == 84) else -0.3)
                continue
            t = (y - 45) / 80.0 * (len(SKY) - 1)
            k = min(len(SKY) - 2, int(t))
            room.s(x, y, SKY[k + 1] if dither(x, y, t - k) else SKY[k])
    # the morning sun, low in the left pane, with a soft stepped rim
    for y in range(96, 124):
        for x in range(158, 190):
            d = math.sqrt((x + 0.5 - 172) ** 2 + (y + 0.5 - 110) ** 2)
            if d <= 6.2:
                room.s(x, y, SUN)
            elif d <= 8.2:
                room.s(x, y, SUN_RIM)
            elif d <= 11.5 and dither(x, y, 0.45 * (1.0 - (d - 8.2) / 3.3)):
                room.s(x, y, SUN_RIM)
    # two small clouds in the upper panes
    for (cx, cy, rx) in ((168, 58, 7), (212, 66, 9)):
        for y in range(cy - 4, cy + 4):
            for x in range(cx - rx - 3, cx + rx + 4):
                if 190 <= x <= 194 or 83 <= y <= 87:
                    continue
                body = ell(x + 0.5, y + 0.5, cx, cy, rx, 2.6) or ell(x + 0.5, y + 0.5, cx - rx * 0.35, cy - 1.8, rx * 0.5, 2.4)
                if body:
                    room.s(x, y, CLOUD_SHADE if y >= cy + 1 else CLOUD)
    room.rect(144, 131, 240, 135, P.WOOD, 0.3)
    room.rect(146, 136, 238, 136, P.WOOD, -0.8)


def paint_stickers_day(room):
    """The glow stars are only pale paper stickers in the daylight."""
    for (cx, cy, big) in ((112, 18, True), (176, 10, False), (262, 22, True), (334, 12, False), (392, 30, True),
                          (448, 14, False), (530, 26, True), (582, 12, False), (300, 46, False), (60, 40, False)):
        room.s(cx, cy, STICKER_PAPER)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            room.s(cx + dx, cy + dy, STICKER_PAPER if big else STICKER_PAPER_DIM)
        if big:
            for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
                room.s(cx + dx, cy + dy, STICKER_PAPER_DIM)


def paint_nightstand_day(room):
    """The prologue's nightstand with the lamp switched off (the shade is cloth, not light)."""
    room.rect(338, 166, 374, 170, P.WOOD, 0.4)
    room.rect(340, 171, 372, 196, P.WOOD, -0.1)
    room.rect(342, 178, 370, 178, P.WOOD, -0.9)
    room.rect(354, 174, 358, 175, P.BRASS, 0.5)
    for x in (341, 371):
        room.rect(x, 197, x, 203, P.WOOD, -0.5)
    for y in range(152, 166):
        half = 3 + (1 if y > 160 else 0) + (2 if y > 163 else 0)
        for x in range(356 - half, 356 + half + 1):
            room.m(x, y, P.BRASS, 0.6 if x < 356 else -0.2)
    for y in range(128, 152):
        t = (y - 128) / 23.0
        half = int(8 + 7 * t)
        for x in range(356 - half, 356 + half + 1):
            if y == 151 or abs(x - 356) == half:
                shade = -0.9
            else:
                # lit from the window on the left, folds every few pixels
                shade = 0.5 - 0.9 * (x - (356 - half)) / max(1.0, 2.0 * half) - (0.35 if (x - 356) % 5 == 0 else 0.0)
            room.m(x, y, LAMP_SHADE, shade)
    for x in range(351, 362):
        room.m(x, 152, BULB_OFF, -0.6)


def make_room_front_day():
    """The front half of the bed rim (same shapes and shades as make_prologue.make_room_front), in the morning light."""
    helper = DayRoom()
    cx, cy = P.CUSHION_C
    for y in range(cy - 2, cy + P.CUSHION_OUT[1] + 2):
        for x in range(cx - P.CUSHION_OUT[0] - 1, cx + P.CUSHION_OUT[0] + 2):
            outer, inner = P.cushion_parts(x, y)
            if not outer or inner:
                continue
            bottom_edge = not P.cushion_parts(x, y + 1)[0]
            shade = -0.5 if bottom_edge else (0.2 - 0.06 * (y - cy))
            if y == cy - 2 or (P.cushion_parts(x, y - 1)[1] and not inner):
                shade = 0.6
            helper.m(x, y, P.CUSHION, shade)
    return helper.render(transparent=True)


def make_room():
    rng = random.Random(87)
    room = DayRoom()
    P.paint_wall(room)
    P.paint_floor(room, rng)
    paint_window_day(room, rng)
    P.paint_curtains(room)
    paint_stickers_day(room)
    P.paint_picture(room)
    P.paint_shelf(room, rng)
    P.paint_toybox(room)
    P.paint_rug(room)
    paint_nightstand_day(room)
    P.paint_cushion_back(room)
    return room.render(), make_room_front_day()


# --- the waking corgi -----------------------------------------------------------------------------------------------------------
def make_corgi_wake():
    """RetroCorgiCrouch frame 0 with the feet tucked in like corgi_sleep_*, but the eyes left open."""
    sheet = Image.open(P.CROUCH_SHEET).convert("RGBA")
    frame = sheet.crop((0, 0, 24, 24))
    px = frame.load()
    for y in (22, 23):
        for x in range(24):
            px[x, y] = P.CLEAR
    px[5, 21] = P.K
    px[6, 21] = P.K
    body = frame.crop((1, 4, 23, 22))
    img = Image.new("RGBA", (P.CW, P.CH), P.CLEAR)
    img.paste(body, (0, P.CH - body.height))
    return img


def tint_for_day(x, y):
    """How bright a character sprite looks at (x, y) in the morning room (EpilogueSetup.MorningTint)."""
    d = math.sqrt((x - WINDOW[0]) ** 2 + ((y - WINDOW[1]) * 1.2) ** 2)
    return 0.84 + 0.16 * max(0.0, 1.0 - d / 230.0)


def preview(room, front, corgi, path):
    img = room.copy()
    for name, (sprite, x, bottom) in P.PLACEMENT.items():
        if not os.path.exists(sprite):
            continue
        s = Image.open(sprite).convert("RGBA")
        k = tint_for_day(x + s.width / 2, bottom - s.height / 2)
        px = s.load()
        for yy in range(s.height):
            for xx in range(s.width):
                r, g, b, a = px[xx, yy]
                px[xx, yy] = (int(r * min(1.0, k * 1.02)), int(g * k * 0.99), int(b * k * 0.95), a)
        img.alpha_composite(s, (x, bottom - s.height))
    img.alpha_composite(corgi, (257, 205 - corgi.height))
    img.alpha_composite(front, (0, 0))
    crop = img.crop((80, 0, 560, 270))
    crop.resize((crop.width * 3, crop.height * 3), Image.NEAREST).save(path)


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    room, front = make_room()
    room.save(os.path.join(out, "epilogue_room.png"))
    front.save(os.path.join(out, "epilogue_room_front.png"))
    corgi = make_corgi_wake()
    corgi.save(os.path.join(out, "corgi_wake_0.png"))
    print("wrote epilogue art to", out)
    if len(sys.argv) > 2:
        preview(room, front, corgi, sys.argv[2])
        print("preview", sys.argv[2])


if __name__ == "__main__":
    main()
