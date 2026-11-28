"""
Generates the lost villagers (hidden collectible NPCs that go back to the hub when found).
Seven of the ten villagers are drawn here; the other three reuse the Retro pack sprites
(RetroGhost, RetroSpacemanIdle, RetroSwordsman idle frames), so the style follows that pack:
pure black 1 px outline, one flat base colour with one shadow and one highlight tone, tiny black eyes,
pink cheeks. 24x24 px per frame, 16 px per unit (1.5 units), feet on the bottom row, facing right.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.

Output (transparent PNGs) in <output_dir>:
  villager_duck_0..2.png     rubber duck          (idle, squash, blink)
  villager_robot_0..2.png    wind-up robot        (key turns, antenna blinks)
  villager_dice_0..2.png     die with a face      (idle, squash, blink)
  villager_sock_0..2.png     odd sock puppet      (sways left / right, blink)
  villager_dino_0..2.png     dinosaur plush       (idle, roar, blink)
  villager_crayon_0..2.png   crayon               (idle, squash, blink)
  villager_yarn_0..2.png     ball of yarn         (strand wiggles, blink)

Usage:  python -B make_villagers.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet; keep it outside Assets/.
"""
import os
import sys

from make_color_props import Canvas, write_png, make_preview, CLEAR

OUT = (0x00, 0x00, 0x00, 255)
WHITE = (0xFF, 0xFF, 0xFF, 255)
BLUSH = (0xFB, 0xBB, 0xBB, 255)

YELLOW = (0xFF, 0xD8, 0x00, 255)
YELLOW_SHADE = (0xFF, 0xBE, 0x00, 255)
YELLOW_LIGHT = (0xFF, 0xF5, 0x95, 255)
ORANGE = (0xF9, 0xA4, 0x30, 255)
ORANGE_DARK = (0xD9, 0x77, 0x1A, 255)

GREY_LIGHT = (0xEE, 0xEE, 0xEE, 255)
GREY = (0xC7, 0xC7, 0xC7, 255)
GREY_MID = (0x8E, 0x8E, 0x8E, 255)
GREY_DARK = (0x54, 0x54, 0x54, 255)
SCREEN = (0x23, 0x2B, 0x3B, 255)
CYAN = (0x00, 0xA6, 0xF9, 255)
CYAN_DARK = (0x00, 0x74, 0xAE, 255)
BRASS = (0xFF, 0xCE, 0x15, 255)
BRASS_DARK = (0xF2, 0xA2, 0x17, 255)
RED = (0xF0, 0x46, 0x4E, 255)
RED_DARK = (0xB0, 0x2A, 0x36, 255)
RED_LIGHT = (0xFF, 0x8C, 0x8C, 255)

GREEN = (0x5B, 0xCB, 0x5A, 255)
GREEN_SHADE = (0x3A, 0x9A, 0x44, 255)
GREEN_DARK = (0x24, 0x6E, 0x32, 255)
GREEN_LIGHT = (0x9C, 0xE8, 0x8A, 255)
BELLY = (0xE4, 0xF5, 0x9A, 255)

PAPER = (0xF7, 0xF3, 0xE3, 255)
PAPER_SHADE = (0xD9, 0xD2, 0xB8, 255)

PINK = (0xF2, 0x77, 0xB5, 255)
PINK_SHADE = (0xC7, 0x4A, 0x8C, 255)
PINK_LIGHT = (0xFF, 0xB3, 0xD9, 255)
WOOD = (0xC9, 0x8E, 0x62, 255)
WOOD_DARK = (0x8A, 0x5A, 0x3C, 255)

SIZE = 24


# ---------------------------------------------------------------- helpers

def new():
    return Canvas(SIZE, SIZE)


def line(c, x0, y0, x1, y1, color):
    """Bresenham line, inclusive."""
    dx = abs(x1 - x0)
    dy = -abs(y1 - y0)
    sx = 1 if x0 < x1 else -1
    sy = 1 if y0 < y1 else -1
    err = dx + dy
    while True:
        c.set(x0, y0, color)
        if x0 == x1 and y0 == y1:
            return
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def shade_bottom_right(c, base, shade, inset=1):
    """Recolours base pixels that touch transparency on the right or bottom with the shade tone (rim shadow)."""
    marks = []
    for y in range(c.h):
        for x in range(c.w):
            if c.px[y][x] != base:
                continue
            for dx, dy in ((inset, 0), (0, inset)):
                if c.get(x + dx, y + dy)[3] == 0:
                    marks.append((x, y))
                    break
    for x, y in marks:
        c.set(x, y, shade)


def eye(c, x, y, closed=False):
    """Retro style eye: 1 px wide, 2 px tall. Closed: a short dash one row lower."""
    if closed:
        c.set(x, y + 1, OUT)
        c.set(x + 1, y + 1, OUT)
    else:
        c.set(x, y, OUT)
        c.set(x, y + 1, OUT)


def drop(c, n):
    """Moves the whole picture n px down (squash frames keep the feet on the bottom row by drawing shorter instead)."""
    d = new()
    for y in range(c.h):
        for x in range(c.w):
            if c.px[y][x][3] != 0:
                d.set(x, y + n, c.px[y][x])
    return d


# ---------------------------------------------------------------- rubber duck

def make_duck(frame):
    c = new()
    s = 1 if frame == 1 else 0  # squash
    # tail (left, pointing up)
    c.rect(3, 12 + s, 5, 15, YELLOW)
    c.set(3, 11 + s, YELLOW)
    # body
    c.ellipse(11.5, 17.5, 8.6, 4.8 - s * 0.5, YELLOW)
    # head
    c.ellipse(14.5, 9.5 + s, 4.8, 4.6, YELLOW)
    # beak
    c.rect(19, 10 + s, 21, 11 + s, ORANGE)
    c.rect(19, 12 + s, 20, 12 + s, ORANGE_DARK)
    shade_bottom_right(c, YELLOW, YELLOW_SHADE)
    # wing
    for x, y in ((8, 16), (9, 16), (10, 16), (11, 17), (7, 17), (8, 18), (9, 18), (10, 18)):
        c.set(x, y + s, YELLOW_SHADE)
    # highlights
    c.set(12, 6 + s, YELLOW_LIGHT)
    c.set(13, 6 + s, YELLOW_LIGHT)
    c.set(11, 7 + s, YELLOW_LIGHT)
    c.rect(6, 14 + s, 7, 14 + s, YELLOW_LIGHT)
    # face
    eye(c, 16, 8 + s, closed=(frame == 2))
    c.set(17, 11 + s, BLUSH)
    c.set(15, 11 + s, BLUSH)
    c.outline(OUT)
    return c


# ---------------------------------------------------------------- wind-up robot

def make_robot(frame):
    c = new()
    # legs
    c.rect(8, 20, 9, 22, GREY_DARK)
    c.rect(14, 20, 15, 22, GREY_DARK)
    # body
    c.rect(6, 13, 17, 19, GREY)
    c.rect(9, 15, 14, 17, GREY_MID)  # chest plate
    c.set(10, 16, RED if frame != 1 else RED_DARK)
    c.set(13, 16, CYAN)
    # head
    c.rect(5, 4, 18, 12, GREY)
    c.rect(7, 6, 16, 10, SCREEN)
    # antenna (light blinks)
    c.rect(11, 1, 12, 3, GREY_DARK)
    c.rect(10, 0, 13, 1, RED if frame != 1 else RED_DARK)
    c.set(10, 0, RED_LIGHT if frame != 1 else RED)
    # wind-up key on the back (left), turns between frames
    c.rect(2, 15, 5, 16, BRASS_DARK)
    if frame == 1:
        c.rect(1, 12, 2, 19, BRASS)
        c.set(1, 12, BRASS_DARK)
        c.set(1, 19, BRASS_DARK)
    else:
        c.rect(0, 14, 3, 17, BRASS)
        c.rect(0, 15, 0, 16, BRASS_DARK)
    shade_bottom_right(c, GREY, GREY_MID)
    # highlights
    c.rect(6, 5, 8, 5, GREY_LIGHT)
    c.set(6, 6, GREY_LIGHT)
    c.rect(7, 14, 8, 14, GREY_LIGHT)
    # face on the screen
    blink = frame == 2
    if blink:
        c.rect(10, 8, 11, 8, CYAN)
        c.rect(14, 8, 15, 8, CYAN)
    else:
        c.rect(10, 7, 11, 8, CYAN)
        c.rect(14, 7, 15, 8, CYAN)
        c.set(10, 7, WHITE)
        c.set(14, 7, WHITE)
    c.set(12, 10, CYAN_DARK)
    c.set(13, 10, CYAN_DARK)
    c.outline(OUT)
    return c


# ---------------------------------------------------------------- die

def make_dice(frame):
    c = new()
    s = 1 if frame == 1 else 0
    top = 6 + s
    # feet
    c.rect(7, 21, 9, 22, GREY_DARK)
    c.rect(14, 21, 16, 22, GREY_DARK)
    # top face (lighter) and right side face (shade)
    c.rect(6, top, 16, top + 2, GREY_LIGHT)
    c.rect(5, top + 3, 16, 20, WHITE)
    c.rect(17, top + 1, 19, 19, GREY)
    c.set(17, top, GREY_LIGHT)
    c.set(18, top + 1, GREY)
    c.set(19, top + 1, CLEAR)
    c.rect(18, 20, 19, 20, CLEAR)
    c.set(17, 20, GREY)
    # pips: top face (three) and side face (two)
    c.set(8, top + 1, GREY_DARK)
    c.set(11, top + 1, GREY_DARK)
    c.set(14, top + 1, GREY_DARK)
    c.set(18, top + 5, GREY_DARK)
    c.set(18, top + 10, GREY_DARK)
    # front face = a face (the "one" pip becomes a mouth)
    eye(c, 8, top + 7, closed=(frame == 2))
    eye(c, 13, top + 7, closed=(frame == 2))
    c.rect(10, top + 10, 11, top + 10, OUT)
    c.set(7, top + 10, BLUSH)
    c.set(14, top + 10, BLUSH)
    c.outline(OUT)
    return c


# ---------------------------------------------------------------- odd sock

def make_sock(frame):
    c = new()
    s = 1 if frame == 1 else 0  # squash: the cuff sinks one pixel
    # leg of the sock: the face sits on the wide white band, red stripes above and below
    bands = ((5, 6, RED), (7, 11, WHITE), (12, 13, RED), (14, 15, WHITE), (16, 16, RED))
    for y0, y1, color in bands:
        c.rect(6, y0 + (s if y0 < 12 else 0), 14, y1, color)
    # ribbed cuff
    c.rect(5, 2 + s, 15, 4 + s, WHITE)
    for x in range(6, 15, 2):
        c.set(x, 3 + s, GREY)
    # foot pointing right, heel and toe patches
    c.rect(6, 17, 18, 21, RED)
    c.rect(6, 17, 9, 21, RED_DARK)
    c.rect(17, 18, 19, 21, RED_DARK)
    c.set(19, 18, CLEAR)
    shade_bottom_right(c, RED, RED_DARK)
    shade_bottom_right(c, WHITE, GREY)
    # button eyes and a stitched mouth on the white band
    blink = frame == 2
    for ex in (8, 12):
        if blink:
            c.rect(ex, 9 + s, ex + 1, 9 + s, OUT)
        else:
            c.rect(ex, 8 + s, ex + 1, 9 + s, OUT)
            c.set(ex, 8 + s, GREY)
    c.set(10, 10 + s, OUT)
    c.set(11, 11, OUT)
    c.set(12, 10 + s, OUT)
    c.set(7, 10 + s, BLUSH)
    c.set(14, 10 + s, BLUSH)
    c.outline(OUT)
    return c


# ---------------------------------------------------------------- dinosaur plush

def make_dino(frame):
    c = new()
    roar = frame == 1
    # tail (left) and body
    c.ellipse(11.0, 16.5, 7.0, 5.0, GREEN)
    for i, y in enumerate(range(13, 18)):
        c.rect(1 + i // 2, y, 5, y, GREEN)
    # legs
    c.rect(7, 20, 9, 22, GREEN)
    c.rect(13, 20, 15, 22, GREEN)
    # head (right)
    c.ellipse(16.5, 8.5, 5.2, 4.6, GREEN)
    c.rect(17, 9, 21, 11, GREEN)
    if roar:
        c.rect(18, 11, 21, 12, GREEN)
        c.rect(18, 11, 20, 11, RED_DARK)
        c.set(21, 11, WHITE)
    # belly
    c.ellipse(12.5, 17.5, 3.6, 3.4, BELLY)
    shade_bottom_right(c, GREEN, GREEN_SHADE)
    # back spikes
    for (x, y) in ((6, 10), (9, 9), (12, 9), (14, 4)):
        c.set(x, y, GREEN_DARK)
        c.set(x, y + 1, GREEN_DARK)
        c.set(x + 1, y + 1, GREEN_DARK)
    # arm
    c.rect(15, 15, 16, 15, GREEN_SHADE)
    # highlights
    c.rect(14, 5, 15, 5, GREEN_LIGHT)
    c.set(8, 13, GREEN_LIGHT)
    c.set(9, 12, GREEN_LIGHT)
    # face
    eye(c, 18, 7, closed=(frame == 2))
    c.set(19, 10, BLUSH)
    c.set(21, 9, GREEN_DARK)
    c.outline(OUT)
    return c


# ---------------------------------------------------------------- crayon

def make_crayon(frame):
    c = new()
    s = 1 if frame == 1 else 0
    # tip
    c.rect(11, 1 + s, 12, 1 + s, RED)
    c.rect(10, 2 + s, 13, 3 + s, RED)
    c.rect(9, 4 + s, 14, 5 + s, RED)
    c.set(10, 2 + s, RED_LIGHT)
    # body and paper wrapper
    c.rect(8, 6 + s, 15, 20, RED)
    c.rect(8, 9 + s, 15, 18, PAPER)
    c.rect(8, 10 + s, 15, 10 + s, RED)
    c.rect(8, 17, 15, 17, RED)
    for x in range(8, 16, 2):
        c.set(x, 9 + s, RED)
        c.set(x + 1, 18, RED)
    # feet
    c.rect(9, 21, 10, 22, RED_DARK)
    c.rect(13, 21, 14, 22, RED_DARK)
    shade_bottom_right(c, RED, RED_DARK)
    shade_bottom_right(c, PAPER, PAPER_SHADE)
    # highlight stripe
    c.rect(9, 6 + s, 9, 8 + s, RED_LIGHT)
    c.rect(9, 19, 9, 20, RED_LIGHT)
    # face on the wrapper
    eye(c, 10, 12 + s, closed=(frame == 2))
    eye(c, 13, 12 + s, closed=(frame == 2))
    c.set(11, 15, OUT)
    c.set(12, 15, OUT)
    c.set(9, 14 + s, BLUSH)
    c.set(14, 14 + s, BLUSH)
    c.outline(OUT)
    return c


# ---------------------------------------------------------------- ball of yarn

def make_yarn(frame):
    c = new()
    # knitting needles stuck in the top
    line(c, 8, 1, 12, 8, WOOD)
    line(c, 17, 2, 13, 8, WOOD)
    c.set(8, 1, WOOD_DARK)
    c.set(17, 2, WOOD_DARK)
    # ball
    c.ellipse(12.0, 14.5, 7.6, 7.6, PINK)
    shade_bottom_right(c, PINK, PINK_SHADE)
    # wound strands
    for (x0, y0, x1, y1) in ((6, 11, 11, 8), (6, 15, 15, 8), (8, 19, 18, 11), (13, 21, 19, 15)):
        line(c, x0, y0, x1, y1, PINK_SHADE)
    c.rect(8, 9, 9, 9, PINK_LIGHT)
    c.set(7, 10, PINK_LIGHT)
    # loose strand on the ground, wiggling
    if frame == 1:
        pts = ((4, 21), (3, 20), (2, 21), (1, 22), (0, 22))
    else:
        pts = ((4, 21), (3, 22), (2, 22), (1, 21), (0, 21))
    for x, y in pts:
        c.set(x, y, PINK)
    # face
    eye(c, 11, 13, closed=(frame == 2))
    eye(c, 15, 13, closed=(frame == 2))
    c.set(13, 16, OUT)
    c.set(10, 16, BLUSH)
    c.set(17, 16, BLUSH)
    c.outline(OUT)
    return c


MAKERS = (
    ("duck", make_duck),
    ("robot", make_robot),
    ("dice", make_dice),
    ("sock", make_sock),
    ("dino", make_dino),
    ("crayon", make_crayon),
    ("yarn", make_yarn),
)
FRAMES = 3


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)

    out_dir = sys.argv[1]
    os.makedirs(out_dir, exist_ok=True)
    items = []
    for name, maker in MAKERS:
        for frame in range(FRAMES):
            canvas = maker(frame)
            file_name = "villager_%s_%d.png" % (name, frame)
            write_png(os.path.join(out_dir, file_name), canvas)
            items.append((file_name, canvas))
    print("wrote %d sprites to %s" % (len(items), out_dir))

    if len(sys.argv) >= 3:
        write_png(sys.argv[2], make_preview(items))
        print("preview:", sys.argv[2])


if __name__ == "__main__":
    main()
