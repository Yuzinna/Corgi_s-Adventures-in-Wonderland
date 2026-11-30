"""
Generates the pixel art for the light-beam devices and the beacon (분홍 산맥):
  - light emitter (빛 대포, LaserEmitter): an iron block with a brass rim and a round lens facing right (+x).
  - light beam (빛줄기, Laser): a warm gold beam, tiled along x. Gold so it never reads as the cyan electric barrier.
  - light receiver (빛 받이, LaserReceiver): an iron frame holding a pink crystal that turns gold while a beam hits it.
  - beacon (봉화, Beacon): an iron brazier with logs. Standing (on a tripod) and hanging (basket + chain).
  - door beacon (문 봉화): the beacons that open the beacon door (봉화 문). A stone pillar with a gold crown bowl and the door's
    flame mark carved in it (lit with the door), standing and hanging (gold chain), so they read as special next to plain beacons.
  - mirrors (LaserMirror): the rotating mirror (회전 거울) is an iron ring that stays put plus a silver plate drawn as '/'
    that the game turns 90 degrees at a time; the mirror cube (거울 상자) gets a thinner '/' plate laid over the cube sprite.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, light from the upper left. Iron and brass match the pressure plate and the iron gate.

Output (transparent PNGs) in <output_dir>:
  light_emitter_off.png, light_emitter_on.png        16x16  pivot centre, lens on the right edge
  light_beam.png                                      16x16  pivot left-centre, tiles along x (beam rows 6..9)
  light_beam_wave_0..3.png                            16x16  same, the shimmer frames (glow rows 4..11 swell in a moving wave)
  light_receiver_off.png, light_receiver_on.png      16x16  pivot centre
  beacon_unlit.png, beacon_lit_0..2.png               16x24  pivot bottom-centre (stands on the floor top)
  beacon_hang_unlit.png, beacon_hang_lit_0..2.png     16x16  pivot centre (basket; the chain hangs above it)
  beacon_chain.png                                    16x16  pivot centre, tiles along y
  mirror_frame.png                                    16x16  pivot centre (rotating mirror ring, does not turn)
  mirror_plate.png                                    16x16  pivot centre ('/' plate; rotated -90 for '')
  mirror_cube_plate.png                               16x16  pivot centre ('/' plate over a cube, inside its 1 px rim)
  door_beacon_unlit.png, door_beacon_lit_0..2.png     24x40  pivot bottom-centre (문 봉화: the beacon door's key beacon)
  door_beacon_hang_unlit.png, door_beacon_hang_lit_0..2.png  24x32  pivot centre (bowl rim 1 px under it, ring 1 tile above)
  door_beacon_chain.png                               16x16  pivot centre, gold, tiles along y

Usage:  python -B make_light_beam.py <output_dir> [preview_png]
  preview_png (optional) is a 4x sheet of every sprite; keep it outside Assets/.
"""
import math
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


BEAM_WAVE_FRAMES = 4


def make_beam_wave(frame):
    """One frame of the shimmering beam (LightBeamShimmer): the rows of make_beam, but the soft outer glow swells and
    thins in a wave (period 16 px, so the tile still repeats seamlessly) that moves 4 px forward (+x) per frame.
    Top and bottom are half a period apart, so the beam seems to sway a little. Two motes ride the wave crests."""
    c = Canvas(16, 16)
    phase = frame * 4
    for x in range(16):
        top = math.sin(2 * math.pi * (x - phase) / 16.0)
        bottom = -top
        c.set(x, 7, GOLD_WHITE)
        c.set(x, 8, GOLD_WHITE)
        c.set(x, 6, GOLD_LIGHT if top > 0.7 else GOLD)
        c.set(x, 9, GOLD_LIGHT if bottom > 0.7 else GOLD)
        if top > -0.35:
            c.set(x, 5, with_alpha(GOLD_DEEP, 110))
        if top > 0.55:
            c.set(x, 4, with_alpha(GOLD_DEEP, 55))
        if bottom > -0.35:
            c.set(x, 10, with_alpha(GOLD_DEEP, 110))
        if bottom > 0.55:
            c.set(x, 11, with_alpha(GOLD_DEEP, 55))
    c.set((4 + phase) % 16, 4, with_alpha(GOLD_LIGHT, 170))
    c.set((12 + phase) % 16, 11, with_alpha(GOLD_LIGHT, 170))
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


# ------------------------------------------------------------------ door beacon (문 봉화: 봉화 문의 열쇠)
# The beacons that open the beacon door must read as special at a glance, even in the grey world:
# a bigger silhouette (stone pillar on a plinth, 1.5 tiles wide), a gold crown bowl with horns, and the door's own
# flame mark (the 12x12 fire bowl of make_key_door.py) carved into the stone. The mark gets its small flame when the
# beacon burns, exactly like the bowl on the door. Stone and gold are the key door's colours.

STONE_HI = (0xDD, 0xDD, 0xDD, 255)
STONE = (0xA9, 0xA9, 0xA9, 255)
STONE_SEAM = (0x8E, 0x8E, 0x8E, 255)
STONE_SH = (0x6C, 0x6C, 0x6C, 255)

CROWN_HI = (0xFF, 0xF0, 0x9A, 255)
CROWN = (0xFF, 0xCE, 0x00, 255)
CROWN_SH = (0xFF, 0x90, 0x00, 255)
CROWN_DK = (0xA8, 0x50, 0x00, 255)

MARK_BLACK = (0x00, 0x00, 0x00, 255)
MARK_HOLE = (0x2A, 0x2A, 0x2A, 255)
MARK_EMBER = (0x4A, 0x26, 0x1C, 255)
MARK_EMBER_HI = (0x6E, 0x34, 0x20, 255)
MARK_EDGE = (0xD8, 0x38, 0x10, 255)
MARK_MID = (0xFF, 0x90, 0x00, 255)
MARK_CORE = (0xFF, 0xCE, 0x00, 255)
MARK_BACK = (0x70, 0x18, 0x0C, 255)
MARK_WHITE = (0xFF, 0xFF, 0xFF, 255)


def flame_mark(c, ox, oy, filled):
    """The beacon door's flame mark at (ox, oy), 12x12: same pixels as make_key_door.make_flame_slot."""
    cc = 5.5
    for y in range(12):
        for x in range(12):
            d2 = (x - cc) ** 2 + (y - cc) ** 2
            if d2 > 5.9 ** 2:
                continue
            if d2 > 4.9 ** 2:
                col = MARK_BLACK
            elif d2 > 3.2 ** 2:
                col = STONE_HI if x + y < 9 else (STONE_SH if x + y > 13 else STONE)
            elif d2 > 2.6 ** 2:
                col = MARK_BLACK
            else:
                col = MARK_BACK if filled else MARK_HOLE
            c.set(ox + x, oy + y, col)
    if not filled:
        for x, y, col in ((4, 7, MARK_EMBER), (5, 7, MARK_EMBER_HI), (6, 7, MARK_EMBER), (7, 7, MARK_EMBER),
                          (5, 6, MARK_EMBER), (6, 6, MARK_EMBER_HI)):
            c.set(ox + x, oy + y, col)
        return
    rows = {
        1: [(6, MARK_EDGE)],
        2: [(5, MARK_EDGE), (6, MARK_MID)],
        3: [(5, MARK_MID), (6, MARK_MID), (7, MARK_EDGE)],
        4: [(4, MARK_EDGE), (5, MARK_MID), (6, MARK_CORE), (7, MARK_EDGE)],
        5: [(4, MARK_MID), (5, MARK_CORE), (6, MARK_CORE), (7, MARK_MID)],
        6: [(3, MARK_EDGE), (4, MARK_MID), (5, MARK_CORE), (6, MARK_WHITE), (7, MARK_MID), (8, MARK_EDGE)],
        7: [(3, MARK_EDGE), (4, MARK_MID), (5, MARK_CORE), (6, MARK_CORE), (7, MARK_MID), (8, MARK_EDGE)],
        8: [(4, MARK_EDGE), (5, MARK_MID), (6, MARK_MID), (7, MARK_EDGE)],
    }
    for y, cells in rows.items():
        for x, col in cells:
            c.set(ox + x, oy + y, col)
    for x, y in ((6, 0), (5, 1), (7, 1), (4, 2), (7, 2), (4, 3), (8, 3)):
        if c.get(ox + x, oy + y) in (CLEAR, STONE, STONE_HI, STONE_SH, STONE_SEAM):
            c.set(ox + x, oy + y, MARK_BLACK)


# five tongues over the 16 px bowl, symmetric about x = 11.5; heights per frame (the middle one is the tallest)
DOOR_TONGUES = ((4, 5), (7, 8), (11, 12), (15, 16), (18, 19))
DOOR_TONGUE_HEIGHTS = ((6, 9, 12, 8, 5), (7, 10, 11, 7, 4), (5, 8, 12, 10, 6))


def big_flame(c, base_y, frame):
    """Wide flame for the door beacon's bowl: five tongues standing on base_y, tips leaning by frame."""
    heights = DOOR_TONGUE_HEIGHTS[frame % 3]
    sway = (0, 1, -1)[frame % 3]
    for (xa, xb), h in zip(DOOR_TONGUES, heights):
        for k in range(h):
            y = base_y - k
            colour = FIRE_RED if k == h - 1 else (FIRE_ORANGE if k > h * 0.5 else FIRE_YELLOW)
            if k >= h * 0.6:
                lean = sway if sway != 0 else (-1 if xa < 11 else 1)
                c.set(xa if lean < 0 else xb, y, colour)
            else:
                c.rect(xa, y, xb, y, colour)
    for k in range(6):                               # one teardrop fire body joining the tongues
        hw = 6 - k
        c.rect(12 - hw, base_y - k, 11 + hw, base_y - k, FIRE_ORANGE)
        if hw > 1:
            c.rect(13 - hw, base_y - k, 10 + hw, base_y - k, FIRE_YELLOW)
    c.rect(10, base_y - 3, 13, base_y, FIRE_WHITE)   # white-hot core
    c.rect(11, base_y - 5, 12, base_y - 4, FIRE_WHITE)


def crown_bowl(c, rim):
    """Gold crown bowl, 22 px wide, rim at row `rim`, three rows deep."""
    c.rect(1, rim, 22, rim, CROWN_HI)
    c.rect(1, rim + 1, 22, rim + 1, CROWN)
    c.rect(2, rim + 2, 21, rim + 2, CROWN_SH)
    c.rect(3, rim + 3, 20, rim + 3, CROWN_DK)
    for x in (5, 11, 12, 18):                        # studs on the band
        c.set(x, rim + 1, CROWN_SH)
        c.set(x, rim + 2, CROWN_DK)
    c.set(1, rim, CROWN)
    c.set(22, rim + 1, CROWN_SH)


def bowl_fuel(c, rim, lit):
    """Logs (unlit: ash) or glowing embers on the bowl rim, rows rim-2 .. rim-1."""
    c.rect(4, rim - 1, 19, rim - 1, WOOD_DARK)
    c.rect(6, rim - 2, 17, rim - 2, WOOD)
    c.rect(7, rim - 2, 9, rim - 2, WOOD_HI)
    c.rect(14, rim - 2, 15, rim - 2, WOOD_HI)
    if lit:
        c.rect(6, rim - 1, 17, rim - 1, FIRE_ORANGE)
        c.rect(10, rim - 2, 13, rim - 2, FIRE_YELLOW)
    else:
        for x, y in ((8, rim - 1), (12, rim - 1), (15, rim - 1), (10, rim - 2)):
            c.set(x, y, ASH)


def make_door_beacon(lit, frame=0):
    """Standing door beacon, 24x40 (1.5 x 2.5 tiles): flame rows 0..11, horns rows 9..12, crown bowl rim row 13,
    neck row 17, gold capital rows 18..19, stone pillar rows 20..34 with the flame mark (rows 21..32), plinth rows 35..38,
    floor line under row 39 (pivot bottom-centre)."""
    c = Canvas(24, 40)
    rim = 13
    d = 4
    # plinth: two steps
    c.rect(1, 33 + d, 22, 34 + d, STONE)
    c.rect(1, 33 + d, 22, 33 + d, STONE_HI)
    c.rect(20, 33 + d, 22, 34 + d, STONE_SH)
    c.rect(1, 34 + d, 22, 34 + d, STONE_SH)
    c.rect(3, 31 + d, 20, 32 + d, STONE)
    c.rect(3, 31 + d, 20, 31 + d, STONE_HI)
    c.rect(19, 31 + d, 20, 32 + d, STONE_SH)
    # pillar
    c.rect(5, 16 + d, 18, 30 + d, STONE)
    c.rect(5, 16 + d, 5, 30 + d, STONE_HI)
    c.rect(17, 16 + d, 18, 30 + d, STONE_SH)
    c.rect(6, 30 + d, 16, 30 + d, STONE_SEAM)
    flame_mark(c, 6, 17 + d, lit)
    for x, y in ((6, 17), (17, 17), (6, 28), (17, 28)):   # gold studs in the mark's corners
        c.set(x, y + d, CROWN)
    # gold capital and the neck under the bowl
    c.rect(4, 14 + d, 19, 14 + d, CROWN)
    c.rect(4, 15 + d, 19, 15 + d, CROWN_SH)
    c.set(4, 14 + d, CROWN_HI)
    c.rect(6, 13 + d, 17, 13 + d, STONE_SH)
    crown_bowl(c, rim)
    # horns at both ends of the rim
    for x0, tip in ((1, 1), (21, 22)):
        c.rect(x0, rim - 3, x0 + 1, rim - 1, CROWN)
        c.set(x0, rim - 3 if x0 == 1 else rim - 2, CROWN_HI)
        c.set(tip, rim - 4, CROWN)
    bowl_fuel(c, rim, lit)
    c.outline(OUT)
    if lit:
        big_flame(c, rim - 2, frame)
    return c




def make_door_beacon_hanging(lit, frame=0):
    """Hanging door beacon, 24x32 (pivot centre): ring rows 0..2 (the chain hooks on at the top, 1 tile above the
    transform), gold bail, flame rows 4..15, crown bowl rim row 17 (1 px under the transform like the plain hanging
    beacon), flame mark medallion rows 20..31 under the bowl."""
    c = Canvas(24, 32)
    rim = 17
    flame_mark(c, 6, rim + 3, lit)
    crown_bowl(c, rim)
    bowl_fuel(c, rim, lit)
    c.outline(OUT)
    # bail: a thin gold arch from rim to rim up to the ring (no outline so it stays light)
    for y in range(1, rim - 1):
        for x in range(24):
            d = ((x - 11.5) / 10.2) ** 2 + ((y - (rim - 1)) / (rim - 2.2)) ** 2
            if 0.84 <= d <= 1.0 and c.get(x, y) == CLEAR:
                c.set(x, y, CROWN_SH if x < 12 else CROWN_DK)
    # ring
    c.rect(10, 0, 13, 0, CROWN)
    c.rect(10, 2, 13, 2, CROWN_SH)
    c.set(10, 1, CROWN)
    c.set(13, 1, CROWN_SH)
    c.rect(11, 1, 12, 1, OUT)
    if lit:
        big_flame(c, rim - 2, frame)
    return c


def make_door_chain():
    """Gold chain for the hanging door beacon (same links as make_chain)."""
    c = Canvas(16, 16)
    for top in (0, 8):
        c.rect(6, top, 9, top, CROWN_DK)
        c.rect(6, top + 5, 9, top + 5, CROWN_DK)
        c.rect(6, top + 1, 6, top + 4, CROWN)
        c.rect(9, top + 1, 9, top + 4, CROWN_SH)
        c.set(6, top + 1, CROWN_HI)
        c.rect(7, top + 5, 8, top + 7, CROWN_SH)
        c.set(7, top + 6, CROWN)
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
        "light_beam_wave_0": make_beam_wave(0),
        "light_beam_wave_1": make_beam_wave(1),
        "light_beam_wave_2": make_beam_wave(2),
        "light_beam_wave_3": make_beam_wave(3),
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
        "door_beacon_unlit": make_door_beacon(False),
        "door_beacon_lit_0": make_door_beacon(True, 0),
        "door_beacon_lit_1": make_door_beacon(True, 1),
        "door_beacon_lit_2": make_door_beacon(True, 2),
        "door_beacon_hang_unlit": make_door_beacon_hanging(False),
        "door_beacon_hang_lit_0": make_door_beacon_hanging(True, 0),
        "door_beacon_hang_lit_1": make_door_beacon_hanging(True, 1),
        "door_beacon_hang_lit_2": make_door_beacon_hanging(True, 2),
        "door_beacon_chain": make_door_chain(),
    }
    for name, canvas in sprites.items():
        write_png(os.path.join(out_dir, name + ".png"), canvas)
    print("wrote", len(sprites), "sprites to", out_dir)
    if len(sys.argv) > 2:
        preview(sys.argv[2], list(sprites.values()))
        print("preview:", sys.argv[2])


if __name__ == "__main__":
    main()
