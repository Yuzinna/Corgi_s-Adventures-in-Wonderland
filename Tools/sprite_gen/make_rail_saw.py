"""
Generates the pixel art for the rail saw (a spinning blade that patrols a rail), in three chapter palettes.
Pure Python (no Pillow). 16 px per unit, hard pixels, black-ish outline like the other props.

Output (transparent PNG), for each skin in {meadow, cave, mountain}:
  saw_<skin>_0..3   24x24  blade, 8 teeth, 4 frames = one tooth period (11.25 deg per frame), loop for a seamless spin
  rail_<skin>       16x16  rail strip, seamless horizontally; drawn with SpriteRenderer "Tiled"
  cap_<skin>        16x24  rail end stop, block sits on the RIGHT half (mirror it for the start end)
  corner_<skin>_<ld|lu|rd|ru>  16x16  right-angle rail corner joining the horizontal arm (l/r) and vertical arm (d/u)

Usage:  python make_rail_saw.py <output_dir> [preview_png]
"""
import math
import os
import struct
import sys
import zlib

SIZE = 16      # rail tile
BLADE = 24     # blade diameter in px (1.5 units)
K = BLADE / 16.0  # blade shapes are designed at 16 px and scaled
TEETH = 8
FRAMES = 4

SKINS = {
    # meadow: a rolling thorn burr (a chestnut husk with pale spines) on a mossy wooden branch; the rail_* colours are only for the
    # rail, caps and corners (the blade uses the others)
    "meadow": {
        "outline": (0x1D, 0x2B, 0x1A), "light": (0x9B, 0xD2, 0x5A), "mid": (0x5F, 0x9A, 0x3C),
        "dark": (0x3B, 0x6A, 0x2A), "tip": (0xF4, 0xE7, 0xA0), "hub": (0xD9, 0xC2, 0x6A),
        "hubdark": (0x7A, 0x5A, 0x24), "slot": (0x10, 0x18, 0x10),
        "rail_outline": (0x2A, 0x17, 0x1D), "rail_light": (0xA6, 0x5E, 0x3E), "rail_mid": (0x6E, 0x30, 0x27),
        "rail_dark": (0x48, 0x26, 0x28), "rail_slot": (0x3A, 0x1F, 0x20), "rail_tip": (0x5B, 0xE3, 0x9A),
        "rail_moss": (0x23, 0x90, 0x63),
    },
    # cave: blue crystal wheel, white crystal tips
    "cave": {
        "outline": (0x12, 0x1A, 0x33), "light": (0x7F, 0xC4, 0xFF), "mid": (0x3D, 0x6F, 0xD6),
        "dark": (0x28, 0x45, 0x8F), "tip": (0xD8, 0xF4, 0xFF), "hub": (0x9F, 0xD6, 0xFF),
        "hubdark": (0x1E, 0x2E, 0x66), "slot": (0x0A, 0x0E, 0x1C),
    },
    # mountain: red ember wheel, yellow ember tips
    "mountain": {
        "outline": (0x2A, 0x0F, 0x1C), "light": (0xFF, 0x7A, 0x8A), "mid": (0xC8, 0x37, 0x5A),
        "dark": (0x7A, 0x1F, 0x3D), "tip": (0xFF, 0xD2, 0x7A), "hub": (0xFF, 0xB1, 0x5A),
        "hubdark": (0x8A, 0x3A, 0x1A), "slot": (0x16, 0x08, 0x10),
    },
}


def write_png(path, rows):
    height, width = len(rows), len(rows[0])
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


CLEAR = (0, 0, 0, 0)


def rgba(rgb):
    return (rgb[0], rgb[1], rgb[2], 255)


def tooth_edge(theta, phase):
    """Blade radius at an angle: slow ramp up to a tip, then a sharp drop (a leaning saw tooth)."""
    period = 2 * math.pi / TEETH
    u = ((theta - phase) / period) % 1.0
    p = u / 0.8 if u < 0.8 else (1.0 - u) / 0.2
    return (4.8 + 3.2 * p) * K


def make_burr(frame):
    """Meadow blade: a round husk with 8 cone spines. 4 frames = one spine period (45 deg), so the loop is seamless."""
    c = SKINS["meadow"]
    center = BLADE / 2.0
    phase = frame * (2 * math.pi / TEETH) / FRAMES
    body_r = 6.1
    cells = {}   # (x, y) -> colour

    def put(x, y, col):
        if 0 <= x < BLADE and 0 <= y < BLADE:
            cells[(x, y)] = col

    for y in range(BLADE):
        for x in range(BLADE):
            dx, dy = x + 0.5 - center, y + 0.5 - center
            r = math.hypot(dx, dy)
            if r <= body_r:
                shade = (dx + dy) / (r + 1e-6)
                col = c["light"] if shade < -0.35 else (c["dark"] if shade > 0.45 else c["mid"])
                if r < 1.7:
                    col = c["hub"]
                elif r < 2.9:
                    col = c["hubdark"]
                put(x, y, col)
    # leaf dabs that orbit with the husk, so the spin reads
    for k in range(4):
        a = phase * 2 + k * math.pi / 2
        put(int(center + math.cos(a) * 3.9), int(center + math.sin(a) * 3.9), c["light"])
    # spines: 8 cones (two pixels wide at the base, one at the tip), pale tips
    for k in range(TEETH):
        a = phase + k * (2 * math.pi / TEETH)
        r_end = 10.6
        r = 4.8
        while r <= r_end:
            x, y = int(math.floor(center + math.cos(a) * r)), int(math.floor(center + math.sin(a) * r))
            col = c["tip"] if r > r_end - 3.0 else c["hubdark"] if r < 7.0 else c["dark"]
            put(x, y, col)
            if r < 8.4:      # the cone is two pixels wide at the base
                put(int(math.floor(center + math.cos(a) * r - math.sin(a) * 0.95)), int(math.floor(center + math.sin(a) * r + math.cos(a) * 0.95)), col if r > 6.2 else c["dark"])
            r += 0.35
    # short husk bumps between the spines
    for k in range(TEETH):
        a = phase + (k + 0.5) * (2 * math.pi / TEETH)
        for r in (5.6, 6.5):
            put(int(math.floor(center + math.cos(a) * r)), int(math.floor(center + math.sin(a) * r)), c["hubdark"] if r < 6 else c["dark"])
    rows = []
    for y in range(BLADE):
        row = []
        for x in range(BLADE):
            if (x, y) in cells:
                row.append(rgba(cells[(x, y)]))
            elif any((x + dx, y + dy) in cells for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                row.append(rgba(c["outline"]))
            else:
                row.append(CLEAR)
        rows.append(row)
    return rows


def make_blade(skin, frame):
    if skin == "meadow":
        return make_burr(frame)
    c = SKINS[skin]
    phase = frame * (2 * math.pi / TEETH) / FRAMES
    center = BLADE / 2.0
    filled = [[False] * BLADE for _ in range(BLADE)]
    for y in range(BLADE):
        for x in range(BLADE):
            dx, dy = x + 0.5 - center, y + 0.5 - center
            r = math.hypot(dx, dy)
            filled[y][x] = r <= tooth_edge(math.atan2(dy, dx), phase)

    # holes that orbit with the blade, so the spin reads clearly
    holes = []
    for k in range(4):
        a = phase + k * math.pi / 2
        holes.append((center + math.cos(a) * 4.4 * K, center + math.sin(a) * 4.4 * K))

    rows = []
    for y in range(BLADE):
        row = []
        for x in range(BLADE):
            if not filled[y][x]:
                row.append(CLEAR)
                continue

            def outside(nx, ny):
                return nx < 0 or ny < 0 or nx >= BLADE or ny >= BLADE or not filled[ny][nx]

            if outside(x - 1, y) or outside(x + 1, y) or outside(x, y - 1) or outside(x, y + 1):
                row.append(rgba(c["outline"]))
                continue

            dx, dy = x + 0.5 - center, y + 0.5 - center
            r = math.hypot(dx, dy)
            if any(math.hypot(x + 0.5 - hx, y + 0.5 - hy) < 1.0 * K for hx, hy in holes):
                row.append(rgba(c["outline"]))
            elif r < 1.6 * K:
                row.append(rgba(c["hub"]))
            elif r < 2.8 * K:
                row.append(rgba(c["hubdark"]))
            elif r > 6.0 * K:
                row.append(rgba(c["tip"]))
            else:
                shade = (dx + dy) / (r + 1e-6)  # light from the top-left
                if shade < -0.35:
                    row.append(rgba(c["light"]))
                elif shade > 0.45:
                    row.append(rgba(c["dark"]))
                else:
                    row.append(rgba(c["mid"]))
        rows.append(row)
    return rows


def R(c, key):
    """Rail colour: the skin's rail_<key> when it has one, else <key>."""
    return c.get("rail_" + key, c[key])


def make_rail(skin):
    c = SKINS[skin]
    rows = [[CLEAR] * SIZE for _ in range(SIZE)]
    for x in range(SIZE):
        rows[4][x] = rgba(R(c, "outline"))
        rows[5][x] = rgba(R(c, "light"))
        for y in (6, 7, 8, 9):
            rows[y][x] = rgba(R(c, "slot"))
        rows[10][x] = rgba(R(c, "dark"))
        rows[11][x] = rgba(R(c, "outline"))
    for x in (3, 11):  # rivets on the upper rim
        rows[5][x] = rgba(R(c, "tip"))
    if skin == "meadow":   # moss on the upper rim, knots in the wood
        for x in (1, 2, 3, 4, 9, 10, 11):
            rows[5][x] = rgba(c["rail_moss"])
        for x in (2, 10):
            rows[5][x] = rgba(c["rail_tip"])
        for x in (6, 14):
            rows[10][x] = rgba(c["rail_slot"])
    return rows


def make_cap(skin):
    """Stop block on the right half: x 10..15, y 2..21, with a bolt. Mirror for the other end."""
    c = SKINS[skin]
    rows = [[CLEAR] * SIZE for _ in range(BLADE)]
    for y in range(2, 22):
        for x in range(10, 16):
            edge = x in (10, 15) or y in (2, 21)
            if edge:
                rows[y][x] = rgba(R(c, "outline"))
            elif x == 11:
                rows[y][x] = rgba(R(c, "light"))
            elif x == 14:
                rows[y][x] = rgba(R(c, "dark"))
            else:
                rows[y][x] = rgba(R(c, "mid"))
    rows[4][12] = rgba(R(c, "tip"))
    rows[19][12] = rgba(R(c, "tip"))
    return rows


CORNERS = ("ld", "lu", "rd", "ru")  # which two sides the corner joins: l/r = horizontal arm, d/u = vertical arm


def make_corner(skin, orient):
    """16x16 right-angle rail corner. Light always comes from the top-left, so every orientation is drawn, not rotated."""
    c = SKINS[skin]
    h, v = orient[0], orient[1]

    def base(x, y):  # output pixel -> coordinates of the 'ld' design
        return (15 - x if h == "r" else x), (15 - y if v == "u" else y)

    def in_body(x, y):
        bx, by = base(x, y)
        return (bx <= 11 and 4 <= by <= 11) or (4 <= bx <= 11 and by >= 4)

    def in_slot(x, y):
        bx, by = base(x, y)
        return (bx <= 9 and 6 <= by <= 9) or (6 <= bx <= 9 and by >= 6)

    def is_outline(x, y):
        if not in_body(x, y):
            return False
        return not (in_body(x - 1, y) and in_body(x + 1, y) and in_body(x, y - 1) and in_body(x, y + 1))

    rows = []
    for y in range(SIZE):
        row = []
        for x in range(SIZE):
            if not in_body(x, y):
                row.append(CLEAR)
            elif is_outline(x, y):
                row.append(rgba(R(c, "outline")))
            elif base(x, y) == (10, 5):
                row.append(rgba(R(c, "tip")))  # rivet on the outer corner
            elif in_slot(x, y):
                row.append(rgba(R(c, "slot")))
            elif is_outline(x - 1, y) or is_outline(x, y - 1):
                row.append(rgba(R(c, "light")))
            else:
                row.append(rgba(R(c, "dark")))
        rows.append(row)
    return rows


def rot90_ccw(tile):
    """Rotate a square tile 90 degrees counter-clockwise (top edge becomes the left edge)."""
    n = len(tile)
    out = [[CLEAR] * n for _ in range(n)]
    for y in range(n):
        for x in range(n):
            out[n - 1 - x][y] = tile[y][x]
    return out


def loop_preview(path, scale=8):
    """A 7x5 tile rectangle loop (rails + four corners) to check that the joints line up."""
    bg = (0x28, 0x2C, 0x34, 255)
    cols, rows_n = 7, 5
    for_skin = []
    for skin in SKINS:
        rail_h = make_rail(skin)
        rail_v = rot90_ccw(rail_h)
        grid = [[None] * cols for _ in range(rows_n)]
        for x in range(1, cols - 1):
            grid[0][x] = rail_h
            grid[rows_n - 1][x] = rail_h
        for y in range(1, rows_n - 1):
            grid[y][0] = rail_v
            grid[y][cols - 1] = rail_v
        grid[0][0] = make_corner(skin, "rd")
        grid[0][cols - 1] = make_corner(skin, "ld")
        grid[rows_n - 1][0] = make_corner(skin, "ru")
        grid[rows_n - 1][cols - 1] = make_corner(skin, "lu")
        for_skin.append(grid)

    pad = 1
    width = len(for_skin) * (cols * SIZE + pad * SIZE) + pad * SIZE
    height = rows_n * SIZE + 2 * pad * SIZE
    canvas = [[bg] * width for _ in range(height)]
    for si, grid in enumerate(for_skin):
        ox = pad * SIZE + si * (cols * SIZE + pad * SIZE)
        oy = pad * SIZE
        for gy in range(rows_n):
            for gx in range(cols):
                tile = grid[gy][gx]
                if tile is None:
                    continue
                for y in range(SIZE):
                    for x in range(SIZE):
                        if tile[y][x][3]:
                            canvas[oy + gy * SIZE + y][ox + gx * SIZE + x] = tile[y][x]
    big = []
    for row in canvas:
        wide = [px for px in row for _ in range(scale)]
        for _ in range(scale):
            big.append(wide)
    write_png(path, big)


def preview(path, scale=8):
    """Contact sheet: per skin a row of 4 blade frames, a rail piece, a cap and the 4 corners, on a dark background."""
    bg = (0x28, 0x2C, 0x34, 255)
    tiles = []
    for skin in SKINS:
        line = [make_blade(skin, f) for f in range(FRAMES)]
        line.append(make_rail(skin))
        line.append(make_cap(skin))
        for orient in CORNERS:
            line.append(make_corner(skin, orient))
        tiles.append(line)
    cols = max(len(t) for t in tiles)
    pad = 2
    cell = BLADE + pad
    width, height = cols * cell + pad, len(tiles) * cell + pad
    canvas = [[bg] * width for _ in range(height)]
    for ry, line in enumerate(tiles):
        for cx, tile in enumerate(line):
            for y in range(len(tile)):
                for x in range(len(tile[0])):
                    px = tile[y][x]
                    if px[3]:
                        canvas[pad + ry * cell + y][pad + cx * cell + x] = px
    big = []
    for row in canvas:
        wide = [px for px in row for _ in range(scale)]
        for _ in range(scale):
            big.append(wide)
    write_png(path, big)


def main(out_dir, preview_path=None):
    os.makedirs(out_dir, exist_ok=True)
    for skin in SKINS:
        for f in range(FRAMES):
            write_png(os.path.join(out_dir, "saw_%s_%d.png" % (skin, f)), make_blade(skin, f))
        write_png(os.path.join(out_dir, "rail_%s.png" % skin), make_rail(skin))
        write_png(os.path.join(out_dir, "cap_%s.png" % skin), make_cap(skin))
        for orient in CORNERS:
            write_png(os.path.join(out_dir, "corner_%s_%s.png" % (skin, orient)), make_corner(skin, orient))
    print("wrote %d skins to %s" % (len(SKINS), out_dir))
    if preview_path:
        preview(preview_path)
        print("preview:", preview_path)
        loop_path = os.path.splitext(preview_path)[0] + "_loop.png"
        loop_preview(loop_path)
        print("loop preview:", loop_path)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out", sys.argv[2] if len(sys.argv) > 2 else None)
