"""
Generates the "rift of the inner world" at the end of a chapter (Meadow_Rift): a vertical tear where colour drains out of the world.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, dark outline like the other props.

Output (transparent PNGs) in <output_dir>:
  rift_0.png, rift_1.png, rift_2.png   32x64  open rift, 3 looping frames (2 x 4 units): dark void, violet torn edge, grey wisps drifting up
  rift_sealed.png                      32x64  same tear plugged by the blue slime, with a few meadow sprouts at its foot

Usage:  python -B make_rift.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet; keep it outside Assets/.
"""
import os
import sys

from make_color_props import (
    Canvas, write_png, make_preview, CLEAR, OUTLINE,
    GREEN_LIGHT, GREEN_MID, GREEN_DARK,
    PINK_LIGHT, PINK_MID, WHITE,
)

W, H = 32, 64

VOID = (0x14, 0x0E, 0x22, 255)
VOID_MID = (0x24, 0x18, 0x3A, 255)
EDGE_DARK = (0x4A, 0x2F, 0x78, 255)
EDGE_MID = (0x7A, 0x52, 0xB0, 255)
EDGE_LIGHT = (0xC8, 0xA8, 0xF0, 255)
WISP_A = (0xB8, 0xB8, 0xC4, 255)
WISP_B = (0x8A, 0x8A, 0x9C, 255)
SPECK = (0xE6, 0xDC, 0xFF, 255)

SL_LIGHT = (0xB8, 0xE4, 0xFF, 255)
SL_MID = (0x4F, 0xA3, 0xE3, 255)
SL_DARK = (0x2A, 0x5F, 0xA8, 255)

# horizontal jitter of the crack's centre line, per row (period 16, so the tear looks ragged but is deterministic)
ZIG = (0, 0, 1, 1, 1, 0, -1, -1, -2, -1, -1, 0, 1, 2, 1, 0)
# half-width wobble per row
WOB = (0, 1, 0, 1, 2, 1, 0, 0, 1, 2, 1, 0, 1, 0, 0, 1)


def crack_span(y):
    """(left, right) inclusive pixel columns of the tear on row y, or None outside it."""
    t = (y - (H - 1) / 2.0) / (H / 2.0)
    if abs(t) >= 0.98:
        return None
    base = 11.0 * (1.0 - t * t) ** 0.7
    hw = max(1.0, base + WOB[y % 16] - 1.0)
    cx = 15.5 + ZIG[(y * 3 // 2) % 16] + (2 if y > 40 else 0) - (1 if y < 14 else 0)
    return int(round(cx - hw)), int(round(cx + hw))


def make_open(frame):
    c = Canvas(W, H)
    for y in range(H):
        span = crack_span(y)
        if span is None:
            continue
        l, r = span
        for x in range(l, r + 1):
            c.set(x, y, VOID)
        # torn rim: two layers inwards, the outer one flickers between frames
        c.set(l, y, EDGE_MID)
        c.set(r, y, EDGE_MID)
        if r - l >= 3:
            c.set(l + 1, y, EDGE_DARK)
            c.set(r - 1, y, EDGE_DARK)
        if (y + frame * 2) % 6 < 2:
            c.set(l, y, EDGE_LIGHT)
        if (y + frame * 2 + 3) % 7 < 2:
            c.set(r, y, EDGE_LIGHT)
        # inner depth: a lighter void band towards the centre, shifting each frame
        mid = (l + r) // 2
        if r - l >= 6 and (y + frame * 3) % 5 < 2:
            c.set(mid, y, VOID_MID)
            c.set(mid + 1, y, VOID_MID)
    # colour draining out: grey wisps rise from the crack and thin out upwards, phase shifted by frame
    wisps = ((9, 52), (22, 46), (13, 40), (19, 34), (11, 27), (21, 22), (15, 16), (18, 9))
    for i, (x, y0) in enumerate(wisps):
        y = (y0 - frame * 3 - (i % 3)) % H
        c.set(x, y, WISP_A if i % 2 == 0 else WISP_B)
        c.set(x, (y - 1) % H, WISP_B)
        if i % 3 == 0:
            c.set(x + 1, (y - 2) % H, WISP_B)
    # bright specks inside the void
    for i, (x, y) in enumerate(((14, 20), (17, 30), (13, 38), (18, 46), (15, 26), (16, 50))):
        if (i + frame) % 3 == 0:
            c.set(x, y, SPECK)
    c.outline()
    return c


def make_sealed():
    c = Canvas(W, H)
    for y in range(H):
        span = crack_span(y)
        if span is None:
            continue
        l, r = span
        # the plug bulges one pixel out of the tear on both sides
        for x in range(l - 1, r + 2):
            c.set(x, y, SL_MID)
        c.set(l - 1, y, SL_LIGHT)
        c.set(r + 1, y, SL_DARK)
        c.set(r, y, SL_DARK)
        if y < 30 and (y % 7) < 3:
            c.set(l + 1, y, SL_LIGHT)
    # glossy highlights
    for (x, y) in ((11, 14), (11, 15), (12, 14), (14, 24), (14, 25), (13, 36), (14, 36), (13, 37)):
        c.set(x, y, WHITE)
    # lower half in a deeper blue so the plug looks heavy
    for y in range(42, H):
        for x in range(W):
            if c.get(x, y) == SL_MID and x >= 16 + (y - 42) // 6:
                c.set(x, y, SL_DARK)
    # drip near the middle
    c.set(15, 44, SL_LIGHT)
    c.set(15, 45, SL_LIGHT)
    # meadow sprouts at the foot of the tear
    sprouts = ((6, GREEN_MID), (10, GREEN_LIGHT), (21, GREEN_MID), (25, GREEN_LIGHT))
    for i, (x, col) in enumerate(sprouts):
        base = H - 3
        c.set(x, base, col)
        c.set(x, base - 1, col)
        c.set(x - 1, base - 2, GREEN_LIGHT)
        c.set(x + 1, base - 2, GREEN_DARK)
        if i % 2 == 0:
            c.set(x, base - 3, PINK_LIGHT)
            c.set(x - 1, base - 3, PINK_MID)
    c.outline()
    return c


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out, exist_ok=True)
    sprites = [
        ("rift_0", make_open(0)),
        ("rift_1", make_open(1)),
        ("rift_2", make_open(2)),
        ("rift_sealed", make_sealed()),
    ]
    for name, canvas in sprites:
        write_png(os.path.join(out, name + ".png"), canvas)
        print("wrote", name + ".png", canvas.w, "x", canvas.h)
    if len(sys.argv) > 2:
        write_png(sys.argv[2], make_preview(sprites))
        print("wrote preview", sys.argv[2])


if __name__ == "__main__":
    main()
