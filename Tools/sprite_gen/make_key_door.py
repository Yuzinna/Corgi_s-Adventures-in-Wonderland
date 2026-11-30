"""
Generates the "key door" (열쇠 문) sprites: a 2x3-tile stone arch with a blue, gold-banded double door,
its open version, and the key sockets (빈 구멍 / 열쇠가 꽂힌 구멍) that KeyDoor arranges around the arch.

Palette follows the Retro props sheet (RetroProps1.png): black 1px outline, stone greys of the grey block,
gold of the DoorKey (#FFCE00 / #FF9000 / white). The door leaves are blue so the door reads as special next to the
orange room doors. Needs Pillow.

Usage:  python -B make_key_door.py <output_dir> [preview.png]
Output: key_door_closed.png (32x48), key_door_open.png (32x48), key_slot_empty.png (12x12), key_slot_filled.png (12x12),
        flame_slot_empty.png / flame_slot_filled.png (12x12, the beacon door's fire bowls: dead embers / a small flame)
"""
import os
import sys

from PIL import Image

T = (0, 0, 0, 0)
BLACK = (0x00, 0x00, 0x00, 255)

STONE = (0xA9, 0xA9, 0xA9, 255)
STONE_HI = (0xDD, 0xDD, 0xDD, 255)
STONE_SEAM = (0x8E, 0x8E, 0x8E, 255)
STONE_SH = (0x6C, 0x6C, 0x6C, 255)

GOLD = (0xFF, 0xCE, 0x00, 255)
GOLD_SH = (0xFF, 0x90, 0x00, 255)
WHITE = (0xFF, 0xFF, 0xFF, 255)

WOOD = (0x30, 0x70, 0xD8, 255)
WOOD_HI = (0x60, 0xA0, 0xF8, 255)
WOOD_SH = (0x20, 0x48, 0xA0, 255)
WOOD_DK = (0x18, 0x30, 0x70, 255)

HOLE_TOP = (0x16, 0x0C, 0x0C, 255)
HOLE = (0x28, 0x16, 0x12, 255)
GLOW_LO = (0x5C, 0x30, 0x14, 255)
GLOW_HI = (0xA8, 0x5C, 0x14, 255)

W, H = 32, 48
CX, CY = 15.5, 16.0          # arch centre
OUTER_R, INNER_R = 16.0, 10.6
INNER_X0, INNER_X1 = 5, 26   # door opening columns
INNER_BOTTOM = 43            # last door row; 44..47 is the stone step


def in_outer(x, y):
    if x < 0 or x >= W or y < 0 or y >= H:
        return False
    if y < CY:
        return (x - CX) ** 2 + (y + 0.5 - CY) ** 2 <= OUTER_R ** 2
    return True


def in_inner(x, y):
    if x < INNER_X0 or x > INNER_X1 or y < 0 or y > INNER_BOTTOM:
        return False
    if y < CY:
        return (x - CX) ** 2 + (y + 0.5 - CY) ** 2 <= INNER_R ** 2
    return True


def neighbours(x, y):
    return ((x, y - 1), (x - 1, y), (x + 1, y), (x, y + 1))


def draw_frame(px):
    """Stone arch around the opening, with seams, light from the upper left and a gold keystone."""
    for y in range(H):
        for x in range(W):
            if not in_outer(x, y) or in_inner(x, y):
                continue

            if any(not in_outer(nx, ny) for nx, ny in neighbours(x, y)) or y == H - 1:
                px[x, y] = BLACK
                continue

            if any(in_inner(nx, ny) for nx, ny in neighbours(x, y)):
                px[x, y] = BLACK
                continue

            colour = STONE
            if not in_outer(x - 1, y - 1) or not in_outer(x, y - 2) and y < CY:
                colour = STONE_HI
            elif not in_outer(x + 1, y + 1) or y >= H - 2:
                colour = STONE_SH
            px[x, y] = colour

    # side pillars: horizontal seams between blocks, stone step on top of the floor
    for y in (21, 28, 35):
        for x in list(range(1, INNER_X0 - 1)) + list(range(INNER_X1 + 2, W - 1)):
            px[x, y] = STONE_SEAM
    for x in range(1, W - 1):
        if px[x, INNER_BOTTOM + 1] != BLACK:
            px[x, INNER_BOTTOM + 1] = STONE_SEAM
        px[x, INNER_BOTTOM + 2] = STONE_HI if x < W // 2 else STONE
    # arch: radial seams between the voussoirs
    import math
    for degrees in (25, 60, 120, 155):
        a = math.radians(degrees)
        r = INNER_R + 1.2
        while r < OUTER_R - 1.0:
            x = int(round(CX + math.cos(a) * r))
            y = int(round(CY - 0.5 - math.sin(a) * r))
            if 0 <= x < W and 0 <= y < H and px[x, y] not in (BLACK, T):
                px[x, y] = STONE_SEAM
            r += 0.5

    # keystone with a gold keyhole emblem
    for y in range(1, 5):
        for x in range(13, 19):
            if px[x, y] != BLACK:
                px[x, y] = GOLD if (x, y) != (13, 1) else WHITE
    for x in range(13, 19):
        if px[x, 4] != BLACK:
            px[x, 4] = GOLD_SH
    px[15, 2] = BLACK
    px[16, 2] = BLACK
    px[15, 3] = BLACK
    px[16, 3] = BLACK


def draw_leaves(px):
    """Closed blue double door with gold straps and a gold lock plate."""
    for y in range(H):
        for x in range(W):
            if not in_inner(x, y) or px[x, y] == BLACK:
                continue

            colour = WOOD
            if (x - INNER_X0) % 4 == 3:
                colour = WOOD_SH
            if x == 15:
                colour = BLACK
            elif x == 16:
                colour = WOOD_DK
            elif x in (INNER_X0, 17) and y > 5:
                colour = WOOD_HI
            px[x, y] = colour

    # gold straps with rivets
    for band in (13, 36):
        for x in range(INNER_X0, INNER_X1 + 1):
            if not in_inner(x, band) or x in (15, 16):
                continue
            px[x, band] = GOLD
            px[x, band + 1] = GOLD_SH
            if x in (INNER_X0 + 2, 13, 18, INNER_X1 - 2):
                px[x, band] = WHITE

    # lock plate (x 12..19, y 22..31) across the split
    for y in range(22, 32):
        for x in range(12, 20):
            edge = x in (12, 19) or y in (22, 31)
            px[x, y] = BLACK if edge else GOLD
    for y in range(23, 31):
        px[18, y] = GOLD_SH
    for x in range(13, 19):
        px[x, 30] = GOLD_SH
    px[13, 23] = WHITE
    px[14, 23] = WHITE
    px[13, 24] = WHITE
    # keyhole
    for x, y in ((15, 25), (16, 25), (15, 26), (16, 26), (15, 27), (16, 27), (15, 28), (16, 28), (14, 26), (17, 26)):
        px[x, y] = BLACK


def draw_open(px):
    """Dark doorway with warm light on the floor; the leaves have swung in and show as narrow blue edges."""
    for y in range(H):
        for x in range(W):
            if not in_inner(x, y) or px[x, y] == BLACK:
                continue
            px[x, y] = HOLE_TOP if y < 12 else HOLE

    for y in range(INNER_BOTTOM - 2, INNER_BOTTOM + 1):
        for x in range(INNER_X0 + 3, INNER_X1 - 2):
            px[x, y] = GLOW_LO if y < INNER_BOTTOM else GLOW_HI

    # leaf edges (3px each side) with the gold straps
    for y in range(H):
        for x in list(range(INNER_X0, INNER_X0 + 3)) + list(range(INNER_X1 - 2, INNER_X1 + 1)):
            if not in_inner(x, y) or px[x, y] == BLACK:
                continue
            inner_edge = x in (INNER_X0 + 2, INNER_X1 - 2)
            px[x, y] = BLACK if inner_edge else (WOOD_HI if x in (INNER_X0, INNER_X1 - 1) else WOOD)
    for band in (13, 36):
        for x in (INNER_X0, INNER_X0 + 1, INNER_X1 - 1, INNER_X1):
            if in_inner(x, band):
                px[x, band] = GOLD
                px[x, band + 1] = GOLD_SH


def make_door(open_door):
    img = Image.new("RGBA", (W, H), T)
    px = img.load()
    draw_frame(px)
    if open_door:
        draw_open(px)
    else:
        draw_leaves(px)
    return img


def make_slot(filled):
    """12x12 round socket set into stone. Filled: a glowing gold key head sits in the hole."""
    size = 12
    img = Image.new("RGBA", (size, size), T)
    px = img.load()
    c = 5.5
    for y in range(size):
        for x in range(size):
            d2 = (x - c) ** 2 + (y - c) ** 2
            if d2 > 5.9 ** 2:
                continue
            if d2 > 4.9 ** 2:
                px[x, y] = BLACK
            elif d2 > 3.2 ** 2:
                if x + y < 9:
                    px[x, y] = STONE_HI
                elif x + y > 13:
                    px[x, y] = STONE_SH
                else:
                    px[x, y] = STONE
            elif d2 > 2.6 ** 2:
                px[x, y] = BLACK
            else:
                if filled:
                    px[x, y] = GOLD_SH if x + y > 12 else GOLD
                else:
                    px[x, y] = (0x2A, 0x2A, 0x2A, 255)

    if filled:
        px[4, 4] = WHITE
        px[5, 4] = WHITE
        px[4, 5] = WHITE
    else:
        px[5, 5] = (0x10, 0x10, 0x10, 255)
        px[6, 5] = (0x10, 0x10, 0x10, 255)
        px[5, 6] = (0x10, 0x10, 0x10, 255)
        px[6, 6] = (0x10, 0x10, 0x10, 255)
        px[5, 7] = (0x10, 0x10, 0x10, 255)
        px[6, 7] = (0x10, 0x10, 0x10, 255)
    return img


EMBER = (0x4A, 0x26, 0x1C, 255)
EMBER_HI = (0x6E, 0x34, 0x20, 255)
FLAME_EDGE = (0xD8, 0x38, 0x10, 255)
FLAME_MID = (0xFF, 0x90, 0x00, 255)
FLAME_CORE = (0xFF, 0xCE, 0x00, 255)
FLAME_BACK = (0x70, 0x18, 0x0C, 255)


def make_flame_slot(filled):
    """12x12 stone fire bowl for the beacon door (봉화 문의 불꽃 표시). Empty: dead embers. Filled: a small flame
    that rises out of the bowl over its rim (the bowl's top ring is left open where the flame passes)."""
    size = 12
    img = Image.new("RGBA", (size, size), T)
    px = img.load()
    c = 5.5
    for y in range(size):
        for x in range(size):
            d2 = (x - c) ** 2 + (y - c) ** 2
            if d2 > 5.9 ** 2:
                continue
            if d2 > 4.9 ** 2:
                px[x, y] = BLACK
            elif d2 > 3.2 ** 2:
                if x + y < 9:
                    px[x, y] = STONE_HI
                elif x + y > 13:
                    px[x, y] = STONE_SH
                else:
                    px[x, y] = STONE
            elif d2 > 2.6 ** 2:
                px[x, y] = BLACK
            else:
                px[x, y] = FLAME_BACK if filled else (0x2A, 0x2A, 0x2A, 255)

    if not filled:
        for x, y, col in ((4, 7, EMBER), (5, 7, EMBER_HI), (6, 7, EMBER), (7, 7, EMBER), (5, 6, EMBER), (6, 6, EMBER_HI)):
            px[x, y] = col
        return img

    # Flame: a teardrop from the bowl floor (row 8) up to a tip at row 1, over the rim.
    rows = {
        1: [(6, FLAME_EDGE)],
        2: [(5, FLAME_EDGE), (6, FLAME_MID)],
        3: [(5, FLAME_MID), (6, FLAME_MID), (7, FLAME_EDGE)],
        4: [(4, FLAME_EDGE), (5, FLAME_MID), (6, FLAME_CORE), (7, FLAME_EDGE)],
        5: [(4, FLAME_MID), (5, FLAME_CORE), (6, FLAME_CORE), (7, FLAME_MID)],
        6: [(3, FLAME_EDGE), (4, FLAME_MID), (5, FLAME_CORE), (6, WHITE), (7, FLAME_MID), (8, FLAME_EDGE)],
        7: [(3, FLAME_EDGE), (4, FLAME_MID), (5, FLAME_CORE), (6, FLAME_CORE), (7, FLAME_MID), (8, FLAME_EDGE)],
        8: [(4, FLAME_EDGE), (5, FLAME_MID), (6, FLAME_MID), (7, FLAME_EDGE)],
    }
    for y, cells in rows.items():
        for x, col in cells:
            px[x, y] = col
    # Outline the part of the flame that sticks out above the bowl so it reads on the stone.
    for (x, y) in ((6, 0), (5, 1), (7, 1), (4, 2), (7, 2), (4, 3), (8, 3)):
        if px[x, y][3] == 0 or px[x, y] in (STONE, STONE_HI, STONE_SH):
            px[x, y] = BLACK
    return img


def main(out_dir, preview=None):
    os.makedirs(out_dir, exist_ok=True)
    images = {
        "key_door_closed": make_door(False),
        "key_door_open": make_door(True),
        "key_slot_empty": make_slot(False),
        "key_slot_filled": make_slot(True),
        "flame_slot_empty": make_flame_slot(False),
        "flame_slot_filled": make_flame_slot(True),
    }
    for name, img in images.items():
        img.save(os.path.join(out_dir, name + ".png"))
    print("wrote", ", ".join(n + ".png" for n in images), "to", out_dir)

    if preview:
        scale = 8
        sheet = Image.new("RGBA", (W * 2 + 12 * 2 + 40, H), (0x40, 0x40, 0x48, 255))
        sheet.paste(images["key_door_closed"], (4, 0), images["key_door_closed"])
        sheet.paste(images["key_door_open"], (W + 12, 0), images["key_door_open"])
        sheet.paste(images["key_slot_empty"], (W * 2 + 20, 4), images["key_slot_empty"])
        sheet.paste(images["key_slot_filled"], (W * 2 + 20, 20), images["key_slot_filled"])
        sheet.paste(images["flame_slot_empty"], (W * 2 + 20, 34), images["flame_slot_empty"])
        sheet.paste(images["flame_slot_filled"], (W * 2 + 8, 34), images["flame_slot_filled"])
        sheet = sheet.resize((sheet.width * scale, sheet.height * scale), Image.NEAREST)
        sheet.save(preview)
        print("preview", preview)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out", sys.argv[2] if len(sys.argv) > 2 else None)
