"""
Generates the small scenery props for the first tutorial room (Meadow_Start).
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, dark outline like the other props. Palette is neutral so it looks fine in the grey world.

Output (transparent PNGs) in <output_dir>:
  jar.png            16x16  old clay jar (empty)
  rubble.png         16x16  small pile of rocks
  crate.png          16x16  old wooden crate
  sealed_door.png    16x32  stone slab door with no handle and no keyhole (1 x 2 units)

Usage:  python make_tutorial_props.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet; keep it outside Assets/.
"""
import os
import sys

from make_color_props import (
    Canvas, write_png, make_preview, OUTLINE,
    STONE_LIGHT, STONE_MID, STONE_DARK, STONE_DEEP,
)

CLAY_LIGHT = (0xD9, 0xA0, 0x6B, 255)
CLAY_MID = (0xB5, 0x76, 0x4A, 255)
CLAY_DARK = (0x85, 0x52, 0x34, 255)
CLAY_DEEP = (0x2E, 0x1A, 0x14, 255)
IRON = (0x55, 0x55, 0x68, 255)
IRON_LIGHT = (0x7C, 0x7C, 0x92, 255)


def make_jar():
    c = Canvas(16, 16)
    # body (a squat belly), neck and lip
    c.ellipse(7.5, 9.5, 5.6, 5.4, CLAY_MID)
    c.rect(5, 2, 10, 5, CLAY_MID)
    c.rect(4, 1, 11, 2, CLAY_LIGHT)
    # dark mouth
    c.rect(5, 1, 10, 1, CLAY_DEEP)
    # shading: light on the upper left, dark on the lower right
    for y in range(16):
        for x in range(16):
            if c.get(x, y) == CLAY_MID:
                if x <= 5 and 4 <= y <= 11 and (x + y) < 15:
                    c.set(x, y, CLAY_LIGHT)
                elif x >= 10 and y >= 8:
                    c.set(x, y, CLAY_DARK)
    # a crack and a band so it reads as old
    for (x, y) in ((8, 6), (8, 7), (9, 8), (9, 9), (10, 10)):
        c.set(x, y, CLAY_DEEP)
    c.rect(3, 6, 12, 6, CLAY_DARK)
    c.outline()
    return c


def make_rubble():
    c = Canvas(16, 16)
    # three rocks, back to front
    c.ellipse(9.5, 9.5, 4.6, 3.6, STONE_MID)
    c.ellipse(4.5, 11.5, 3.6, 3.2, STONE_LIGHT)
    c.ellipse(11.0, 12.5, 4.0, 2.6, STONE_DARK)
    c.ellipse(6.5, 13.0, 3.0, 2.2, STONE_MID)
    # highlights and cracks
    for (x, y) in ((7, 7), (8, 7), (3, 10), (4, 10), (10, 11)):
        c.set(x, y, STONE_LIGHT)
    for (x, y) in ((12, 9), (12, 10), (7, 12), (14, 13), (13, 13)):
        c.set(x, y, STONE_DEEP)
    c.outline()
    return c


WOOD_LIGHT = (0xC8, 0x95, 0x5E, 255)
WOOD_MID = (0x9A, 0x6A, 0x42, 255)
WOOD_DARK = (0x6B, 0x45, 0x2C, 255)


def make_crate():
    c = Canvas(16, 16)
    # body and top light edge
    c.rect(1, 2, 14, 15, WOOD_MID)
    c.rect(1, 2, 14, 3, WOOD_LIGHT)
    c.rect(13, 4, 14, 15, WOOD_DARK)
    # frame planks
    c.rect(1, 2, 2, 15, WOOD_DARK)
    c.rect(1, 14, 14, 15, WOOD_DARK)
    # diagonal brace
    for i in range(10):
        c.set(3 + i, 4 + i, WOOD_DARK)
        c.set(3 + i, 5 + i, WOOD_DARK)
    # nail heads
    for (x, y) in ((3, 4), (12, 4), (3, 13), (12, 13)):
        c.set(x, y, WOOD_LIGHT)
    # a chipped corner so it reads as old
    for (x, y) in ((14, 2), (14, 3), (13, 2)):
        c.set(x, y, (0, 0, 0, 0))
    c.outline()
    return c


def make_sealed_door():
    c = Canvas(16, 32)
    # frame
    c.rect(1, 1, 14, 31, STONE_DARK)
    c.rect(1, 1, 14, 2, STONE_LIGHT)
    c.rect(1, 1, 2, 31, STONE_MID)
    # slab
    c.rect(3, 4, 12, 31, STONE_MID)
    c.rect(3, 4, 12, 4, STONE_LIGHT)
    c.rect(11, 4, 12, 31, STONE_DARK)
    # centre seam
    c.rect(7, 5, 8, 31, STONE_DEEP)
    # iron bands (no handle, no keyhole: it is simply sealed)
    for y in (10, 22):
        c.rect(3, y, 12, y + 1, IRON)
        c.rect(3, y, 12, y, IRON_LIGHT)
        for x in (4, 11):
            c.set(x, y + 1, STONE_DEEP)
    # a faint engraved ring in the middle
    for (x, y) in ((6, 15), (9, 15), (5, 16), (10, 16), (5, 17), (10, 17), (6, 18), (9, 18)):
        c.set(x, y, STONE_DEEP)
    c.outline()
    return c


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out, exist_ok=True)
    sprites = [
        ("jar", make_jar()),
        ("rubble", make_rubble()),
        ("crate", make_crate()),
        ("sealed_door", make_sealed_door()),
    ]
    for name, canvas in sprites:
        write_png(os.path.join(out, name + ".png"), canvas)
        print("wrote", name + ".png", canvas.w, "x", canvas.h)
    if len(sys.argv) > 2:
        write_png(sys.argv[2], make_preview(sprites))
        print("wrote preview", sys.argv[2])


if __name__ == "__main__":
    main()
