"""
Generates the pixel art for the pressure plate (PressurePlate): an iron frame set into the floor with a brass cap
that sticks up two pixels when nothing is on it and sinks flush with the floor while a box (or the corgi) stands on it.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, light from the upper left. Iron colours match the iron gate and the elevator.

The plate is 2 units wide (32 px). Each sprite is 32x6: the top 2 rows are above the floor surface (the raised cap),
the bottom 4 rows are sunk into the floor tile. Pivot (0.5, 4/6) = centre of the floor surface line, so the
prefab root goes on the floor top (rotate it 180 degrees for a ceiling plate).

Output (transparent PNGs) in <output_dir>:
  pressure_plate_up.png    32x6  nothing on it: cap raised
  pressure_plate_down.png  32x6  pressed: cap flush with the floor, a lit groove around it

Usage:  python -B make_pressure_plate.py <output_dir> [preview_png]
  preview_png (optional) is a 4x sheet with both sprites on a strip of floor; keep it outside Assets/.
"""
import os
import sys

from make_color_props import Canvas, write_png

OUT = (0x14, 0x10, 0x14, 255)        # outline (warm near-black), same as the iron gate

IRON_HI = (0x8A, 0x9B, 0xA6, 255)
IRON = (0x4D, 0x5F, 0x6A, 255)
IRON_DARK = (0x2A, 0x34, 0x3B, 255)
IRON_DEEP = (0x16, 0x1B, 0x20, 255)

BRASS_HI = (0xF2, 0xD7, 0x84, 255)
BRASS = (0xC4, 0x93, 0x42, 255)
BRASS_DARK = (0x7A, 0x52, 0x24, 255)

GLOW = (0xFF, 0xF1, 0xB8, 255)      # groove light while pressed

W = 32
H = 6
FLOOR = 2                            # first row inside the floor
CAP_L = 4                            # cap spans x 4..27
CAP_R = 27


def base(c):
    """Iron frame sunk into the floor (rows 2..5), with the slot the cap sits in."""
    c.rect(0, FLOOR, W - 1, H - 1, IRON)
    c.rect(1, FLOOR, W - 2, FLOOR, IRON_HI)          # rim catching the light
    c.rect(1, H - 2, W - 2, H - 2, IRON_DARK)
    c.rect(0, FLOOR, 0, H - 1, OUT)
    c.rect(W - 1, FLOOR, W - 1, H - 1, OUT)
    c.rect(0, H - 1, W - 1, H - 1, OUT)
    for x in (2, W - 3):                              # bolts
        c.set(x, FLOOR + 1, IRON_HI)
        c.set(x, FLOOR + 2, IRON_DEEP)
    c.rect(CAP_L - 1, FLOOR + 1, CAP_R + 1, FLOOR + 2, IRON_DEEP)   # slot


def make_up():
    c = Canvas(W, H)
    base(c)
    # raised cap: top outline, lit face, shaded front edge, sides going into the slot
    c.rect(CAP_L + 1, 0, CAP_R - 1, 0, OUT)
    c.set(CAP_L, 1, OUT)
    c.set(CAP_R, 1, OUT)
    c.rect(CAP_L + 1, 1, CAP_R - 3, 1, BRASS_HI)
    c.rect(CAP_R - 2, 1, CAP_R - 1, 1, BRASS)
    c.set(CAP_L, FLOOR, OUT)
    c.set(CAP_R, FLOOR, OUT)
    c.rect(CAP_L + 1, FLOOR, CAP_R - 1, FLOOR, BRASS)
    c.rect(CAP_L + 1, FLOOR + 1, CAP_R - 1, FLOOR + 1, BRASS_DARK)
    return c


def make_down():
    c = Canvas(W, H)
    base(c)
    # cap pushed down flush with the floor; the slot edges light up so the pressed state reads at a glance
    c.set(CAP_L - 1, FLOOR, GLOW)
    c.set(CAP_R + 1, FLOOR, GLOW)
    c.set(CAP_L, FLOOR, OUT)
    c.set(CAP_R, FLOOR, OUT)
    c.rect(CAP_L + 1, FLOOR, CAP_R - 3, FLOOR, BRASS_HI)
    c.rect(CAP_R - 2, FLOOR, CAP_R - 1, FLOOR, BRASS)
    c.rect(CAP_L, FLOOR + 1, CAP_R, FLOOR + 1, BRASS_DARK)
    c.set(CAP_L - 1, FLOOR + 1, GLOW)
    c.set(CAP_R + 1, FLOOR + 1, GLOW)
    return c


def preview(path, up, down):
    scale = 4
    floor_rows = 10
    sheet = Canvas((W + 8) * 2 + 8, H + floor_rows)
    stone = (0x3A, 0x3A, 0x44, 255)
    stone_hi = (0x58, 0x58, 0x64, 255)
    sheet.rect(0, FLOOR, sheet.w - 1, sheet.h - 1, stone)
    sheet.rect(0, FLOOR, sheet.w - 1, FLOOR, stone_hi)
    for i, part in enumerate((up, down)):
        ox = 4 + i * (W + 8)
        for y in range(H):
            for x in range(W):
                p = part.get(x, y)
                if p[3]:
                    sheet.set(ox + x, y, p)
    big = Canvas(sheet.w * scale, sheet.h * scale)
    for y in range(sheet.h):
        for x in range(sheet.w):
            big.rect(x * scale, y * scale, x * scale + scale - 1, y * scale + scale - 1, sheet.get(x, y))
    write_png(path, big)


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    out_dir = sys.argv[1]
    os.makedirs(out_dir, exist_ok=True)
    up = make_up()
    down = make_down()
    write_png(os.path.join(out_dir, "pressure_plate_up.png"), up)
    write_png(os.path.join(out_dir, "pressure_plate_down.png"), down)
    print("wrote pressure_plate_up.png, pressure_plate_down.png to", out_dir)
    if len(sys.argv) > 2:
        preview(sys.argv[2], up, down)
        print("preview:", sys.argv[2])


if __name__ == "__main__":
    main()
