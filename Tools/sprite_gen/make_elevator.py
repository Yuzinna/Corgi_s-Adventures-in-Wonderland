"""
Generates the pixel art for the lever-activated elevator (Elevator, ElevatorCallPlate, the elevator lever).
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.
16 px per unit, hard pixels, light from the upper left.
Colours: the wood browns of the Grasslands set (also used by the forest decor) and the blue-grey iron of the cave tileset,
with an amber lamp, so the machine sits in both the meadow and the cave.

Output (transparent PNGs) in <output_dir>:
  elevator_car_off.png   48x16  the car (3 x 1 units): wooden deck on an iron frame, lamp dark (not powered yet)
  elevator_car_on.png    48x16  same, lamp lit (powered: stepping on it makes it move)
  elevator_chain.png     5x10   one chain segment; drawn with SpriteRenderer "Tiled" (pivot bottom centre)
  elevator_pulley_0.png  56x16  ceiling beam with the two chain wheels
  elevator_pulley_1.png  56x16  same, wheels turned by 45 degrees (alternated while the car moves)
  elevator_lever_off.png 16x32  floor lever on an iron pedestal, handle up, lamp dark
  elevator_lever_on.png  16x32  handle pulled down to the right, lamp lit
  elevator_plate_up.png  16x5   call plate (sits in the floor, 1 px above the surface)
  elevator_plate_down.png 16x5  call plate pressed (flush with the floor)

Usage:  python -B make_elevator.py <output_dir> [preview_png]
  preview_png (optional) is a 4x contact sheet; keep it outside Assets/.
"""
import os
import sys

from make_color_props import Canvas, write_png, make_preview, CLEAR

OUT = (0x14, 0x10, 0x14, 255)        # outline (warm near-black)

WOOD_HI = (0xC9, 0x8E, 0x62, 255)    # deck top highlight
WOOD = (0x9E, 0x56, 0x39, 255)
WOOD_DARK = (0x6E, 0x30, 0x27, 255)
WOOD_DEEP = (0x41, 0x24, 0x29, 255)

IRON_HI = (0x8A, 0x9B, 0xA6, 255)
IRON = (0x4D, 0x5F, 0x6A, 255)
IRON_DARK = (0x2A, 0x34, 0x3B, 255)
IRON_DEEP = (0x16, 0x1B, 0x20, 255)

AMBER_HI = (0xFF, 0xE9, 0xA0, 255)
AMBER = (0xFF, 0xC1, 0x6A, 255)
AMBER_DARK = (0xE9, 0x74, 0x0B, 255)
LAMP_OFF = (0x3A, 0x2E, 0x2A, 255)
LAMP_OFF_HI = (0x55, 0x44, 0x3A, 255)


def line(c, x0, y0, x1, y1, color):
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        c.set(x0, y0, color)
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy
            x0 += sx
        if e2 <= dx:
            err += dx
            y0 += sy


def lamp(c, x0, y0, x1, y1, lit):
    """Lamp glass inside an outlined housing (inclusive box of the glass)."""
    c.rect(x0 - 1, y0 - 1, x1 + 1, y1 + 1, OUT)
    if lit:
        c.rect(x0, y0, x1, y1, AMBER)
        c.rect(x0, y1, x1, y1, AMBER_DARK)
        c.rect(x0, y0, x1 - 1, y0, AMBER_HI)
    else:
        c.rect(x0, y0, x1, y1, LAMP_OFF)
        c.set(x0, y0, LAMP_OFF_HI)


# ---------------------------------------------------------------- car (48 x 16)

def make_car(lit):
    w, h = 48, 16
    c = Canvas(w, h)
    c.rect(0, 0, w - 1, h - 1, OUT)

    # wooden deck (rows 1-4): highlight on top, plank seams, shadow underneath
    c.rect(1, 1, w - 2, 1, WOOD_HI)
    c.rect(1, 2, w - 2, 3, WOOD)
    c.rect(1, 4, w - 2, 4, WOOD_DARK)
    for x in (12, 24, 35):
        c.rect(x, 2, x, 4, WOOD_DEEP)
        c.set(x + 1, 1, WOOD)
    for x in (5, 18, 29, 41):
        c.set(x, 3, WOOD_DARK)          # wood grain

    # iron band under the deck with rivets (rows 5-6)
    c.rect(1, 5, w - 2, 5, IRON)
    c.rect(1, 6, w - 2, 6, IRON_DARK)
    for x in range(4, w - 3, 8):
        c.set(x, 5, IRON_HI)

    # open iron frame (rows 7-12): dark inside, posts at both ends, cross bracing
    c.rect(1, 7, w - 2, 12, IRON_DEEP)
    for x0 in (1, w - 4):
        c.rect(x0, 7, x0 + 2, 12, IRON)
        c.rect(x0, 7, x0, 12, IRON_HI)
        c.rect(x0 + 2, 7, x0 + 2, 12, IRON_DARK)
    for (xa, xb) in ((4, 18), (29, 43)):
        line(c, xa, 7, xb, 12, IRON_DARK)
        line(c, xa, 12, xb, 7, IRON_DARK)
        line(c, xa, 8, xb - 1, 12, IRON)   # lit edge of the brace
    # middle post holding the lamp
    c.rect(19, 7, 28, 12, IRON)
    c.rect(19, 7, 19, 12, IRON_HI)
    c.rect(28, 7, 28, 12, IRON_DARK)
    lamp(c, 21, 8, 26, 11, lit)

    # bottom band (rows 13-14)
    c.rect(1, 13, w - 2, 13, IRON)
    c.rect(1, 14, w - 2, 14, IRON_DARK)
    for x in range(4, w - 3, 8):
        c.set(x, 13, IRON_HI)
    # chain eyes on the deck (where the chains attach, 4 px in from each end)
    for x in (4, w - 5):
        c.set(x, 1, IRON_HI)
        c.set(x, 2, IRON_DARK)
    return c


# ---------------------------------------------------------------- chain (5 x 10), tiles vertically

CHAIN_ROWS = [
    ".KKK.",
    "KHHMK",
    "KH.DK",
    "KH.DK",
    "KMMDK",
    ".KKK.",
    ".KHK.",
    ".KMK.",
    ".KMK.",
    ".KDK.",
]
CHAIN_CHARS = {".": CLEAR, "K": OUT, "H": IRON_HI, "M": IRON, "D": IRON_DARK}


def make_chain():
    c = Canvas(5, len(CHAIN_ROWS))
    for y, row in enumerate(CHAIN_ROWS):
        for x, ch in enumerate(row):
            c.set(x, y, CHAIN_CHARS[ch])
    return c


# ---------------------------------------------------------------- pulley (56 x 16)

def wheel(c, cx, cy, turned):
    for y in range(cy - 5, cy + 6):
        for x in range(cx - 5, cx + 6):
            d2 = (x - cx) ** 2 + (y - cy) ** 2
            if d2 <= 25.5:
                c.set(x, y, OUT)
            if d2 <= 16:
                c.set(x, y, IRON)
            if d2 <= 9:
                c.set(x, y, IRON_DEEP)
    # rim highlight on the upper left
    for x, y in ((cx - 3, cy - 2), (cx - 2, cy - 3), (cx - 1, cy - 4), (cx - 4, cy - 1)):
        c.set(x, y, IRON_HI)
    # spokes
    if turned:
        spokes = [(-2, -2), (-1, -1), (1, 1), (2, 2), (-2, 2), (-1, 1), (1, -1), (2, -2)]
    else:
        spokes = [(0, -3), (0, -2), (0, -1), (0, 1), (0, 2), (0, 3), (-3, 0), (-2, 0), (-1, 0), (1, 0), (2, 0), (3, 0)]
    for dx, dy in spokes:
        c.set(cx + dx, cy + dy, IRON_DARK)
    c.set(cx, cy, IRON_HI)


def make_pulley(turned):
    w, h = 56, 16
    c = Canvas(w, h)
    # wooden beam along the top (rows 0-5)
    c.rect(0, 0, w - 1, 5, OUT)
    c.rect(1, 1, w - 2, 4, WOOD)
    c.rect(1, 1, w - 2, 1, WOOD_HI)
    c.rect(1, 4, w - 2, 4, WOOD_DARK)
    for x in (14, 28, 41):
        c.rect(x, 2, x, 4, WOOD_DEEP)
    # brackets from the beam down to each wheel axle; wheels 20 px either side of the middle (= chain positions)
    for cx in (8, w - 8):
        c.rect(cx - 2, 4, cx + 2, 9, OUT)
        c.rect(cx - 1, 5, cx + 1, 9, IRON)
        c.rect(cx - 1, 5, cx - 1, 9, IRON_HI)
        c.rect(cx - 4, 0, cx + 4, 0, OUT)
        c.rect(cx - 3, 1, cx + 3, 4, IRON)       # iron strap round the beam
        c.rect(cx - 3, 1, cx + 3, 1, IRON_HI)
        c.set(cx - 2, 3, IRON_DARK)
        c.set(cx + 2, 3, IRON_DARK)
        wheel(c, cx, 10, turned)
    return c


# ---------------------------------------------------------------- lever (16 x 32)

def make_lever(on):
    c = Canvas(16, 32)
    # iron pedestal (rows 19-31)
    c.rect(2, 19, 13, 31, OUT)
    c.rect(3, 20, 12, 30, IRON)
    c.rect(3, 20, 12, 20, IRON_HI)
    c.rect(3, 20, 3, 30, IRON_HI)
    c.rect(12, 21, 12, 30, IRON_DARK)
    c.rect(3, 29, 12, 30, IRON_DARK)
    c.rect(4, 22, 11, 22, IRON_DARK)          # slot the lever moves in
    c.set(4, 27, IRON_DEEP)
    c.set(11, 27, IRON_DEEP)
    lamp(c, 7, 24, 8, 26, on)
    # foot
    c.rect(1, 30, 14, 31, OUT)
    c.rect(2, 30, 13, 30, IRON_DARK)

    # arm from the pivot hub (8, 19): a 2 px iron bar with a 1 px outline
    if on:
        tip = (13, 13)          # pulled down to the right
        grip = (11, 9, 15, 14)
    else:
        tip = (5, 5)            # standing up, leaning left
        grip = (2, 1, 6, 6)
    px, py = 8, 19
    points = []
    steps = max(abs(tip[0] - px), abs(tip[1] - py))
    for i in range(steps + 1):
        t = i / float(steps)
        points.append((int(round(px + (tip[0] - px) * t)), int(round(py + (tip[1] - py) * t))))
    for x, y in points:
        c.rect(x - 1, y - 1, x + 2, y + 1, OUT)
    for x, y in points:
        c.set(x, y, IRON_HI)
        c.set(x + 1, y, IRON_DARK)
    # wooden grip
    x0, y0, x1, y1 = grip
    c.rect(x0, y0, x1, y1, OUT)
    c.rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, WOOD)
    c.rect(x0 + 1, y0 + 1, x1 - 1, y0 + 1, WOOD_HI)
    c.rect(x0 + 1, y1 - 1, x1 - 1, y1 - 1, WOOD_DARK)
    # pivot hub
    c.rect(6, 17, 10, 21, OUT)
    c.rect(7, 18, 9, 20, IRON)
    c.set(7, 18, IRON_HI)
    c.set(8, 19, IRON_DARK)
    return c


# ---------------------------------------------------------------- call plate (16 x 5)

def make_plate(pressed):
    c = Canvas(16, 5)
    top = 1 if pressed else 0
    c.rect(1, top, 14, 4, OUT)
    c.rect(2, top + 1, 13, 3, IRON)
    c.rect(2, top + 1, 13, top + 1, IRON_HI if not pressed else IRON)
    c.rect(2, 3, 13, 3, IRON_DARK)
    # two grooves and an amber stud in the middle
    c.set(5, top + 1 if pressed else 2, IRON_DARK)
    c.set(10, top + 1 if pressed else 2, IRON_DARK)
    c.set(7, 2, AMBER_DARK if pressed else AMBER)
    c.set(8, 2, AMBER_DARK if pressed else AMBER)
    if not pressed:
        c.rect(0, 1, 0, 4, CLEAR)
        c.rect(15, 1, 15, 4, CLEAR)
    return c


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)

    out_dir = sys.argv[1]
    preview_path = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)

    items = [
        ("elevator_car_off", make_car(False)),
        ("elevator_car_on", make_car(True)),
        ("elevator_chain", make_chain()),
        ("elevator_pulley_0", make_pulley(False)),
        ("elevator_pulley_1", make_pulley(True)),
        ("elevator_lever_off", make_lever(False)),
        ("elevator_lever_on", make_lever(True)),
        ("elevator_plate_up", make_plate(False)),
        ("elevator_plate_down", make_plate(True)),
    ]

    for name, canvas in items:
        write_png(os.path.join(out_dir, name + ".png"), canvas)
        print("wrote %s.png %dx%d" % (name, canvas.w, canvas.h))

    if preview_path:
        write_png(preview_path, make_preview(items))
        print("preview:", preview_path)


if __name__ == "__main__":
    main()
