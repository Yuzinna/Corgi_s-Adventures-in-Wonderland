"""
Generates the pixel art for the ability pickup "gravity_paw" (an upside-down paw print: the big pad is on top, the toes hang below).
Pure Python (no Pillow). 16x16 px, 16 px per unit, hard pixels, dark outline like the other props.

Output (transparent PNG):
  gravity_paw.png       16x16  the pickup icon
  gravity_paw_glow.png  16x16  a one-pixel-wider halo of the same shape (drawn behind, tinted by the sprite renderer)

Usage:  python make_ability_icon.py <output_dir> [preview_png]
"""
import math
import os
import struct
import sys
import zlib

SIZE = 16
OUTLINE = (0x1B, 0x1B, 0x3A)
LIGHT = (0xE4, 0xDA, 0xFF)
MID = (0xB4, 0xA3, 0xF2)
DARK = (0x7B, 0x6A, 0xD0)
SHINE = (0xFF, 0xFF, 0xFF)
CLEAR = (0, 0, 0, 0)


def write_png(path, rows):
    height, width = len(rows), len(rows[0])
    raw = b"".join(b"\x00" + bytes(c for px in row for c in px) for row in rows)

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(raw, 9))
        + chunk(b"IEND", b"")
    )
    with open(path, "wb") as f:
        f.write(png)


def rgba(rgb):
    return (rgb[0], rgb[1], rgb[2], 255)


# (center x, center y, radius x, radius y). y grows downward, so the pad is on top and the toes hang below.
# Drawn in order: later shapes sit on top of earlier ones, and the shape underneath gets the outline where they meet.
SHAPES = [
    (2.7, 10.0, 2.2, 2.7),   # outer toes
    (13.3, 10.0, 2.2, 2.7),
    (6.0, 12.4, 2.1, 2.5),   # inner toes
    (10.0, 12.4, 2.1, 2.5),
    (8.0, 5.2, 5.0, 4.0),    # pad (on top)
]


def owner(x, y, grow=0.0):
    """Index of the topmost shape covering the pixel, or -1."""
    found = -1
    for i, (cx, cy, rx, ry) in enumerate(SHAPES):
        dx, dy = (x + 0.5 - cx) / (rx + grow), (y + 0.5 - cy) / (ry + grow)
        if dx * dx + dy * dy <= 1.0:
            found = i
    return found


def inside(x, y, grow=0.0):
    return owner(x, y, grow) >= 0


def make_icon():
    own = [[owner(x, y) for x in range(SIZE)] for y in range(SIZE)]

    def at(x, y):
        return own[y][x] if 0 <= x < SIZE and 0 <= y < SIZE else -1

    def solid(x, y):
        return at(x, y) >= 0

    rows = []
    for y in range(SIZE):
        row = []
        for x in range(SIZE):
            me = own[y][x]
            if me < 0:
                row.append(CLEAR)
                continue
            # outline against empty space, and against any shape drawn on top of this one
            edge = False
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                other = at(nx, ny)
                if other < 0 or other > me:
                    edge = True
            if edge:
                row.append(rgba(OUTLINE))
                continue
            up_left = (at(x - 2, y) != me) or (at(x, y - 2) != me)
            down_right = (at(x + 2, y) != me) or (at(x, y + 2) != me)
            if up_left and not down_right:
                row.append(rgba(LIGHT))
            elif down_right:
                row.append(rgba(DARK))
            else:
                row.append(rgba(MID))
        rows.append(row)
    rows[3][5] = rgba(SHINE)   # a glint on the pad
    rows[3][6] = rgba(SHINE)
    rows[4][4] = rgba(SHINE)
    return rows


def make_glow():
    rows = []
    for y in range(SIZE):
        row = []
        for x in range(SIZE):
            row.append((255, 255, 255, 160) if inside(x, y, 0.9) else CLEAR)
        rows.append(row)
    return rows


def preview(path, scale=16):
    bg = (0x28, 0x2C, 0x34, 255)
    tiles = [make_glow(), make_icon()]
    pad = 2
    width = len(tiles) * (SIZE + pad) + pad
    height = SIZE + 2 * pad
    canvas = [[bg] * width for _ in range(height)]
    for i, tile in enumerate(tiles):
        for y in range(SIZE):
            for x in range(SIZE):
                if tile[y][x][3]:
                    canvas[pad + y][pad + i * (SIZE + pad) + x] = tile[y][x]
    big = []
    for row in canvas:
        wide = [px for px in row for _ in range(scale)]
        for _ in range(scale):
            big.append(wide)
    write_png(path, big)


def main(out_dir, preview_path=None):
    os.makedirs(out_dir, exist_ok=True)
    write_png(os.path.join(out_dir, "gravity_paw.png"), make_icon())
    write_png(os.path.join(out_dir, "gravity_paw_glow.png"), make_glow())
    print("wrote gravity_paw to %s" % out_dir)
    if preview_path:
        preview(preview_path)
        print("preview:", preview_path)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out", sys.argv[2] if len(sys.argv) > 2 else None)
