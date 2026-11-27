"""
Generates the pixel art for the lever-operated iron gate (IronGate): a portcullis of narrow, tall iron bars
that rise into a housing under the ceiling when the lever is pulled and drop shut when it is released.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, light from the upper left. Colours: the blue-grey iron of the cave tileset,
the same as the elevator (make_elevator.py), whose lever sprites the gate lever re-uses.

Output (transparent PNGs) in <output_dir>:
  iron_gate_bars.png     16x16  bar section: three round bars and a riveted strap; drawn with SpriteRenderer "Tiled"
                                (pivot bottom centre) so it repeats upwards from the spear tips
  iron_gate_tips.png     16x6   the bottom ends of the bars: a collar and a spear point each (pivot bottom centre)
  iron_gate_housing.png  20x8   iron box under the ceiling the bars slide into (pivot bottom centre)

Usage:  python -B make_iron_gate.py <output_dir> [preview_png]
  preview_png (optional) is a 4x sheet with the parts and the assembled gate closed, half open and open,
  in front of a dark wall with a ceiling; keep it outside Assets/.
"""
import os
import sys

from make_color_props import Canvas, write_png, CLEAR

OUT = (0x14, 0x10, 0x14, 255)        # outline (warm near-black), same as the elevator

IRON_HI = (0x8A, 0x9B, 0xA6, 255)
IRON = (0x4D, 0x5F, 0x6A, 255)
IRON_DARK = (0x2A, 0x34, 0x3B, 255)
IRON_DEEP = (0x16, 0x1B, 0x20, 255)

# Left pixel of each bar. A bar is 3 px: highlight, iron, outline (light from the left), leaving 2 px gaps.
BAR_X = (2, 7, 12)

CHARS = {".": None, "K": OUT, "H": IRON_HI, "M": IRON, "D": IRON_DARK, "E": IRON_DEEP}


def stamp(c, x0, y0, rows):
    """Draws a character grid (see CHARS; '.' leaves the pixel untouched)."""
    for dy, row in enumerate(rows):
        for dx, ch in enumerate(row):
            color = CHARS[ch]
            if color is not None:
                c.set(x0 + dx, y0 + dy, color)


# ---------------------------------------------------------------- bar section (16 x 16), tiles vertically

def make_bars():
    c = Canvas(16, 16)
    for x in BAR_X:
        c.rect(x, 0, x, 15, IRON_HI)
        c.rect(x + 1, 0, x + 1, 15, IRON)
        c.rect(x + 2, 0, x + 2, 15, OUT)
        c.set(x + 1, 3, IRON_DARK)          # a little wear on the bars
        c.set(x, 13, IRON)

    # riveted strap across the bars (rows 9-12), in front of them
    c.rect(1, 9, 14, 12, OUT)
    c.rect(2, 10, 13, 10, IRON_HI)
    c.rect(2, 11, 13, 11, IRON_DARK)
    for x in BAR_X:
        c.set(x + 1, 10, (0xC4, 0xD0, 0xD6, 255))   # rivet heads over each bar
        c.set(x + 1, 11, IRON_DEEP)
    return c


# ---------------------------------------------------------------- spear tips (16 x 6)

TIP_ROWS = [
    ".HMK.",
    "KHMMK",
    "KMDDK",
    ".HMK.",
    ".HK..",
    ".K...",
]


def make_tips():
    c = Canvas(16, len(TIP_ROWS))
    for x in BAR_X:
        stamp(c, x - 1, 0, TIP_ROWS)
    return c


# ---------------------------------------------------------------- housing (20 x 8)

def make_housing():
    w, h = 20, 8
    c = Canvas(w, h)
    c.rect(0, 0, w - 1, h - 1, OUT)
    c.rect(1, 1, w - 2, 1, IRON_HI)
    c.rect(1, 2, w - 2, 4, IRON)
    c.rect(1, 1, 1, 4, IRON_HI)
    c.rect(w - 2, 2, w - 2, 4, IRON_DARK)
    c.rect(1, 5, w - 2, 5, IRON_DARK)
    # bolts at both ends
    for x in (3, w - 4):
        c.set(x, 3, (0xC4, 0xD0, 0xD6, 255))
        c.set(x + 1, 4, IRON_DEEP)
    # ratchet teeth in the middle (the bars are wound up behind it)
    for i, x in enumerate(range(6, w - 6)):
        c.set(x, 2 if i % 2 == 0 else 3, IRON_DARK)
    # dark slot along the bottom where the bars go in
    c.rect(2, 6, w - 3, 6, IRON_DEEP)
    return c


# ---------------------------------------------------------------- preview

def blit(dst, src, x0, y0, clip_top=None, clip_bottom=None):
    for sy in range(src.h):
        y = y0 + sy
        if clip_top is not None and y < clip_top:
            continue
        if clip_bottom is not None and y > clip_bottom:
            continue
        for sx in range(src.w):
            px = src.px[sy][sx]
            if px[3] != 0:
                dst.set(x0 + sx, y, px)


def assembled(bars, tips, housing, lift_px, height_px=48):
    """The gate as IronGate draws it: tips at the bottom, bars tiled up from the tips, housing on top."""
    w = 28
    top = 8                                  # housing occupies rows 0-7 (inside the ceiling)
    floor = top + height_px                  # first row of the floor
    c = Canvas(w, floor + 6)
    wall = (0x20, 0x20, 0x20, 255)
    wall_spot = (0x2A, 0x34, 0x3B, 255)
    c.rect(0, 0, w - 1, c.h - 1, (0x30, 0x2E, 0x3A, 255))     # back wall
    c.rect(0, 0, w - 1, top - 1, wall)                         # ceiling
    c.rect(0, floor, w - 1, c.h - 1, wall)                     # floor
    for x in range(0, w, 5):
        c.set(x, 2, wall_spot)
        c.set(x + 2, floor + 3, wall_spot)
    x0 = (w - 16) // 2
    bottom = floor - lift_px                 # row just below the tip points
    tip_top = bottom - tips.h
    blit(c, tips, x0, tip_top, clip_top=top)
    # bars tile upwards from the top of the tips, cut at the ceiling
    y = tip_top - bars.h
    while y + bars.h > top:
        blit(c, bars, x0, y, clip_top=top)
        y -= bars.h
    blit(c, housing, (w - housing.w) // 2, top)
    return c


def make_preview(bars, tips, housing):
    frames = [bars, tips, housing,
              assembled(bars, tips, housing, 0),
              assembled(bars, tips, housing, 21),
              assembled(bars, tips, housing, 48)]
    scale, gap = 4, 6
    width = sum(f.w for f in frames) + gap * (len(frames) + 1)
    height = max(f.h for f in frames) + gap * 2
    sheet = Canvas(width * scale, height * scale)
    sheet.rect(0, 0, sheet.w - 1, sheet.h - 1, (0x44, 0x4C, 0x66, 255))
    x = gap
    for f in frames:
        y = height - gap - f.h
        for sy in range(f.h):
            for sx in range(f.w):
                px = f.px[sy][sx]
                if px[3] != 0:
                    sheet.rect((x + sx) * scale, (y + sy) * scale, (x + sx + 1) * scale - 1, (y + sy + 1) * scale - 1, px)
        x += f.w + gap
    return sheet


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)

    out_dir = sys.argv[1]
    preview_path = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)

    bars, tips, housing = make_bars(), make_tips(), make_housing()
    for name, canvas in (("iron_gate_bars", bars), ("iron_gate_tips", tips), ("iron_gate_housing", housing)):
        write_png(os.path.join(out_dir, name + ".png"), canvas)
        print("wrote %s.png %dx%d" % (name, canvas.w, canvas.h))

    if preview_path:
        write_png(preview_path, make_preview(bars, tips, housing))
        print("preview:", preview_path)


if __name__ == "__main__":
    main()
