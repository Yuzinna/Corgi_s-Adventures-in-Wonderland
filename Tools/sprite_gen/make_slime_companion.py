"""
Generates the shoulder-slime companion sprites (16x16 PNG, transparent background).

Style follows the existing slime art: black outline, body 00A6E7, shade 007BAB,
dark mouth 00435C, white highlight. Pure Python (no Pillow needed).

Usage:  python make_slime_companion.py <output_dir>
"""
import os
import struct
import sys
import zlib

PALETTE = {
    "K": (0x00, 0x00, 0x00, 255),  # outline / eyes
    "B": (0x00, 0xA6, 0xE7, 255),  # body
    "S": (0x00, 0x7B, 0xAB, 255),  # shade
    "D": (0x00, 0x43, 0x5C, 255),  # mouth
    "W": (0xFF, 0xFF, 0xFF, 255),  # highlight
    ".": (0, 0, 0, 0),
}
CELL = 16


def write_png(path, width, height, rows):
    raw = b"".join(b"\x00" + bytes(c for px in row for c in px) for row in rows)

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(raw, 9))
        + chunk(b"IEND", b"")
    )
    with open(path, "wb") as f:
        f.write(png)


def blob_mask(w, h):
    """Rounded blob with a slightly flatter bottom. Returns a set of (x, y) inside the body."""
    inside = set()
    for y in range(h):
        for x in range(w):
            dx = (x - (w - 1) / 2) / (w / 2)
            dy = (y - (h - 1) / 2) / (h / 2)
            if dy > 0:
                dy *= 0.8
            if abs(dx) ** 2.4 + abs(dy) ** 2.4 <= 1.0:
                inside.add((x, y))
    return inside


def draw_slime(w, h, eyes="open", mouth="flat"):
    """Returns a (h+2) x (w+2) grid of palette characters (1px outline around the body)."""
    mask = blob_mask(w, h)
    gw, gh = w + 2, h + 2
    grid = [["."] * gw for _ in range(gh)]

    # body + shade
    bottom_y = max(y for _, y in mask)
    for x, y in mask:
        dx = (x - (w - 1) / 2) / (w / 2)
        dy = (y - (h - 1) / 2) / (h / 2)
        shade = (0.55 * dx + 0.85 * dy > 0.5) or y == bottom_y
        grid[y + 1][x + 1] = "S" if shade else "B"

    # outline (4-neighbour border outside the body)
    for y in range(-1, h + 1):
        for x in range(-1, w + 1):
            if (x, y) in mask:
                continue
            if any((x + ox, y + oy) in mask for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                grid[y + 1][x + 1] = "K"

    def put(x, y, ch):
        if (x, y) in mask:
            grid[y + 1][x + 1] = ch

    # highlight (top-left), kept on the top two rows so it never touches the eyes
    hy = 1
    hx = round(w * 0.2)
    while (hx, hy) not in mask and hx < w - 1:
        hx += 1
    put(hx, hy, "W")
    put(hx + 1, hy, "W")
    put(hx, hy + 1, "W")

    # eyes (start below the highlight). Short blobs get one-row eyes so the mouth fits below.
    ey = max(round(h * 0.45), 3)
    ex1 = round(w * 0.3)
    ex2 = w - 1 - ex1
    if eyes == "wide":
        eye_rows = (ey - 1, ey, ey + 1)
    elif h >= 7:
        eye_rows = (ey, ey + 1)
    else:
        eye_rows = (ey,)

    if eyes == "blink":
        row = eye_rows[-1]
        for x in (ex1 - 1, ex1, ex2, ex2 + 1):
            put(x, row, "K")
    else:
        for y in eye_rows:
            put(ex1, y, "K")
            put(ex2, y, "K")

    # mouth: right below the eyes, centered
    my = eye_rows[-1] + 1
    cx = w // 2
    if mouth == "flat":
        xs = (cx - 1, cx) if w % 2 == 0 else (cx - 1, cx, cx + 1)
        for x in xs:
            put(x, my, "D")
    elif mouth == "o":
        xs = (cx - 1, cx) if w % 2 == 0 else (cx,)
        for y in (my, my + 1):
            for x in xs:
                put(x, y, "D")
    return grid


def to_cell(grid):
    """Centers the art horizontally and bottom-aligns it in the 16x16 cell (1px bottom margin)."""
    gh, gw = len(grid), len(grid[0])
    assert gw <= CELL and gh <= CELL, (gw, gh)
    x0 = (CELL - gw) // 2
    y0 = CELL - 1 - gh
    cell = [["."] * CELL for _ in range(CELL)]
    for y in range(gh):
        for x in range(gw):
            cell[y0 + y][x0 + x] = grid[y][x]
    return cell


FRAMES = {
    # idle: breathing + one blink per loop
    "slime_idle_0": dict(w=8, h=7),
    "slime_idle_1": dict(w=7, h=8),
    "slime_idle_2": dict(w=8, h=7),
    "slime_idle_3": dict(w=9, h=6),
    "slime_idle_4": dict(w=8, h=7),
    "slime_idle_5": dict(w=8, h=7, eyes="blink"),
    # flying toward a rift (stretched sideways)
    "slime_fly_0": dict(w=11, h=6),
    "slime_fly_1": dict(w=10, h=7),
    # spare: airborne / surprised
    "slime_air": dict(w=7, h=10, eyes="wide", mouth="o"),
}


def to_rows(cell):
    return [[PALETTE[ch] for ch in row] for row in cell]


def main(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    for name, params in FRAMES.items():
        cell = to_cell(draw_slime(**params))
        write_png(os.path.join(out_dir, name + ".png"), CELL, CELL, to_rows(cell))
    print("wrote", len(FRAMES), "frames to", out_dir)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out")
