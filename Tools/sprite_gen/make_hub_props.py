"""
Generates the scenery for the hub (Hub_Village): the central trunk tile, two village huts, the hooded keeper,
the three-socket seal stele and its three lit gems.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, dark outline like the other props. Colours are natural; the world is greyed by the renderer.

Output (transparent PNGs) in <output_dir>:
  trunk.png         16x16  tileable bark (used as a tiled sprite, 1 x 1 unit per tile)
  hut_a.png         48x40  round village house, clay roof (3 x 2.5 units)
  hut_b.png         48x40  round village house, slate roof
  keeper.png        16x16  hooded keeper sitting by the fire
  stele.png         32x48  standing stone with three empty sockets (2 x 3 units)
  gem_meadow.png    8x8    lit gem (green)
  gem_cave.png      8x8    lit gem (blue)
  gem_pink.png      8x8    lit gem (pink)
  bear.png          16x16  worn teddy bear, Chapter 1 resident
  flashlight.png    16x16  dented flashlight with a worried face, Chapter 2 resident
  blanket.png       16x16  sleepy pink blanket, Chapter 3 resident
  lamp_off.png      24x40  lamp-post house of the flashlight, unlit (1.5 x 2.5 units)
  lamp_on.png       24x40  same, lit

Usage:  python -B make_hub_props.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet; keep it outside Assets/.
"""
import os
import sys

from make_color_props import (
    Canvas, write_png, make_preview, CLEAR, OUTLINE,
    STONE_LIGHT, STONE_MID, STONE_DARK, STONE_DEEP,
    GREEN_LIGHT, GREEN_MID, GREEN_DARK,
    PINK_LIGHT, PINK_MID, PINK_DARK,
    WARM_LIGHT, WARM_MID, WARM_DARK, WHITE,
)

BARK_LIGHT = (0x7A, 0x5E, 0x48, 255)
BARK_MID = (0x5E, 0x46, 0x36, 255)
BARK_DARK = (0x42, 0x30, 0x25, 255)
BARK_DEEP = (0x2B, 0x1F, 0x19, 255)
MOSS = (0x4A, 0x6B, 0x45, 255)

CLAY_LIGHT = (0xD9, 0xA0, 0x6B, 255)
CLAY_MID = (0xB5, 0x76, 0x4A, 255)
CLAY_DARK = (0x85, 0x52, 0x34, 255)
SLATE_LIGHT = (0x8E, 0x9F, 0xB8, 255)
SLATE_MID = (0x66, 0x78, 0x96, 255)
SLATE_DARK = (0x46, 0x56, 0x72, 255)
PLASTER = (0xD8, 0xC9, 0xA8, 255)
PLASTER_DARK = (0xA8, 0x98, 0x78, 255)
DOOR_DARK = (0x2B, 0x1F, 0x2E, 255)

ROBE_LIGHT = (0x6A, 0x58, 0x86, 255)
ROBE_MID = (0x4A, 0x3A, 0x66, 255)
ROBE_DARK = (0x30, 0x24, 0x48, 255)

GEM_BLUE_LIGHT = (0xB8, 0xE4, 0xFF, 255)
GEM_BLUE_MID = (0x4F, 0xA3, 0xE3, 255)
GEM_BLUE_DARK = (0x2A, 0x5F, 0xA8, 255)


def make_trunk():
    """Vertical bark grain. Every column pattern repeats with period 16, so it tiles in both directions."""
    c = Canvas(16, 16)
    for y in range(16):
        for x in range(16):
            c.set(x, y, BARK_MID)
    # broad shade bands (period 16 horizontally)
    for x in range(16):
        if x in (2, 3, 9, 10):
            for y in range(16):
                c.set(x, y, BARK_LIGHT)
        if x in (6, 13):
            for y in range(16):
                c.set(x, y, BARK_DARK)
    # grain cracks: short vertical dark runs that wrap around vertically
    cracks = ((1, 2, 5), (5, 9, 4), (8, 0, 6), (11, 6, 6), (14, 11, 4), (4, 13, 4), (12, 1, 3))
    for (x, y0, length) in cracks:
        for i in range(length):
            c.set(x, (y0 + i) % 16, BARK_DEEP)
    # moss specks
    for (x, y) in ((3, 4), (4, 4), (10, 12), (11, 12), (11, 13), (7, 8)):
        c.set(x, y, MOSS)
    return c


def make_hut(light, mid, dark):
    c = Canvas(48, 40)
    # walls first so the roof dome can overlap the top of them
    c.rect(6, 20, 41, 39, PLASTER)
    c.rect(37, 20, 41, 39, PLASTER_DARK)
    c.rect(6, 36, 41, 39, PLASTER_DARK)
    # dome roof
    c.ellipse(23.5, 20.0, 23.0, 17.5, mid)
    for y in range(40):
        for x in range(48):
            if c.get(x, y) == mid:
                if y < 12 and x < 28:
                    c.set(x, y, light)
                elif x > 33 or y > 18:
                    c.set(x, y, dark)
    # shingle rows
    for y in (8, 13, 18):
        for x in range(48):
            if c.get(x, y) in (mid, light, dark) and (x + y) % 6 < 2:
                c.set(x, y, dark)
    # eaves shadow under the roof
    c.rect(6, 21, 41, 22, PLASTER_DARK)
    # round-topped door with a warm glow inside
    c.rect(19, 28, 28, 39, DOOR_DARK)
    c.ellipse(23.5, 28.0, 5.0, 5.0, DOOR_DARK)
    c.rect(21, 30, 26, 39, WARM_DARK)
    c.ellipse(23.5, 30.0, 3.0, 3.0, WARM_DARK)
    c.rect(22, 32, 25, 39, WARM_MID)
    # step
    c.rect(17, 38, 30, 39, STONE_DARK)
    # window with a cross frame
    c.rect(9, 26, 15, 32, DOOR_DARK)
    c.rect(10, 27, 14, 31, WARM_MID)
    c.rect(12, 27, 12, 31, DOOR_DARK)
    c.rect(10, 29, 14, 29, DOOR_DARK)
    # chimney
    c.rect(33, 3, 37, 10, STONE_DARK)
    c.rect(33, 3, 37, 4, STONE_MID)
    c.outline()
    return c


def make_keeper():
    c = Canvas(16, 16)
    # robe sitting on the ground
    c.ellipse(8.0, 11.5, 6.0, 4.0, ROBE_MID)
    c.rect(2, 12, 13, 15, ROBE_MID)
    c.rect(2, 14, 13, 15, ROBE_DARK)
    # hood
    c.ellipse(8.0, 6.0, 4.0, 4.5, ROBE_MID)
    c.rect(5, 3, 7, 5, ROBE_LIGHT)
    # dark face opening with two small warm eyes
    c.ellipse(8.5, 7.0, 2.4, 2.6, ROBE_DARK)
    c.set(7, 7, WARM_LIGHT)
    c.set(10, 7, WARM_LIGHT)
    # hands held out toward the fire
    c.rect(11, 11, 13, 12, ROBE_LIGHT)
    c.set(13, 11, WARM_MID)
    c.outline()
    return c


def make_stele():
    c = Canvas(32, 48)
    # slab with a rounded top
    c.rect(3, 8, 28, 47, STONE_MID)
    c.ellipse(15.5, 9.0, 12.5, 8.0, STONE_MID)
    c.rect(3, 40, 28, 47, STONE_DARK)
    c.rect(24, 10, 28, 40, STONE_DARK)
    c.rect(5, 6, 12, 8, STONE_LIGHT)
    # base
    c.rect(1, 43, 30, 47, STONE_DARK)
    c.rect(1, 43, 30, 44, STONE_MID)
    # three empty sockets in a row
    for cx in (7, 16, 25):
        c.rect(cx - 4, 10, cx + 3, 17, STONE_DEEP)
        c.rect(cx - 3, 11, cx + 2, 16, OUTLINE)
        c.set(cx - 4, 10, STONE_MID)
        c.set(cx + 3, 10, STONE_MID)
    # carved lines below the sockets: a vine linking them
    for (x, y) in ((7, 19), (7, 20), (8, 21), (9, 22), (10, 23), (11, 24), (12, 25), (13, 26), (14, 27), (15, 28), (16, 29),
                   (25, 19), (25, 20), (24, 21), (23, 22), (22, 23), (21, 24), (20, 25), (19, 26), (18, 27), (17, 28),
                   (16, 30), (16, 31), (16, 32), (16, 33), (15, 34), (17, 34), (14, 35), (18, 35)):
        c.set(x, y, STONE_DEEP)
    c.outline()
    return c


def make_gem(light, mid, dark):
    c = Canvas(8, 8)
    c.ellipse(3.5, 3.5, 3.0, 3.0, mid)
    c.rect(1, 4, 6, 6, dark)
    c.set(2, 1, light)
    c.set(3, 1, light)
    c.set(2, 2, light)
    c.outline()
    return c


BEAR_LIGHT = (0xE3, 0xB7, 0x87, 255)
BEAR_MID = (0xB8, 0x81, 0x4F, 255)
BEAR_DARK = (0x7A, 0x4F, 0x2E, 255)
PATCH = (0x6F, 0xA8, 0xDC, 255)

FLASH_BODY = (0x6B, 0x7C, 0x9C, 255)
FLASH_LIGHT = (0xA4, 0xB4, 0xD0, 255)
FLASH_DARK = (0x3E, 0x4A, 0x66, 255)
GLASS_OFF = (0x2A, 0x2A, 0x3A, 255)


def make_bear():
    """Worn teddy bear (Chapter 1 resident): one button eye, a blue patch on the belly."""
    c = Canvas(16, 16)
    # ears
    c.ellipse(4.0, 3.2, 2.3, 2.3, BEAR_MID)
    c.ellipse(11.5, 3.2, 2.3, 2.3, BEAR_MID)
    c.set(4, 3, BEAR_LIGHT)
    c.set(11, 3, BEAR_LIGHT)
    # body and feet
    c.ellipse(8.0, 12.2, 5.2, 3.6, BEAR_MID)
    c.ellipse(8.0, 12.6, 3.2, 2.4, BEAR_LIGHT)
    c.rect(3, 14, 6, 15, BEAR_DARK)
    c.rect(9, 14, 12, 15, BEAR_DARK)
    # arms
    c.ellipse(2.8, 11.6, 1.6, 2.0, BEAR_MID)
    c.ellipse(13.2, 11.6, 1.6, 2.0, BEAR_MID)
    # head
    c.ellipse(8.0, 6.6, 5.4, 4.4, BEAR_MID)
    c.ellipse(8.0, 8.2, 2.7, 1.9, BEAR_LIGHT)
    c.rect(7, 7, 8, 7, BEAR_DARK)
    # eyes: a plain one and a button
    c.set(10, 5, BEAR_DARK)
    c.rect(5, 4, 6, 5, STONE_LIGHT)
    c.set(6, 5, BEAR_DARK)
    c.set(5, 4, WHITE)
    # blue patch with stitches on the belly
    c.rect(9, 11, 11, 13, PATCH)
    for (x, y) in ((9, 11), (11, 13)):
        c.set(x, y, BEAR_DARK)
    c.outline()
    return c


def make_flashlight():
    """Dented flashlight with a worried face (Chapter 2 resident). Stands upright, lens on top."""
    c = Canvas(16, 16)
    # lens and head (wider than the body)
    c.rect(3, 1, 12, 2, WARM_MID)
    c.rect(4, 1, 6, 1, WARM_LIGHT)
    c.rect(3, 3, 12, 5, FLASH_LIGHT)
    c.rect(3, 4, 12, 5, FLASH_BODY)
    # body
    c.rect(4, 6, 11, 14, FLASH_BODY)
    c.rect(4, 6, 5, 14, FLASH_LIGHT)
    c.rect(10, 6, 11, 14, FLASH_DARK)
    c.rect(4, 14, 11, 15, FLASH_DARK)
    # dent and switch
    c.set(10, 8, FLASH_DARK)
    c.set(10, 9, FLASH_DARK)
    c.rect(12, 8, 13, 9, STONE_MID)
    # face: wide worried eyes and a small wobbly mouth
    c.rect(6, 8, 7, 9, WHITE)
    c.rect(9, 8, 10, 9, WHITE)
    c.set(7, 9, OUTLINE)
    c.set(10, 9, OUTLINE)
    c.set(6, 7, FLASH_DARK)
    c.set(10, 7, FLASH_DARK)
    c.set(7, 11, FLASH_DARK)
    c.set(8, 12, FLASH_DARK)
    c.set(9, 11, FLASH_DARK)
    c.outline()
    return c


def make_blanket():
    """Soft pink blanket creature, half asleep (Chapter 3 resident)."""
    c = Canvas(16, 16)
    c.ellipse(8.0, 8.0, 6.2, 6.0, PINK_MID)
    c.rect(2, 8, 13, 13, PINK_MID)
    # scalloped hem
    for x in range(2, 14):
        c.set(x, 14, PINK_DARK if x % 3 else PINK_MID)
    c.rect(2, 13, 13, 13, PINK_DARK)
    # fabric stripes and a folded corner
    for x in range(3, 13):
        c.set(x, 10, PINK_LIGHT)
        c.set(x, 12, PINK_LIGHT)
    c.rect(3, 3, 5, 3, PINK_LIGHT)
    c.rect(2, 4, 4, 4, PINK_LIGHT)
    # sleepy closed eyes and blush
    c.rect(5, 7, 6, 7, OUTLINE)
    c.rect(9, 7, 10, 7, OUTLINE)
    c.set(4, 8, PINK_LIGHT)
    c.set(11, 8, PINK_LIGHT)
    c.outline()
    return c


def make_lamp(lit):
    """Lamp-post house for the flashlight: stone base with a round door, pole and a lantern on top (24x40)."""
    c = Canvas(24, 40)
    # base house
    c.rect(4, 29, 19, 39, STONE_MID)
    c.rect(4, 29, 19, 30, STONE_LIGHT)
    c.rect(16, 31, 19, 39, STONE_DARK)
    c.rect(4, 37, 19, 39, STONE_DARK)
    c.rect(10, 33, 13, 39, OUTLINE)
    c.ellipse(11.5, 33.0, 2.5, 2.5, OUTLINE)
    # pole and a small bracket
    c.rect(11, 10, 12, 28, FLASH_DARK)
    c.rect(9, 26, 14, 27, FLASH_DARK)
    # lantern
    c.rect(6, 1, 17, 2, FLASH_DARK)
    c.rect(8, 0, 15, 0, FLASH_DARK)
    c.rect(6, 3, 17, 10, FLASH_DARK)
    glass = WARM_MID if lit else GLASS_OFF
    c.rect(7, 4, 16, 9, glass)
    if lit:
        c.rect(9, 5, 14, 8, WARM_LIGHT)
        c.rect(7, 4, 16, 4, WARM_DARK)
    else:
        c.set(8, 5, FLASH_BODY)
        c.set(9, 5, FLASH_BODY)
    c.rect(6, 11, 17, 11, FLASH_DARK)
    c.outline()
    return c


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out, exist_ok=True)
    sprites = [
        ("trunk", make_trunk()),
        ("hut_a", make_hut(CLAY_LIGHT, CLAY_MID, CLAY_DARK)),
        ("hut_b", make_hut(SLATE_LIGHT, SLATE_MID, SLATE_DARK)),
        ("keeper", make_keeper()),
        ("stele", make_stele()),
        ("gem_meadow", make_gem(GREEN_LIGHT, GREEN_MID, GREEN_DARK)),
        ("gem_cave", make_gem(GEM_BLUE_LIGHT, GEM_BLUE_MID, GEM_BLUE_DARK)),
        ("gem_pink", make_gem(PINK_LIGHT, PINK_MID, PINK_DARK)),
        ("bear", make_bear()),
        ("flashlight", make_flashlight()),
        ("blanket", make_blanket()),
        ("lamp_off", make_lamp(False)),
        ("lamp_on", make_lamp(True)),
    ]
    for name, canvas in sprites:
        write_png(os.path.join(out, name + ".png"), canvas)
        print("wrote", name + ".png", canvas.w, "x", canvas.h)
    if len(sys.argv) > 2:
        write_png(sys.argv[2], make_preview(sprites))
        print("wrote preview", sys.argv[2])


if __name__ == "__main__":
    main()
