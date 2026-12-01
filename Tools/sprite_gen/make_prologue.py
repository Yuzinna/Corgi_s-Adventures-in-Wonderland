"""
Generates the art of the exploration prologue (scene World/MainMenu/Menu_Prologue, progress.md 3-87).

The prologue is a short storybook in the same pixel density as the main menu (one art pixel = 4 canvas units on the
1920 x 1080 canvas, so a 16:9 screen shows the middle 480 x 270 px of a 640 x 270 layer):
  1. the corgi's room at night: the corgi asleep in its bed among its toys (the hub villagers and the lost villagers),
     a lamp and the moonlight from the window;
  2. the slime ball glows and the dream opens on the colourful Wonderland (the main menu layers, TitleMenu/title_*.png);
  3. rifts tear the sky and suck in the colour and the friends; 4. the grey world with one blue glint left.
Only the room and its small extras are drawn here; the world, the characters and the rifts reuse existing sprites.

Output (transparent PNGs unless noted) in <output_dir>:
  prologue_room.png          640x270  opaque room at night (wall, window with the moon, curtains, shelf, toy box,
                                      nightstand with the lit lamp, rug, the back of the dog bed, moonbeam, lamp light)
  prologue_room_front.png    640x270  the front rim of the dog bed (drawn over the sleeping corgi)
  corgi_sleep_0.png / _1     22x19    the in-game corgi asleep (RetroCorgiCrouch frame 0, eyes shut, feet tucked), breathing out / in
  prologue_z_0..2.png        4x4, 5x5, 6x6  "z" letters that float up from the sleeper
  prologue_glow.png          40x40    stepped blue halo behind the slime ball when it starts to glow
  prologue_band.png          4x64     vertical dark gradient under the narration (stretched)

Placement in the room (art pixels from the top-left of the 640 x 270 layer; x = left edge, y = bottom edge of the sprite):
  corgi (257, 205)  slime (300, 211)  bear (212, 209)  blanket (232, 202)  flashlight (376, 205)
  duck (482, 96, shelf)  crayon (456, 96, shelf)  robot (478, 164, toy box lid)  dino (424, 207)  yarn (176, 212)
  lamp centre (356, 141)

Usage:  python -B make_prologue.py <output_dir> [preview_png]
  Run from the repository root (the preview reads the character sprites from Assets/). Needs Pillow.
"""
import math
import os
import random
import sys

from PIL import Image

W, H = 640, 270
WALL_BOTTOM = 190
FLOOR_TOP = 198
LAMP = (356, 141)

BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def hexc(value, alpha=255):
    value = value.lstrip("#")
    return (int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16), alpha)


def ramp(*values):
    return [hexc(v) for v in values]


# --- palette: every lit material is a ramp from darkest (0) to lamp-lit (4) ---------------------------------------------------
WALL = ramp("15132A", "1F1B3B", "2C274F", "5B4361", "A06C67")
WALL_STRIPE = ramp("18152F", "241F45", "332C5C", "664C6C", "AE7A70")
WALL_DOT = ramp("1C1936", "29244B", "3A3366", "715676", "B98476")
BASEBOARD = ramp("1A1320", "271B2C", "3A2A3E", "6A4650", "A46A5C")
FLOOR = ramp("1C1312", "2B1D1A", "3E2A25", "6C4430", "B06E40")
WOOD = ramp("22160F", "372417", "543726", "87573A", "C27F4E")
FABRIC = ramp("1B1634", "2A2252", "40356E", "6A5392", "9F7CAE")
RUG = ramp("0F1C26", "1A3040", "284858", "4F6E66", "92A07A")
RUG_STRIPE = ramp("2A1C26", "46283A", "6A3A50", "9A5A5E", "D08A72")
CUSHION = ramp("2A0F18", "52202C", "843444", "BC5560", "F08C7E")
CUSHION_IN = ramp("1F0B12", "3E1822", "66283A", "9A4450", "D07068")
BRASS = ramp("2A2010", "4A3818", "7A5C2A", "B88A44", "F2C46B")
PAPER = ramp("3A3640", "5C5660", "8A8278", "C8BCA0", "F6EAC8")
BOOKS = [
    ramp("2A1014", "4A1C24", "7A2C38", "B04450", "E07A70"),
    ramp("101A2C", "1C2C4C", "2C4470", "4E6A90", "8AA0B0"),
    ramp("10241A", "1C3C2A", "2C5A3C", "4E8058", "8AB278"),
    ramp("2A2210", "4A3C18", "7A6428", "B09040", "E8C070"),
    ramp("1E1230", "341E50", "4C2E72", "745096", "A87CB0"),
]
OUTLINE = hexc("0E0A16")

SKY_PANE = [hexc("101A3C"), hexc("172656"), hexc("203470"), hexc("2C4686")]
MOON = hexc("FFF4CF")
MOON_SHADE = hexc("E3D3A0")
STAR = hexc("FFFFFF")
STAR_DIM = hexc("B8C8FF")
SHADE_TOP = hexc("FFEBB0")
SHADE_MID = hexc("F7CE76")
SHADE_LOW = hexc("D9A048")
SHADE_RIM = hexc("A86A30")
BULB = hexc("FFF8E0")
COOL = (96, 116, 186)

# sleeping corgi (the in-game RetroCorgi palette)
K = (0, 0, 0, 255)
O = (252, 133, 0, 255)
WH = (255, 255, 255, 255)
CLEAR = (0, 0, 0, 0)

Z_COLOR = hexc("E6ECFF")
Z_EDGE = hexc("7C88C8")
GLOW = [hexc("2AA8F4", 70), hexc("4FC0FF", 110), hexc("8AD8FF", 150)]
BAND = hexc("0A0916")


def dither(x, y, t):
    """True with probability t (0..1) in an ordered 4x4 pattern."""
    return BAYER4[y % 4][x % 4] < t * 16


def pick(ramp_colors, level, x, y):
    """Colour of a ramp at a fractional light level, dithered between the two neighbouring steps."""
    level = max(0.0, min(len(ramp_colors) - 1.0, level))
    k = int(level)
    if k >= len(ramp_colors) - 1:
        return ramp_colors[-1]
    return ramp_colors[k + 1] if dither(x, y, level - k) else ramp_colors[k]


def ell(x, y, cx, cy, rx, ry):
    return ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0


# --- the room -------------------------------------------------------------------------------------------------------------------
class Room:
    """Paint materials (ramp + shade offset) or self-lit colours per pixel, then resolve the light in one pass."""

    def __init__(self):
        self.mat = [[None] * W for _ in range(H)]
        self.lit = [[None] * W for _ in range(H)]

    def m(self, x, y, ramp_colors, shade=0.0):
        if 0 <= x < W and 0 <= y < H:
            self.mat[y][x] = (ramp_colors, shade)
            self.lit[y][x] = None

    def s(self, x, y, color):
        if 0 <= x < W and 0 <= y < H:
            self.lit[y][x] = color

    def rect(self, x0, y0, x1, y1, ramp_colors, shade=0.0):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.m(x, y, ramp_colors, shade)

    def light(self, x, y):
        level = 1.15
        # the lamp: a warm pool, flattened on the floor
        dx = x - LAMP[0]
        dy = (y - LAMP[1]) * (1.0 if y < FLOOR_TOP else 1.55)
        d = math.sqrt(dx * dx + dy * dy)
        level += (2.45 if y < FLOOR_TOP else 2.8) * max(0.0, 1.0 - d / 175.0) ** 1.55
        # a softer glow from the window
        wd = math.sqrt((x - 192) ** 2 + ((y - 90) * 1.3) ** 2)
        level += 0.55 * max(0.0, 1.0 - wd / 120.0)
        # vignette towards the corners
        v = ((x - 300) / 330.0) ** 2 + ((y - 150) / 200.0) ** 2
        level -= 1.25 * max(0.0, v - 0.28)
        return level

    def in_beam(self, x, y):
        """The moonbeam: a slanted shaft from the window down to the floor."""
        if y < 134:
            return False
        shift = (y - 134) * 0.62
        return 156 + shift <= x <= 228 + shift

    def beam_shadow(self, x, y):
        """Shadow of the window cross inside the beam."""
        shift = (y - 134) * 0.62
        on_mullion = abs(x - (192 + shift)) <= 1
        on_bar = 230 <= y <= 232
        return on_mullion or on_bar

    def render(self):
        img = Image.new("RGBA", (W, H), (0, 0, 0, 255))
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
                color = pick(ramp_colors, level, x, y)
                if self.in_beam(x, y) and not self.beam_shadow(x, y) and y >= 136:
                    strength = 0.42 if y >= FLOOR_TOP else 0.3
                    if dither(x, y, 0.62):
                        color = tuple(int(color[i] * (1 - strength) + COOL[i] * strength) for i in range(3)) + (255,)
                img.putpixel((x, y), color)
        return img


def paint_wall(room):
    for y in range(0, WALL_BOTTOM):
        for x in range(W):
            shade = -0.35 * (1.0 - y / float(WALL_BOTTOM))
            if x % 28 in (0, 1, 2):
                room.m(x, y, WALL_STRIPE, shade)
            elif (x % 28 == 14 and y % 14 == 7) or (x % 28 in (13, 15) and y % 14 in (6, 8)):
                room.m(x, y, WALL_DOT, shade)
            else:
                room.m(x, y, WALL, shade)
    for y in range(WALL_BOTTOM, FLOOR_TOP):
        for x in range(W):
            room.m(x, y, BASEBOARD, 0.35 if y == WALL_BOTTOM else (-0.4 if y == FLOOR_TOP - 1 else 0.0))


def paint_floor(room, rng):
    seams = {}
    for row in range(12):
        seams[row] = rng.randrange(0, 60)
    for y in range(FLOOR_TOP, H):
        row = (y - FLOOR_TOP) // 7
        within = (y - FLOOR_TOP) % 7
        for x in range(W):
            shade = 0.0
            if within == 6:
                shade = -1.0
            elif within == 0:
                shade = 0.3
            if (x + seams.get(row, 0)) % 60 == 0 and within != 6:
                shade = -1.0
            shade -= 0.25 * (y - FLOOR_TOP) / float(H - FLOOR_TOP)
            room.m(x, y, FLOOR, shade)


def paint_window(room, rng):
    # frame
    for y in range(40, 131):
        for x in range(150, 235):
            room.m(x, y, WOOD, 0.25 if (x == 150 or y == 40) else (-0.5 if (x == 234 or y == 130) else 0.0))
    # panes: the night sky
    for y in range(45, 126):
        for x in range(155, 230):
            if 191 <= x <= 193 or 84 <= y <= 86:
                room.m(x, y, WOOD, 0.4 if (x == 191 or y == 84) else -0.3)
                continue
            t = (y - 45) / 80.0 * (len(SKY_PANE) - 1)
            k = min(len(SKY_PANE) - 2, int(t))
            room.s(x, y, SKY_PANE[k + 1] if dither(x, y, t - k) else SKY_PANE[k])
    # the moon (a crescent) and stars
    for y in range(50, 76):
        for x in range(200, 228):
            if ell(x + 0.5, y + 0.5, 214, 62, 8.5, 8.5) and not ell(x + 0.5, y + 0.5, 209.5, 58.5, 7.8, 7.8):
                edge = not ell(x + 0.5, y + 0.5, 214, 62, 7.3, 7.3)
                room.s(x, y, MOON_SHADE if edge else MOON)
    for _ in range(26):
        x, y = rng.randrange(157, 228), rng.randrange(47, 124)
        if 190 <= x <= 194 or 83 <= y <= 87 or (200 <= x <= 226 and 50 <= y <= 74):
            continue
        room.s(x, y, STAR if rng.random() < 0.4 else STAR_DIM)
    for (x, y) in ((168, 58), (176, 102)):
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            room.s(x + dx, y + dy, STAR)
    # sill
    room.rect(144, 131, 240, 135, WOOD, 0.3)
    room.rect(146, 136, 238, 136, WOOD, -0.8)


def paint_curtains(room):
    # rod with two knobs
    room.rect(126, 30, 258, 32, WOOD, -0.2)
    for cx in (124, 260):
        for y in range(28, 35):
            for x in range(cx - 3, cx + 4):
                if ell(x + 0.5, y + 0.5, cx + 0.5, 31.5, 3.2, 3.2):
                    room.m(x, y, BRASS, 0.2 if y < 31 else -0.4)
    for side in (-1, 1):
        for y in range(33, 152):
            t = (y - 33) / 118.0
            tie = 0.62
            # gathered at the tie, flaring above and below
            if t < tie:
                width = 26 - 13 * math.sin(t / tie * math.pi / 2)
            else:
                width = 13 + 12 * ((t - tie) / (1 - tie)) ** 0.8
            if side < 0:
                x0, x1 = 130, int(130 + width)
            else:
                x0, x1 = int(254 - width), 254
            for x in range(x0, x1 + 1):
                fold = math.sin((x - x0) / max(1.0, (x1 - x0)) * math.pi * 3)
                shade = 0.55 * fold - 0.2
                if x in (x0, x1):
                    shade -= 0.6
                room.m(x, y, FABRIC, shade)
            ty = int(33 + tie * 118)
        # the tie
        for y in range(ty - 1, ty + 2):
            if side < 0:
                room.rect(130, y, 144, y, BRASS, 0.0 if y == ty else -0.5)
            else:
                room.rect(240, y, 254, y, BRASS, 0.0 if y == ty else -0.5)


STICKER = hexc("C9F2B4")
STICKER_DIM = hexc("7FA88A")


def paint_stickers(room):
    """Glow-in-the-dark star stickers on the upper wall (self-lit, faint)."""
    for (cx, cy, big) in ((112, 18, True), (176, 10, False), (262, 22, True), (334, 12, False), (392, 30, True),
                          (448, 14, False), (530, 26, True), (582, 12, False), (300, 46, False), (60, 40, False)):
        room.s(cx, cy, STICKER)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            room.s(cx + dx, cy + dy, STICKER if big else STICKER_DIM)
        if big:
            for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
                room.s(cx + dx, cy + dy, STICKER_DIM)


def paint_picture(room):
    """A framed crayon drawing: the corgi, a blue ball and the sun."""
    room.rect(296, 70, 330, 98, WOOD, 0.2)
    room.rect(299, 73, 327, 95, PAPER, 0.0)
    for x in range(299, 328):
        room.m(x, 89 + (1 if x % 7 < 3 else 0), BOOKS[2], 0.6)  # green hill line
    for y in range(76, 82):
        for x in range(302, 308):
            if ell(x + 0.5, y + 0.5, 305, 79, 3, 3):
                room.m(x, y, BOOKS[3], 1.2)  # sun
    for y in range(82, 89):
        for x in range(309, 320):
            if ell(x + 0.5, y + 0.5, 314.5, 85.5, 5.5, 3.2):
                room.m(x, y, CUSHION, 1.6)  # the corgi (an orange-ish blob)
    room.m(318, 81, CUSHION, 1.6)
    room.m(311, 81, CUSHION, 1.6)
    for y in range(85, 89):
        for x in range(321, 326):
            if ell(x + 0.5, y + 0.5, 323.5, 87, 2.2, 2.0):
                room.m(x, y, BOOKS[1], 1.4)  # the blue ball


def paint_shelf(room, rng):
    room.rect(408, 96, 518, 99, WOOD, 0.2)
    room.rect(408, 100, 518, 100, WOOD, -1.0)
    for bx in (416, 508):
        for k in range(7):
            room.rect(bx - 1, 101 + k, bx - 1 + max(1, 6 - k), 101 + k, WOOD, -0.3)
    x = 411
    for i, (wd, ht) in enumerate(((6, 20), (5, 17), (7, 22), (5, 18), (6, 15), (5, 19))):
        books = BOOKS[i % len(BOOKS)]
        for yy in range(96 - ht, 96):
            for xx in range(x, x + wd):
                shade = 0.0
                if xx == x:
                    shade = 0.35
                elif xx == x + wd - 1:
                    shade = -0.6
                if yy in (96 - ht + 3, 96 - 4):
                    shade += 0.5
                room.m(xx, yy, books, shade)
        x += wd + (1 if i % 2 else 0)
    # one leaning book
    lean = BOOKS[4]
    for k in range(18):
        for w in range(5):
            room.m(x + 2 + k // 4 + w, 95 - k, lean, 0.35 if w == 0 else (-0.6 if w == 4 else 0.0))


def paint_toybox(room):
    x0, x1, top, bottom = 448, 528, 164, 205
    for y in range(top, bottom + 1):
        for x in range(x0, x1 + 1):
            shade = 0.0
            if y <= top + 3:
                shade = 0.6 if y == top else 0.25
            elif (x - x0) % 16 == 0:
                shade = -0.8
            elif y >= bottom - 2:
                shade = -0.6
            if x in (x0, x1):
                shade -= 0.5
            room.m(x, y, WOOD, shade)
    # a painted star on the front
    cx, cy = 488, 186
    for y in range(cy - 5, cy + 6):
        for x in range(cx - 5, cx + 6):
            dx, dy = abs(x - cx), abs(y - cy)
            if dx + dy <= 5 and (dx <= 1 or dy <= 1 or dx + dy <= 3):
                room.m(x, y, BOOKS[3], 0.8)


def paint_nightstand(room):
    room.rect(338, 166, 374, 170, WOOD, 0.4)
    room.rect(340, 171, 372, 196, WOOD, -0.1)
    room.rect(342, 178, 370, 178, WOOD, -0.9)
    room.rect(354, 174, 358, 175, BRASS, 0.5)
    for x in (341, 371):
        room.rect(x, 197, x, 203, WOOD, -0.5)
    # lamp base
    for y in range(152, 166):
        half = 3 + (1 if y > 160 else 0) + (2 if y > 163 else 0)
        for x in range(356 - half, 356 + half + 1):
            shade = 0.6 if x < 356 else -0.2
            room.m(x, y, BRASS, shade)
    # the shade (self-lit) and the bulb glow under it
    for y in range(128, 152):
        t = (y - 128) / 23.0
        half = int(8 + 7 * t)
        for x in range(356 - half, 356 + half + 1):
            if y == 151 or abs(x - 356) == half:
                room.s(x, y, SHADE_RIM)
            elif y < 134:
                room.s(x, y, SHADE_TOP)
            elif y < 145:
                room.s(x, y, SHADE_MID if not dither(x, y, (y - 134) / 11.0 * 0.5) else SHADE_LOW)
            else:
                room.s(x, y, SHADE_LOW)
    for x in range(351, 362):
        room.s(x, 152, BULB)


def paint_rug(room):
    cx, cy, rx, ry = 268, 214, 104, 13
    for y in range(cy - ry - 1, cy + ry + 2):
        for x in range(cx - rx - 1, cx + rx + 2):
            if not ell(x + 0.5, y + 0.5, cx, cy, rx, ry):
                continue
            r = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
            if 0.55 < r < 0.68 or 0.18 < r < 0.26:
                room.m(x, y, RUG_STRIPE, 0.1)
            else:
                room.m(x, y, RUG, -0.2 if r > 0.9 else 0.1)
    for y in range(cy - 3, cy + 4, 2):
        room.m(cx - rx - 2, y, RUG_STRIPE, 0.2)
        room.m(cx + rx + 2, y, RUG_STRIPE, 0.2)


CUSHION_C = (268, 199)
CUSHION_OUT = (42, 12)
CUSHION_INNER = (31, 7)


def cushion_parts(x, y):
    px, py = x + 0.5, y + 0.5
    cx, cy = CUSHION_C
    outer = ell(px, py, cx, cy, *CUSHION_OUT)
    inner = ell(px, py, cx, cy - 2, *CUSHION_INNER)
    return outer, inner


def paint_cushion_back(room):
    cx, cy = CUSHION_C
    for y in range(cy - CUSHION_OUT[1] - 1, cy + CUSHION_OUT[1] + 2):
        for x in range(cx - CUSHION_OUT[0] - 1, cx + CUSHION_OUT[0] + 2):
            outer, inner = cushion_parts(x, y)
            if not outer:
                continue
            if inner:
                room.m(x, y, CUSHION_IN, -0.3 + 0.5 * (y - (cy - 9)) / 12.0)
            elif y <= cy - 2:
                rim_top = not cushion_parts(x, y - 1)[0]
                room.m(x, y, CUSHION, 0.7 if rim_top else 0.1)
    # a soft shadow on the rug under the bed
    for x in range(cx - CUSHION_OUT[0] + 2, cx + CUSHION_OUT[0] - 1):
        y = cy + CUSHION_OUT[1] + 1
        room.m(x, y, RUG, -1.2)


def make_room_front(room_img_light):
    """The front half of the bed rim, lit like the room."""
    img = Image.new("RGBA", (W, H), CLEAR)
    helper = Room()
    cx, cy = CUSHION_C
    for y in range(cy - 2, cy + CUSHION_OUT[1] + 2):
        for x in range(cx - CUSHION_OUT[0] - 1, cx + CUSHION_OUT[0] + 2):
            outer, inner = cushion_parts(x, y)
            if not outer or inner:
                continue
            bottom_edge = not cushion_parts(x, y + 1)[0]
            shade = -0.5 if bottom_edge else (0.2 - 0.06 * (y - cy))
            if y == cy - 2 or (cushion_parts(x, y - 1)[1] and not inner):
                shade = 0.6
            level = helper.light(x, y) + shade
            img.putpixel((x, y), pick(CUSHION, level, x, y))
    return img


def make_room():
    rng = random.Random(87)
    room = Room()
    paint_wall(room)
    paint_floor(room, rng)
    paint_window(room, rng)
    paint_curtains(room)
    paint_stickers(room)
    paint_picture(room)
    paint_shelf(room, rng)
    paint_toybox(room)
    paint_rug(room)
    paint_nightstand(room)
    paint_cushion_back(room)
    return room.render(), make_room_front(None)


# --- the sleeping corgi ---------------------------------------------------------------------------------------------------------
CROUCH_SHEET = "Assets/ThirdParty/Corgi/Retro/Retro/Sprites/RetroCorgi/RetroCorgiCrouch.png"
CW, CH = 22, 19


def make_corgi_sleep(breath):
    """The in-game corgi crouching (RetroCorgiCrouch frame 0), eyes shut and feet tucked in, so it lies in the bed.

    breath 1 adds one row to the belly: the body swells and the head rises by one pixel (bottom-aligned).
    """
    sheet = Image.open(CROUCH_SHEET).convert("RGBA")
    frame = sheet.crop((0, 0, 24, 24))
    px = frame.load()
    # close both eyes: keep the lower row of each 2 x 2 eye as a lash line, paint the upper row with the face around it
    px[7, 14] = O
    px[8, 14] = O
    px[11, 13] = WH
    px[12, 13] = O
    # tuck the feet in: drop the two foot rows and close the outline under the belly
    for y in (22, 23):
        for x in range(24):
            px[x, y] = CLEAR
    px[5, 21] = K
    px[6, 21] = K
    body = frame.crop((1, 4, 23, 22))  # 22 x 18: ears to the bottom outline
    if breath:
        rows = [body.crop((0, y, body.width, y + 1)) for y in range(body.height)]
        rows.insert(15, rows[15])  # swell the belly (crop row 15 = sheet row 19)
        swollen = Image.new("RGBA", (body.width, body.height + 1), CLEAR)
        for y, row in enumerate(rows):
            swollen.paste(row, (0, y))
        body = swollen
    img = Image.new("RGBA", (CW, CH), CLEAR)
    img.paste(body, (0, CH - body.height))
    return img


# --- small extras ---------------------------------------------------------------------------------------------------------------
def make_z(size):
    img = Image.new("RGBA", (size, size), CLEAR)
    for x in range(size):
        img.putpixel((x, 0), Z_COLOR)
        img.putpixel((x, size - 1), Z_COLOR)
    for k in range(1, size - 1):
        img.putpixel((size - 1 - k, k), Z_COLOR)
    if size >= 5:
        img.putpixel((size - 1, size - 1), Z_EDGE)
        img.putpixel((0, 0), Z_EDGE)
    return img


def make_glow():
    size = 40
    img = Image.new("RGBA", (size, size), CLEAR)
    c = size / 2.0
    for y in range(size):
        for x in range(size):
            d = math.sqrt((x + 0.5 - c) ** 2 + (y + 0.5 - c) ** 2)
            if d < 9:
                img.putpixel((x, y), GLOW[2])
            elif d < 14:
                img.putpixel((x, y), GLOW[1])
            elif d < 19.5 and dither(x, y, 1.0 - (d - 14) / 6.0):
                img.putpixel((x, y), GLOW[0])
    return img


def make_band():
    img = Image.new("RGBA", (4, 64), CLEAR)
    for y in range(64):
        a = int(225 * min(1.0, (y / 63.0) ** 0.8 * 1.15))
        for x in range(4):
            img.putpixel((x, y), BAND[:3] + (a,))
    return img


# --- preview --------------------------------------------------------------------------------------------------------------------
PLACEMENT = {
    "bear": ("Assets/02_Resources/Sprites/Props/HubProps/bear.png", 212, 209),
    "blanket": ("Assets/02_Resources/Sprites/Props/HubProps/blanket.png", 232, 202),
    "flashlight": ("Assets/02_Resources/Sprites/Props/HubProps/flashlight.png", 376, 205),
    "slime": ("Assets/02_Resources/Sprites/Companion/Slime/slime_idle_0.png", 300, 211),
    "duck": ("Assets/02_Resources/Sprites/Characters/Villagers/villager_duck_0.png", 482, 96),
    "crayon": ("Assets/02_Resources/Sprites/Characters/Villagers/villager_crayon_0.png", 456, 96),
    "robot": ("Assets/02_Resources/Sprites/Characters/Villagers/villager_robot_0.png", 478, 164),
    "dino": ("Assets/02_Resources/Sprites/Characters/Villagers/villager_dino_0.png", 424, 207),
    "yarn": ("Assets/02_Resources/Sprites/Characters/Villagers/villager_yarn_0.png", 176, 212),
}


def tint_for(x, y):
    """How bright a character sprite looks at (x, y) in the room (same falloff as the lamp light)."""
    dx, dy = x - LAMP[0], (y - LAMP[1]) * 1.55
    d = math.sqrt(dx * dx + dy * dy)
    lamp = max(0.0, 1.0 - d / 175.0) ** 1.55
    return 0.42 + 0.58 * lamp


def preview(room, front, corgi, path):
    img = room.copy()
    for name, (sprite, x, bottom) in PLACEMENT.items():
        if not os.path.exists(sprite):
            continue
        s = Image.open(sprite).convert("RGBA")
        k = tint_for(x + s.width / 2, bottom - s.height / 2)
        warm = (min(1.0, k * 1.08), k * 0.95, k * 0.86)
        px = s.load()
        for yy in range(s.height):
            for xx in range(s.width):
                r, g, b, a = px[xx, yy]
                px[xx, yy] = (int(r * warm[0]), int(g * warm[1]), int(b * warm[2]), a)
        img.alpha_composite(s, (x, bottom - s.height))
    c = corgi.copy()
    k = tint_for(268, 195)
    cp = c.load()
    for yy in range(c.height):
        for xx in range(c.width):
            r, g, b, a = cp[xx, yy]
            cp[xx, yy] = (int(r * min(1, k * 1.08)), int(g * k * 0.95), int(b * k * 0.86), a)
    img.alpha_composite(c, (257, 205 - c.height))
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
    room.save(os.path.join(out, "prologue_room.png"))
    front.save(os.path.join(out, "prologue_room_front.png"))
    corgi = [make_corgi_sleep(0), make_corgi_sleep(1)]
    for i, frame in enumerate(corgi):
        frame.save(os.path.join(out, "corgi_sleep_%d.png" % i))
    for i, size in enumerate((4, 5, 6)):
        make_z(size).save(os.path.join(out, "prologue_z_%d.png" % i))
    make_glow().save(os.path.join(out, "prologue_glow.png"))
    make_band().save(os.path.join(out, "prologue_band.png"))
    print("wrote prologue art to", out)
    if len(sys.argv) > 2:
        preview(room, front, corgi[0], sys.argv[2])
        print("preview", sys.argv[2])


if __name__ == "__main__":
    main()
