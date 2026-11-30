"""
Generates the pixel art for the props that react to the Color Bloom.
Pure Python (no Pillow). 16 px per unit, hard pixels, dark outline like the other props.

Output (transparent PNGs) in <output_dir>:
  crystal_off.png / crystal_on.png       16x16  colour crystal (grey -> lit), sits on a small pedestal
  gate_color.png                         16x48  stone gate (1 x 3 units) with a teal socket
  mover_color.png                        48x16  stone moving platform (3 x 1 units) with a teal rune
  bounce_pad_idle.png / bounce_pad_squash.png  16x16  flower bounce pad
  lamp_off.png / lamp_on.png             16x16  lantern
  color_platform.png                     48x16  mossy earth platform (3 x 1 units)
  color_platform_cave.png                48x16  cave version: blue-grey rock slab with teal ore and drips (same top/body rows)
  gray_wall.png                          16x48  cracked grey stone wall (1 x 3 units)

Usage:  python make_color_props.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet of all sprites; keep it outside Assets/.
"""
import os
import struct
import sys
import zlib

CLEAR = (0, 0, 0, 0)
OUTLINE = (0x1B, 0x1B, 0x3A, 255)

# stone greys (shared by crystal_off, gate, mover, wall, lamp frame)
STONE_LIGHT = (0xC9, 0xC9, 0xD6, 255)
STONE_MID = (0x9A, 0x9A, 0xAE, 255)
STONE_DARK = (0x6B, 0x6B, 0x80, 255)
STONE_DEEP = (0x4A, 0x4A, 0x5E, 255)

# the colour of the bloom (teal), also used on the gate socket and the mover rune so players link them
TEAL_LIGHT = (0xC8, 0xFF, 0xF4, 255)
TEAL_MID = (0x4F, 0xE3, 0xC1, 255)
TEAL_DARK = (0x1F, 0xA5, 0x8E, 255)
TEAL_DIM = (0x2A, 0x7F, 0x73, 255)

GREEN_LIGHT = (0x8C, 0xE0, 0x8F, 255)
GREEN_MID = (0x4F, 0xBF, 0x5A, 255)
GREEN_DARK = (0x2F, 0x86, 0x45, 255)
EARTH_MID = (0x8A, 0x5A, 0x3C, 255)
EARTH_DARK = (0x5E, 0x3A, 0x28, 255)
PINK_LIGHT = (0xFF, 0xB3, 0xD9, 255)
PINK_MID = (0xF2, 0x77, 0xB5, 255)
PINK_DARK = (0xC7, 0x4A, 0x8C, 255)
WARM_LIGHT = (0xFF, 0xFF, 0xE0, 255)
WARM_MID = (0xFF, 0xE9, 0xA0, 255)
WARM_DARK = (0xE0, 0xA8, 0x3C, 255)
WHITE = (0xFF, 0xFF, 0xFF, 255)


class Canvas:
    def __init__(self, width, height):
        self.w = width
        self.h = height
        self.px = [[CLEAR for _ in range(width)] for _ in range(height)]

    def set(self, x, y, color):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = color

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[y][x]
        return CLEAR

    def rect(self, x0, y0, x1, y1, color):
        """Inclusive rectangle."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, color)

    def ellipse(self, cx, cy, rx, ry, color):
        for y in range(self.h):
            for x in range(self.w):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    self.set(x, y, color)

    def outline(self, color=OUTLINE):
        """Adds a one-pixel outline around the opaque pixels (drawn only on transparent pixels)."""
        marks = []
        for y in range(self.h):
            for x in range(self.w):
                if self.px[y][x][3] != 0:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    if self.get(x + dx, y + dy)[3] != 0:
                        marks.append((x, y))
                        break
        for x, y in marks:
            self.px[y][x] = color

    def copy(self):
        c = Canvas(self.w, self.h)
        c.px = [row[:] for row in self.px]
        return c


def write_png(path, canvas):
    raw = b"".join(b"\x00" + bytes(c for px in row for c in px) for row in canvas.px)

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", canvas.w, canvas.h, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(raw, 9))
        + chunk(b"IEND", b"")
    )
    with open(path, "wb") as f:
        f.write(png)


# ---------------------------------------------------------------- crystal

def make_crystal(lit):
    c = Canvas(16, 16)
    light, mid, dark = (TEAL_LIGHT, TEAL_MID, TEAL_DARK) if lit else (STONE_LIGHT, STONE_MID, STONE_DARK)

    # pedestal (always stone)
    c.rect(3, 12, 12, 14, STONE_MID)
    c.rect(3, 12, 12, 12, STONE_LIGHT)
    c.rect(3, 14, 12, 14, STONE_DARK)

    # gem: a diamond, light on the upper left, dark on the lower right
    cx, cy, r = 7.5, 5.5, 5.8
    for y in range(0, 12):
        for x in range(1, 15):
            if abs(x - cx) / r + abs(y - cy) / r <= 1.0:
                if x <= 7 and y <= 5:
                    col = light
                elif x > 7 and y > 5:
                    col = dark
                else:
                    col = mid
                c.set(x, y, col)

    # facet line and shine
    for y in range(1, 11):
        if c.get(7, y)[3] != 0:
            c.set(7, y, mid if y <= 5 else dark)
    c.set(5, 3, WHITE if lit else STONE_LIGHT)
    c.set(6, 2, WHITE if lit else STONE_LIGHT)
    if lit:
        c.set(4, 4, WHITE)

    c.outline()
    return c


# ---------------------------------------------------------------- gate (16 x 48)

def make_gate():
    c = Canvas(16, 48)
    c.rect(1, 1, 14, 46, STONE_MID)
    c.rect(1, 1, 1, 46, STONE_LIGHT)     # lit left edge
    c.rect(14, 1, 14, 46, STONE_DARK)    # shaded right edge

    # caps
    c.rect(1, 1, 14, 3, STONE_DARK)
    c.rect(1, 1, 14, 1, STONE_LIGHT)
    c.rect(1, 44, 14, 46, STONE_DARK)
    c.rect(1, 46, 14, 46, STONE_DEEP)

    # brick joints
    for y in (9, 15, 21, 33, 39):
        c.rect(2, y, 13, y, STONE_DARK)
    for i, y in enumerate((4, 10, 16, 34, 40)):
        x = 7 if i % 2 == 0 else 4
        c.rect(x, y, x, y + 4, STONE_DARK)
        if i % 2 == 1:
            c.rect(10, y, 10, y + 4, STONE_DARK)

    # teal socket in the middle: ties the gate to the colour crystal
    c.ellipse(7.5, 27.5, 4.2, 4.2, STONE_DEEP)
    c.ellipse(7.5, 27.5, 2.6, 2.6, TEAL_DIM)
    c.set(6, 26, TEAL_DARK)
    c.set(7, 26, TEAL_DARK)

    c.outline()
    return c


# ---------------------------------------------------------------- mover (48 x 16)

def make_mover():
    c = Canvas(48, 16)
    c.rect(1, 3, 46, 12, STONE_MID)
    c.rect(1, 3, 46, 4, STONE_LIGHT)     # top surface
    c.rect(1, 11, 46, 12, STONE_DARK)    # bottom shade
    c.rect(1, 3, 1, 12, STONE_LIGHT)
    c.rect(46, 3, 46, 12, STONE_DARK)

    # bolts
    for x in (4, 43):
        c.set(x, 7, STONE_LIGHT)
        c.set(x, 8, STONE_DARK)

    # teal rune in the middle
    c.rect(19, 6, 28, 9, STONE_DEEP)
    c.rect(21, 7, 26, 8, TEAL_MID)
    c.set(23, 6, TEAL_MID)
    c.set(24, 9, TEAL_MID)
    c.set(21, 7, TEAL_LIGHT)

    # glow strip under the platform
    c.rect(8, 13, 39, 13, TEAL_DIM)

    c.outline()
    return c


# ---------------------------------------------------------------- bounce pad

def make_bounce_pad(squash):
    c = Canvas(16, 16)

    # leaf base
    c.rect(2, 13, 13, 14, GREEN_MID)
    c.rect(2, 14, 13, 14, GREEN_DARK)
    c.set(2, 13, GREEN_LIGHT)

    if not squash:
        c.rect(6, 9, 9, 12, GREEN_DARK)
        c.rect(6, 9, 6, 12, GREEN_MID)
        cap_cy, cap_ry = 6.5, 4.4
    else:
        c.rect(6, 11, 9, 12, GREEN_DARK)
        cap_cy, cap_ry = 9.0, 3.0

    cap_cx, cap_rx = 7.5, 6.6
    for y in range(16):
        for x in range(16):
            if ((x - cap_cx) / cap_rx) ** 2 + ((y - cap_cy) / cap_ry) ** 2 <= 1.0:
                if y < cap_cy - cap_ry * 0.35:
                    col = PINK_LIGHT
                elif y > cap_cy + cap_ry * 0.45:
                    col = PINK_DARK
                else:
                    col = PINK_MID
                c.set(x, y, col)

    dots = [(5, 5), (9, 4), (11, 6)] if not squash else [(5, 8), (9, 7), (11, 9)]
    for x, y in dots:
        c.set(x, y, WHITE)

    c.outline()
    return c


# ---------------------------------------------------------------- lamp

def make_lamp(lit):
    c = Canvas(16, 16)
    # post and base
    c.rect(7, 8, 8, 13, STONE_DARK)
    c.rect(5, 13, 10, 14, STONE_MID)
    c.rect(5, 13, 10, 13, STONE_LIGHT)

    # lantern frame and glass
    c.rect(4, 3, 11, 8, STONE_DEEP)
    glass_mid, glass_light = (WARM_MID, WARM_LIGHT) if lit else (STONE_DARK, STONE_MID)
    c.rect(5, 4, 10, 7, glass_mid)
    c.rect(6, 5, 9, 6, glass_light)
    if lit:
        c.set(7, 5, WHITE)
        c.set(8, 5, WHITE)

    # cap
    c.rect(5, 1, 10, 2, STONE_DARK)
    c.rect(6, 0, 9, 0, STONE_MID)
    c.outline()
    return c


# ---------------------------------------------------------------- platform (48 x 16)

def make_color_platform():
    c = Canvas(48, 16)
    c.rect(1, 5, 46, 13, EARTH_MID)
    c.rect(1, 11, 46, 13, EARTH_DARK)
    # grass on top
    c.rect(1, 3, 46, 5, GREEN_MID)
    c.rect(1, 3, 46, 3, GREEN_LIGHT)
    for x in range(2, 46, 5):
        c.set(x, 6, GREEN_DARK)
        c.set(x + 1, 6, GREEN_MID)
    for x in range(1, 46, 4):
        c.set(x, 2, GREEN_LIGHT)
    # pebbles
    for x, y in ((6, 9), (17, 10), (29, 8), (38, 10)):
        c.set(x, y, EARTH_DARK)
        c.set(x + 1, y, EARTH_DARK)
    # a hanging vine
    for y in range(14, 16):
        c.set(10, y, GREEN_DARK)
        c.set(33, y, GREEN_DARK)
    c.outline()
    return c


# cave rock (cool blue-grey, close to the cave tileset) for the cave colour platform
ROCK_LIGHT = (0x9A, 0xA4, 0xC4, 255)
ROCK_MID = (0x5E, 0x66, 0x8A, 255)
ROCK_DARK = (0x3E, 0x44, 0x62, 255)
ROCK_DEEP = (0x2A, 0x2D, 0x44, 255)


def make_color_platform_cave():
    """Cave version of the colour platform. Same footprint as make_color_platform (top on row 3, body down to row 13)
    so the prefab's collider fits both. Teal ore (the bloom colour) pokes out of the top like the meadow grass tufts."""
    c = Canvas(48, 16)
    c.rect(1, 3, 46, 13, ROCK_MID)
    c.rect(1, 3, 46, 3, ROCK_LIGHT)                 # lit top edge
    for x in range(2, 46, 3):                       # rough top surface
        c.set(x, 4, ROCK_LIGHT)
    c.rect(1, 11, 46, 12, ROCK_DARK)
    c.rect(1, 13, 46, 13, ROCK_DEEP)
    c.rect(1, 3, 1, 12, ROCK_LIGHT)
    c.rect(46, 4, 46, 12, ROCK_DARK)

    # strata and cracks
    for x0, x1, y in ((3, 9, 8), (14, 21, 7), (27, 35, 9), (39, 44, 7)):
        c.rect(x0, y, x1, y, ROCK_DARK)
    for x, y in ((12, 5), (12, 6), (13, 7), (36, 5), (37, 6), (37, 7), (24, 10)):
        c.set(x, y, ROCK_DEEP)

    # teal ore shards on top: a light tip, a lit left face, a dark right face
    def shard(x, top):
        c.set(x, top, TEAL_LIGHT)
        for y in range(top + 1, 5):
            c.set(x, y, TEAL_MID)
            c.set(x + 1, y, TEAL_DARK)
        c.set(x + 1, top + 1, TEAL_MID)

    for x, top in ((6, 2), (8, 1), (10, 3), (23, 1), (25, 2), (39, 2), (41, 1)):
        shard(x, top)

    # ore veins inside the rock
    for x, y in ((16, 9), (17, 9), (17, 10), (30, 6), (31, 6), (43, 9), (5, 10)):
        c.set(x, y, TEAL_DIM)
    c.set(16, 9, TEAL_MID)
    c.set(30, 6, TEAL_MID)

    # drips under the slab
    for x, y in ((11, 14), (11, 15), (12, 14), (29, 14), (34, 14), (34, 15), (35, 14)):
        c.set(x, y, ROCK_DARK)
    c.outline()
    return c


# ---------------------------------------------------------------- wall (16 x 48)

def make_gray_wall():
    c = Canvas(16, 48)
    c.rect(1, 1, 14, 46, STONE_MID)
    c.rect(1, 1, 1, 46, STONE_LIGHT)
    c.rect(14, 1, 14, 46, STONE_DARK)
    for y in range(7, 46, 8):
        c.rect(2, y, 13, y, STONE_DARK)
    for i, y in enumerate(range(1, 46, 8)):
        x = 8 if i % 2 == 0 else 5
        c.rect(x, y, x, min(y + 6, 45), STONE_DARK)
    # cracks
    for x, y in ((4, 12), (5, 13), (5, 14), (6, 15), (10, 29), (9, 30), (9, 31), (8, 32), (11, 38), (11, 39)):
        c.set(x, y, STONE_DEEP)
    c.rect(1, 1, 14, 1, STONE_LIGHT)
    c.rect(1, 46, 14, 46, STONE_DEEP)
    c.outline()
    return c


# ---------------------------------------------------------------- preview

def make_preview(items):
    scale = 4
    gap = 6
    width = sum(c.w for _, c in items) + gap * (len(items) + 1)
    height = max(c.h for _, c in items) + gap * 2
    sheet = Canvas(width * scale, height * scale)
    bg = (0x44, 0x4C, 0x66, 255)
    sheet.rect(0, 0, sheet.w - 1, sheet.h - 1, bg)
    x = gap
    for _, c in items:
        y = height - gap - c.h  # sit on a common baseline
        for sy in range(c.h):
            for sx in range(c.w):
                px = c.px[sy][sx]
                if px[3] != 0:
                    sheet.rect((x + sx) * scale, (y + sy) * scale, (x + sx + 1) * scale - 1, (y + sy + 1) * scale - 1, px)
        x += c.w + gap
    return sheet


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out, exist_ok=True)

    sprites = [
        ("crystal_off", make_crystal(False)),
        ("crystal_on", make_crystal(True)),
        ("gate_color", make_gate()),
        ("mover_color", make_mover()),
        ("bounce_pad_idle", make_bounce_pad(False)),
        ("bounce_pad_squash", make_bounce_pad(True)),
        ("lamp_off", make_lamp(False)),
        ("lamp_on", make_lamp(True)),
        ("color_platform", make_color_platform()),
        ("color_platform_cave", make_color_platform_cave()),
        ("gray_wall", make_gray_wall()),
    ]
    for name, canvas in sprites:
        write_png(os.path.join(out, name + ".png"), canvas)
        print("wrote", name + ".png", canvas.w, "x", canvas.h)

    if len(sys.argv) > 2:
        write_png(sys.argv[2], make_preview(sprites))
        print("wrote preview", sys.argv[2])


if __name__ == "__main__":
    main()
