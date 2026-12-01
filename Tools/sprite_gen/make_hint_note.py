"""
Generates the hint note: a folded paper airplane resting on the ground, a child's crayon scribble on its wing
(progress.md 3-90). It holds a hint the corgi reads with E in the dialogue box (prefab World/HintNote, Room Builder
"힌트 쪽지"). It belongs to the toy world of the prologue (the corgi's room) and reads differently from the wooden signs.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, dark outline like the other props. Bottom row = the ground it rests on (pivot bottom centre).

Output (transparent PNGs) in <output_dir>:
  hint_plane_0.png   16x16  resting
  hint_plane_1.png   16x16  the tail lifted by a breeze (one pixel)

Usage:  python make_hint_note.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet; keep it outside Assets/.
"""
import os
import sys

from make_color_props import Canvas, write_png, make_preview, OUTLINE

PAPER_LIGHT = (0xF6, 0xF2, 0xE4, 255)
PAPER_MID = (0xD8, 0xD2, 0xC0, 255)
PAPER_DARK = (0xA9, 0xA2, 0x90, 255)
FOLD = (0x8C, 0x86, 0x78, 255)
CRAYON_RED = (0xE0, 0x5A, 0x4E, 255)
CRAYON_BLUE = (0x4E, 0x8A, 0xE0, 255)


def inside(px, py, a, b, c):
    def side(p, q, r):
        return (p[0] - r[0]) * (q[1] - r[1]) - (q[0] - r[0]) * (p[1] - r[1])

    d1, d2, d3 = side((px, py), a, b), side((px, py), b, c), side((px, py), c, a)
    return not ((d1 < 0 or d2 < 0 or d3 < 0) and (d1 > 0 or d2 > 0 or d3 > 0))


def make_plane(lifted):
    """Seen from above and a little in front: an arrowhead, nose to the left. The near wing lies on the ground
    (big, light), the far wing rises behind the fold (smaller, in shade). lifted raises the far wing tip by a pixel."""
    c = Canvas(16, 16)
    nose = (0.6, 12.4)
    tail = (14.6, 9.6)                                   # back end of the centre fold
    far_tip = (13.4, 3.6 - (1.0 if lifted else 0.0))     # far wing, raised
    near_tip = (12.6, 15.0)                              # near wing, on the ground
    for y in range(16):
        for x in range(16):
            px, py = x + 0.5, y + 0.5
            if inside(px, py, nose, tail, near_tip):
                c.set(x, y, PAPER_LIGHT)
            elif inside(px, py, nose, far_tip, tail):
                # darker towards the fold, where the far wing turns away from the light
                fold_y = nose[1] + (tail[1] - nose[1]) * (px - nose[0]) / (tail[0] - nose[0])
                c.set(x, y, PAPER_DARK if fold_y - py < 1.2 else PAPER_MID)
    # the centre fold
    for x in range(1, 15):
        fy = nose[1] + (tail[1] - nose[1]) * (x + 0.5 - nose[0]) / (tail[0] - nose[0])
        y = int(fy)
        if c.get(x, y)[3] != 0:
            c.set(x, y, FOLD)
    # a child's crayon scribble on the near wing (a red zigzag) and a blue star on the far wing
    for (x, y, color) in ((5, 13, CRAYON_RED), (6, 12, CRAYON_RED), (7, 13, CRAYON_RED), (8, 12, CRAYON_RED),
                          (9, 13, CRAYON_RED)):
        if c.get(x, y) == PAPER_LIGHT:
            c.set(x, y, color)
    star = (10, 7 - (1 if lifted else 0))
    for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
        x, y = star[0] + dx, star[1] + dy
        if c.get(x, y) in (PAPER_MID, PAPER_DARK):
            c.set(x, y, CRAYON_BLUE)
    c.outline(OUTLINE)
    return c


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    items = [("hint_plane_0", make_plane(False)), ("hint_plane_1", make_plane(True))]
    for name, canvas in items:
        write_png(os.path.join(out, name + ".png"), canvas)
        print("wrote", name + ".png", canvas.w, "x", canvas.h)
    if len(sys.argv) > 2:
        write_png(sys.argv[2], make_preview(items))
        print("preview", sys.argv[2])


if __name__ == "__main__":
    main()
