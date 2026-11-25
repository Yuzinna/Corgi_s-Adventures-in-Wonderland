"""
Generates the pixel art for the cracked cave floor (CrumblingFloor): a thin floor piece that crumbles when stood on.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels. The base is a copy of the thin-floor tile of the cave tileset (RetroCave_7, the
tile at column 1 / row 3 of Assets/02_Resources/Sprites/RetroCave.png) so the piece sits flush with the real cave floor;
the cracks are drawn on top of it with the colours that tileset already uses (pure black outline, not the prop outline).

Output (transparent PNGs) in <output_dir>:
  crumble_floor_0.png   16x16  hairline crack (what the player sees while it is still solid and calm)
  crumble_floor_1.png   16x16  cracks branch out, a little purple shows in the gaps
  crumble_floor_2.png   16x16  heavily cracked, chips missing, purple glow (about to fall)
  crumble_chunk_a.png   6x5    falling rock chunk
  crumble_chunk_b.png   5x4    falling rock chunk
  crumble_chunk_c.png   4x4    falling rock chunk

Usage:  python -B make_crumbling_floor.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet; keep it outside Assets/.
"""
import os
import sys

from make_color_props import Canvas, write_png, make_preview, CLEAR

# colours of the cave tileset (RetroCave.png)
ROCK_OUT = (0x00, 0x00, 0x00, 255)      # outline, also the top and bottom row of the floor
ROCK_DEEP = (0x10, 0x10, 0x10, 255)     # deepest rock, shadows, the thinnest cracks
ROCK = (0x20, 0x20, 0x20, 255)          # rock body
ROCK_BLUE = (0x2A, 0x34, 0x3B, 255)     # blue-grey clumps
ROCK_HI = (0x4D, 0x5F, 0x6A, 255)       # highlight
PURPLE_DARK = (0x3E, 0x27, 0x3D, 255)   # purple speckle, dark side
PURPLE_LIGHT = (0x70, 0x47, 0x70, 255)  # purple speckle, light side (also the glow in the cracks)

CHARS = {
    "#": ROCK_OUT,
    ".": ROCK_DEEP,
    "o": ROCK,
    "s": ROCK_BLUE,
    "H": ROCK_HI,
    "p": PURPLE_DARK,
    "P": PURPLE_LIGHT,
    " ": CLEAR,
}

# Copy of RetroCave_7 (thin floor, 1 tile thick). Row 0 and row 15 are the black outline.
BASE_ROWS = [
    "################",
    "ssssooHHsssooHss",
    "oossoooosssoosss",
    "ooooooooooooooso",
    "ooHHssoooooooooo",
    "oossssoooooooooo",
    "ooossooooooooooo",
    "o..oooooooo.oooo",
    "o..oo..oo..ooo.o",
    "oooooooooooppooo",
    "ooooooooooppppoo",
    "ooooooooooppPPoo",
    "opoooooooooooooo",
    "pppoopppooooppoo",
    "ppPoopppPPoopppp",
    "################",
]

CLEAR_CHIP = "X"   # a point list entry with this char makes the pixel transparent (a chip missing from the edge)


def base():
    c = Canvas(16, 16)
    for y, row in enumerate(BASE_ROWS):
        assert len(row) == 16, "row %d of BASE_ROWS must be 16 chars" % y
        for x, ch in enumerate(row):
            c.set(x, y, CHARS[ch])
    return c


def apply(c, points):
    for x, y, ch in points:
        c.set(x, y, CLEAR if ch == CLEAR_CHIP else CHARS[ch])


# main crack: from the top edge, a little right of the middle, down to the bottom
MAIN_CRACK = [(6, 1), (6, 2), (7, 3), (7, 4), (8, 5), (8, 6), (7, 7), (7, 8), (8, 9), (8, 10), (9, 11), (9, 12), (9, 13)]


def make_floor(stage):
    c = base()
    if stage == 0:
        # calm: a black main crack with branches and highlight lips. Readable as "cracked floor" from a distance,
        # but no purple yet. This is what the player sees until the floor is stepped on.
        apply(c, [(x, y, "#") for x, y in MAIN_CRACK])
        apply(c, [(9, 5, "."), (10, 5, "."), (10, 6, "."), (11, 6, ".")])
        apply(c, [(6, 8, "."), (5, 8, "."), (5, 9, "."), (4, 9, ".")])
        apply(c, [(10, 11, "."), (11, 11, "."), (11, 12, ".")])
        apply(c, [(5, 3, "H"), (9, 3, "H"), (6, 6, "H"), (10, 8, "H"), (7, 12, "H"), (5, 1, "H")])
    elif stage == 1:
        # stepped on: a second crack from the top right, a horizontal link, purple starts to show in the gaps
        apply(c, [(x, y, "#") for x, y in MAIN_CRACK])
        apply(c, [(12, 1, "#"), (12, 2, "#"), (11, 3, "#"), (11, 4, "#"), (12, 5, "#"), (12, 6, "#")])
        apply(c, [(x, 7, ".") for x in range(4, 11)])
        apply(c, [(9, 5, "."), (10, 5, "."), (10, 6, "."), (11, 6, ".")])
        apply(c, [(6, 8, "."), (5, 8, "."), (5, 9, "."), (4, 9, "."), (4, 10, ".")])
        apply(c, [(10, 11, "."), (11, 11, "."), (11, 12, ".")])
        apply(c, [(8, 5, "p"), (7, 8, "p"), (8, 10, "p"), (12, 3, "p"), (9, 12, "P"), (7, 4, "P")])
        apply(c, [(5, 3, "H"), (9, 3, "H"), (6, 6, "H"), (10, 8, "H"), (7, 12, "H"), (5, 1, "H"), (13, 2, "H")])
    else:
        # wider main crack (two pixels) and a second one from the top right
        apply(c, [(x, y, "#") for x, y in MAIN_CRACK])
        apply(c, [(x + 1, y, "#") for x, y in MAIN_CRACK[2:-1]])
        apply(c, [(12, 1, "#"), (12, 2, "#"), (11, 3, "#"), (11, 4, "#"), (12, 5, "#"), (12, 6, "#"), (11, 7, "#")])
        # horizontal link and side branches
        apply(c, [(x, 7, ".") for x in range(3, 11)])
        apply(c, [(4, 8, "."), (3, 9, "."), (2, 10, "."), (10, 11, "."), (11, 12, "."), (12, 13, ".")])
        apply(c, [(3, 3, "."), (4, 4, "."), (3, 5, ".")])
        # the purple glow in the gaps: this is what tells the player it is about to fall
        apply(c, [(7, 3, "P"), (8, 4, "P"), (8, 6, "P"), (8, 8, "P"), (9, 10, "P"), (10, 12, "P"), (12, 3, "P"), (12, 5, "P"), (7, 7, "P")])
        apply(c, [(8, 3, "p"), (9, 5, "p"), (9, 8, "p"), (10, 9, "p"), (11, 5, "p")])
        # chips missing from the top and bottom edge
        apply(c, [(6, 0, CLEAR_CHIP), (7, 0, CLEAR_CHIP), (11, 15, CLEAR_CHIP), (12, 15, CLEAR_CHIP)])
        apply(c, [(5, 1, "."), (8, 1, ".")])
    return c


CHUNKS = {
    "a": ["  ##  ", " #sH# ", "#ooso#", "#oooo#", " #### "],
    "b": [" ### ", "#soo#", "#oop#", " ### "],
    "c": [" ## ", "#so#", "#oo#", " ## "],
}


def make_chunk(key):
    rows = CHUNKS[key]
    c = Canvas(len(rows[0]), len(rows))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            c.set(x, y, CHARS[ch] if ch != " " else CLEAR)
    return c


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)

    out_dir = sys.argv[1]
    preview_path = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)

    items = []
    for stage in range(3):
        items.append(("crumble_floor_%d" % stage, make_floor(stage)))
    for key in ("a", "b", "c"):
        items.append(("crumble_chunk_%s" % key, make_chunk(key)))

    for name, canvas in items:
        write_png(os.path.join(out_dir, name + ".png"), canvas)
        print("wrote %s.png %dx%d" % (name, canvas.w, canvas.h))

    if preview_path:
        write_png(preview_path, make_preview(items))
        print("preview:", preview_path)


if __name__ == "__main__":
    main()
