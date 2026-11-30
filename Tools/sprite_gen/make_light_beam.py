"""
Generates the pixel art for the light-beam devices and the beacon (분홍 산맥):
  - light emitter (빛 대포, LaserEmitter): an iron block with a brass rim and a round lens facing right (+x).
  - light beam (빛줄기, Laser): a warm gold beam, tiled along x. Gold so it never reads as the cyan electric barrier.
  - light receiver (빛 받이, LaserReceiver): an iron frame holding a pink crystal that turns gold while a beam hits it.
  - beacon (봉화, Beacon): an iron brazier with logs. Standing (on a tripod) and hanging (basket + chain).
  - mirrors (LaserMirror): the rotating mirror (회전 거울) is an iron ring that stays put plus a silver plate drawn as '/'
    that the game turns 90 degrees at a time; the mirror cube (거울 상자) gets a thinner '/' plate laid over the cube sprite.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, light from the upper left. Iron and brass match the pressure plate and the iron gate.

Output (transparent PNGs) in <output_dir>:
  light_emitter_off.png, light_emitter_on.png        16x16  pivot centre, lens on the right edge
  light_beam.png                                      16x16  pivot left-centre, tiles along x (beam rows 6..9)
  light_receiver_off.png, light_receiver_on.png      16x16  pivot centre
  beacon_unlit.png, beacon_lit_0..2.png               16x24  pivot bottom-centre (stands on the floor top)
  beacon_hang_unlit.png, beacon_hang_lit_0..2.png     16x16  pivot centre (basket; the chain hangs above it)
  beacon_chain.png                                    16x16  pivot centre, tiles along y
  mirror_frame.png                                    16x16  pivot centre (rotating mirror ring, does not turn)
  mirror_plate.png                                    16x16  pivot centre ('/' plate; rotated -90 for '')
  mirror_cube_plate.png                               16x16  pivot centre ('/' plate over a cube, inside its 1 px rim)

Usage:  python -B make_light_beam.py <output_dir> [preview_png]
  preview_png (optional) is a 4x sheet of every sprite; keep it outside Assets/.
"""
import os
import sys

from make_color_props import Canvas, write_png, CLEAR

OUT = (0x14, 0x10, 0x14, 255)        # outline (warm near-black), same as the pressure plate

IRON_HI = (0x8A, 0x9B, 0xA6, 255)
IRON = (0x4D, 0x5F, 0x6A, 255)
IRON_DARK = (0x2A, 0x34, 0x3B, 255)
IRON_DEEP = (0x16, 0x1B, 0x20, 255)

BRASS_HI = (0xF2, 0xD7, 0x84, 255)
BRASS = (0xC4, 0x93, 0x42, 255)
BRASS_DARK = (0x7A, 0x52, 0x24, 255)

GOLD_WHITE = (0xFF, 0xFB, 0xE6, 255)
GOLD_LIGHT = (0xFF, 0xE9, 0xA0, 255)
GOLD = (0xFF, 0xC8, 0x4A, 255)
GOLD_DEEP = (0xE0, 0x8A, 0x2C, 255)

GLASS_DARK = (0x5A, 0x3A, 0x2A, 255)  # unlit lens: smoky amber
GLASS = (0x8A, 0x5C, 0x34, 255)

CRYSTAL_HI = (0xFF, 0xE3, 0xF0, 255)  # unlit receiver crystal: pink mountain crystal
CRYSTAL = (0xD4, 0x5F, 0xA0, 255)
CRYSTAL_DARK = (0x7A, 0x2A, 0x5E, 255)

WOOD_HI = (0xA8, 0x6A, 0x3C, 255)
WOOD = (0x7A, 0x46, 0x26, 255)
WOOD_DARK = (0x4A, 0x28, 0x18, 255)
ASH = (0x5C, 0x52, 0x58, 255)

SILVER_WHITE = (0xF6, 0xFB, 0xFF, 255)  # mirror glass: cold silver so it reads apart from the gold beam
SILVER = (0xB4, 0xC8, 0xD6, 255)
SILVER_DARK = (0x6A, 0x80, 0x92, 255)

FIRE_WHITE = (0xFF, 0xF4, 0xC8, 255)
FIRE_YELLOW = (0xFF, 0xD2, 0x3C, 255)
FIRE_ORANGE = (0xFF, 0x8A, 0x1F, 255)
FIRE_RED = (0xD8, 0x3A, 0x14, 255)


def with_alpha(color, alpha):
    return (color[0], color[1], color[2], alpha)


# ------------------------------------------------------------------ emitter

def make_emitter(on):
    c = Canvas(16, 16)
    # body: iron block, 1 px outline, brass band on the front (right) third
    c.rect(0, 1, 15, 14, OUT)
    c.rect(1, 2, 14, 13, IRON)
    c.rect(1, 2, 14, 2, IRON_HI)
    c.rect(1, 2, 1, 13, IRON_HI)
    c.rect(1, 13, 14, 13, IRON_DARK)
    c.rect(14, 2, 14, 13, IRON_DARK)
    for x, y in ((3, 4), (3, 11)):                  # rivets on the back plate
        c.set(x, y, IRON_HI)
        c.set(x, y + 1, IRON_DEEP)
    c.rect(9, 2, 10, 13, BRASS)                     # brass collar
    c.rect(9, 2, 9, 13, BRASS_HI)
    c.rect(10, 13, 10, 13, BRASS_DARK)
    # lens: round glass in the front face
    lens = Canvas(16, 16)
    lens.ellipse(12.5, 7.5, 3.2, 4.2, GOLD if on else GLASS)
    for y in range(16):
        for x in range(11, 16):
            if lens.get(x, y)[3]:
                c.set(x, y, lens.get(x, y))
    c.rect(15, 4, 15, 11, OUT)
    if on:
        c.rect(12, 5, 14, 10, GOLD_LIGHT)
        c.rect(13, 6, 14, 9, GOLD_WHITE)
        c.set(12, 4, GOLD_WHITE)
    else:
        c.rect(13, 5, 14, 10, GLASS_DARK)
        c.set(12, 5, GOLD_LIGHT)                    # a glint so it still reads as glass
    # small sun mark on the back plate
    mark = GOLD if on else BRASS_DARK
    c.rect(5, 7, 6, 8, mark)
    for x, y in ((5, 5), (6, 5), (5, 10), (6, 10), (3, 7), (3, 8), (8, 7), (8, 8)):
        c.set(x, y, mark)
    return c


# ------------------------------------------------------------------ beam

def make_beam():
    c = Canvas(16, 16)
    c.rect(0, 5, 15, 5, with_alpha(GOLD_DEEP, 110))
    c.rect(0, 10, 15, 10, with_alpha(GOLD_DEEP, 110))
    c.rect(0, 6, 15, 6, GOLD)
    c.rect(0, 9, 15, 9, GOLD)
    c.rect(0, 7, 15, 8, GOLD_WHITE)
    # sparkles drifting along the beam so the tiling does not look flat
    for x, y in ((3, 6), (11, 9), (7, 6)):
        c.set(x, y, GOLD_LIGHT)
    for x, y in ((5, 4), (13, 11)):
        c.set(x, y, with_alpha(GOLD_LIGHT, 150))
    return c


# ------------------------------------------------------------------ receiver

def make_receiver(on):
    c = Canvas(16, 16)
    # iron frame with brass corners
    c.rect(0, 0, 15, 15, OUT)
    c.rect(1, 1, 14, 14, IRON)
    c.rect(1, 1, 14, 1, IRON_HI)
    c.rect(1, 1, 1, 14, IRON_HI)
    c.rect(1, 14, 14, 14, IRON_DARK)
    c.rect(14, 1, 14, 14, IRON_DARK)
    for x, y in ((1, 1), (13, 1), (1, 13), (13, 13)):
        c.rect(x, y, x + 1, y + 1, BRASS)
        c.set(x, y, BRASS_HI)
    # socket
    c.rect(3, 3, 12, 12, IRON_DEEP)
    # crystal (diamond)
    gem = Canvas(16, 16)
    for y in range(16):
        for x in range(16):
            if abs(x - 7.5) + abs(y - 7.5) <= 4.6:
                gem.set(x, y, GOLD if on else CRYSTAL)
    for y in range(16):
        for x in range(16):
            if gem.get(x, y)[3]:
                lit_side = (x - 7.5) + (y - 7.5) < -1.0
                dark_side = (x - 7.5) + (y - 7.5) > 1.5
                if on:
                    col = GOLD_WHITE if lit_side else (GOLD_DEEP if dark_side else GOLD)
                else:
                    col = CRYSTAL_HI if lit_side else (CRYSTAL_DARK if dark_side else CRYSTAL)
                c.set(x, y, col)
    if on:
        c.rect(7, 7, 8, 8, GOLD_WHITE)
        for x, y in ((7, 2), (8, 2), (7, 13), (8, 13), (2, 7), (2, 8), (13, 7), (13, 8)):
            c.set(x, y, GOLD_LIGHT)                 # light leaking out of the socket
    return c


# ------------------------------------------------------------------ beacon

def flame(c, cx, base_y, frame):
    """Three-tone flame standing on base_y (its lowest row), about 9 px tall, flickering by frame."""
    sway = (0, 1, -1)[frame % 3]
    heights = ((9, 7, 6), (8, 9, 6), (9, 6, 8))[frame % 3]
    cols = (cx - 3, cx, cx + 3)
    for i, x0 in enumerate(cols):
        h = heights[i]
        for k in range(h):
            y = base_y - k
            w = 2 if k < h * 0.5 else 1
            xs = x0 + (sway if k > h * 0.5 else 0)
            colour = FIRE_RED if k == h - 1 else (FIRE_ORANGE if k > h * 0.55 else FIRE_YELLOW)
            c.rect(xs - w + 1, y, xs + w - 1 if w > 1 else xs, y, colour)
    # bright core
    c.rect(cx - 1, base_y - 3, cx + 1, base_y, FIRE_WHITE)
    c.set(cx + sway, base_y - 4, FIRE_YELLOW)


def bowl(c, top):
    """Iron brazier bowl, 14 px wide, 5 px tall, rim at row `top`. Logs (or ash) are drawn by the caller above the rim."""
    c.rect(1, top, 14, top, OUT)
    c.rect(1, top + 1, 14, top + 1, IRON_HI)
    c.rect(2, top + 2, 13, top + 2, IRON)
    c.rect(3, top + 3, 12, top + 3, IRON_DARK)
    c.rect(4, top + 4, 11, top + 4, OUT)
    c.set(0, top + 1, OUT)
    c.set(15, top + 1, OUT)
    c.set(1, top + 2, OUT)
    c.set(14, top + 2, OUT)
    c.set(2, top + 3, OUT)
    c.set(13, top + 3, OUT)
    c.set(3, top + 4, OUT)
    c.set(12, top + 4, OUT)
    for x in (4, 8, 11):                             # brass bands
        c.set(x, top + 2, BRASS)
        c.set(x, top + 3, BRASS_DARK)


def logs(c, top, lit):
    c.rect(3, top - 1, 12, top - 1, WOOD_DARK)
    c.rect(4, top - 2, 11, top - 2, WOOD)
    c.rect(5, top - 2, 6, top - 2, WOOD_HI)
    c.rect(9, top - 3, 10, top - 3, WOOD)
    if lit:
        c.rect(5, top - 1, 10, top - 1, FIRE_ORANGE)  # embers glowing between the logs
        c.set(7, top - 2, FIRE_YELLOW)
    else:
        c.set(7, top - 1, ASH)
        c.set(8, top - 2, ASH)


def make_beacon(lit, frame=0):
    """Standing brazier, 16x24: flame rows 0..10, bowl rim at row 13, tripod down to row 23 (the floor line)."""
    c = Canvas(16, 24)
    rim = 13
    if lit:
        flame(c, 7, rim - 3, frame)
    logs(c, rim, lit)
    bowl(c, rim)
    # tripod
    for k in range(rim + 5, 24):
        t = k - (rim + 5)
        c.set(6 - t // 2, k, IRON_DARK)
        c.set(9 + t // 2, k, IRON_DARK)
        c.set(7, k, IRON if k < 22 else IRON_DARK)
        c.set(8, k, IRON_DARK)
    c.rect(1, 23, 4, 23, OUT)
    c.rect(11, 23, 14, 23, OUT)
    c.rect(6, 23, 9, 23, OUT)
    return c


def make_hanging(lit, frame=0):
    """Hanging basket, 16x16: flame rows 0..6, bowl rim at row 9, ring at the bottom of the bowl. The chain joins the rim from above."""
    c = Canvas(16, 16)
    rim = 9
    # bail handle: a thin iron arch from rim to rim; the main chain hooks onto its top (rows 0..1, centre)
    for y in range(0, rim + 1):
        for x in range(16):
            d = ((x - 7.5) / 6.6) ** 2 + ((y - rim) / (rim - 0.4)) ** 2
            if 0.82 <= d <= 1.0:
                c.set(x, y, IRON_DARK)
    c.rect(7, 0, 8, 1, IRON)
    if lit:
        flame(c, 7, rim - 3, frame)
    logs(c, rim, lit)
    bowl(c, rim)
    c.rect(7, 14, 8, 15, IRON_DARK)
    c.set(7, 15, OUT)
    c.set(8, 15, OUT)
    return c


def make_chain():
    """Vertical chain, two links per tile (8 px each), tiles along y. 4 px wide, centred."""
    c = Canvas(16, 16)
    for top in (0, 8):
        # link seen face-on (an oval ring)
        c.rect(6, top, 9, top, IRON_DARK)
        c.rect(6, top + 5, 9, top + 5, IRON_DARK)
        c.rect(6, top + 1, 6, top + 4, IRON)
        c.rect(9, top + 1, 9, top + 4, IRON_DARK)
        c.set(6, top + 1, IRON_HI)
        # link seen edge-on joining to the next one
        c.rect(7, top + 5, 8, top + 7, IRON)
        c.set(7, top + 6, IRON_HI)
    return c


# ------------------------------------------------------------------ preview / main

# ------------------------------------------------------------------ mirrors

def make_mirror_frame():
    """Iron ring (outer radius 8, inner 6) with brass bolts at the four diagonals and a dark back plate inside."""
    c = Canvas(16, 16)
    cx = cy = 7.5
    for y in range(16):
        for x in range(16):
            d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
            if d > 7.9:
                continue
            if d > 7.0:
                c.set(x, y, OUT)
            elif d > 6.0:
                lit = (x - cx) + (y - cy) < 0          # light from the upper left
                c.set(x, y, IRON_HI if lit else IRON_DARK)
            elif d > 5.3:
                c.set(x, y, OUT)
            else:
                c.set(x, y, IRON_DEEP)
    for x, y in ((2, 2), (13, 2), (2, 13), (13, 13)):
        c.set(x, y, BRASS)
    c.set(2, 2, BRASS_HI)
    return c


def diagonal_plate(c, lo, hi, bands):
    """'/' plate: pixels where x + y falls in the bands (outer outline, glass rows...), clipped to [lo, hi]."""
    base = 15
    for y in range(lo, hi + 1):
        for x in range(lo, hi + 1):
            k = x + y - base
            if k in bands:
                c.set(x, y, bands[k])


def make_mirror_plate():
    c = Canvas(16, 16)
    diagonal_plate(c, 1, 14, {-2: OUT, -1: SILVER_WHITE, 0: SILVER, 1: SILVER_DARK, 2: OUT})
    # brass end caps and the centre pivot
    for x, y in ((1, 13), (2, 14), (1, 14), (13, 1), (14, 2), (14, 1)):
        c.set(x, y, BRASS_DARK)
    c.set(7, 8, BRASS)
    c.set(8, 7, BRASS_HI)
    return c


def make_mirror_cube_plate():
    c = Canvas(16, 16)
    diagonal_plate(c, 2, 13, {-1: OUT, 0: SILVER_WHITE, 1: SILVER, 2: OUT})
    return c


def preview(path, sprites):
    scale = 4
    gap = 4
    w = sum(s.w for s in sprites) + gap * (len(sprites) + 1)
    h = max(s.h for s in sprites) + gap * 2
    sheet = Canvas(w, h)
    sheet.rect(0, 0, w - 1, h - 1, (0x3A, 0x2A, 0x40, 255))
    x = gap
    for s in sprites:
        for yy in range(s.h):
            for xx in range(s.w):
                p = s.get(xx, yy)
                if p[3]:
                    sheet.set(x + xx, gap + yy, p)
        x += s.w + gap
    big = Canvas(w * scale, h * scale)
    for yy in range(h):
        for xx in range(w):
            big.rect(xx * scale, yy * scale, xx * scale + scale - 1, yy * scale + scale - 1, sheet.get(xx, yy))
    write_png(path, big)


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    out_dir = sys.argv[1]
    os.makedirs(out_dir, exist_ok=True)
    sprites = {
        "light_emitter_off": make_emitter(False),
        "light_emitter_on": make_emitter(True),
        "light_beam": make_beam(),
        "light_receiver_off": make_receiver(False),
        "light_receiver_on": make_receiver(True),
        "beacon_unlit": make_beacon(False),
        "beacon_lit_0": make_beacon(True, 0),
        "beacon_lit_1": make_beacon(True, 1),
        "beacon_lit_2": make_beacon(True, 2),
        "beacon_hang_unlit": make_hanging(False),
        "beacon_hang_lit_0": make_hanging(True, 0),
        "beacon_hang_lit_1": make_hanging(True, 1),
        "beacon_hang_lit_2": make_hanging(True, 2),
        "beacon_chain": make_chain(),
        "mirror_frame": make_mirror_frame(),
        "mirror_plate": make_mirror_plate(),
        "mirror_cube_plate": make_mirror_cube_plate(),
    }
    for name, canvas in sprites.items():
        write_png(os.path.join(out_dir, name + ".png"), canvas)
    print("wrote", len(sprites), "sprites to", out_dir)
    if len(sys.argv) > 2:
        preview(sys.argv[2], list(sprites.values()))
        print("preview:", sys.argv[2])


if __name__ == "__main__":
    main()
