"""
Generates the pixel art for the "you can examine this" sparkle that twinkles on ExamineObject spots.
Pure Python (no Pillow). 7x7 px per frame, 16 px per unit, hard pixels, no outline (it should read as light, not as an object).

A four-point star that grows from a single dot to a full star. The runtime plays the frames up and back down
(0,1,2,3,2,1,0), and the small sparkles stop at frame 2 (0,1,2,1,0).

Output (transparent PNG):
  interact_sparkle_0.png .. interact_sparkle_3.png   7x7 each (arm length 0..3)

Usage:  python make_interact_sparkle.py <output_dir> [preview_png]
"""
import os
import struct
import sys
import zlib

SIZE = 7
CENTER = 3
CLEAR = (0, 0, 0, 0)
WHITE = (0xFF, 0xFF, 0xFF, 255)
CREAM = (0xFF, 0xF4, 0xB8, 255)
GOLD = (0xFF, 0xD6, 0x66, 255)

ARMS = ((1, 0), (-1, 0), (0, 1), (0, -1))
DIAGONALS = ((1, 1), (-1, 1), (1, -1), (-1, -1))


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


def make_frame(arm):
    """A star whose four arms are `arm` pixels long. arm 0 is a single dim dot."""
    rows = [[CLEAR] * SIZE for _ in range(SIZE)]

    def put(dx, dy, color):
        rows[CENTER + dy][CENTER + dx] = color

    if arm == 0:
        put(0, 0, CREAM)
        return rows

    put(0, 0, WHITE)
    for dx, dy in ARMS:
        for d in range(1, arm + 1):
            tip = d == arm
            if arm == 1:
                color = CREAM
            elif arm == 2:
                color = CREAM if tip else WHITE
            else:
                color = GOLD if tip else (CREAM if d == arm - 1 else WHITE)
            put(dx * d, dy * d, color)
    if arm >= 3:
        for dx, dy in DIAGONALS:
            put(dx, dy, CREAM)
    return rows


def preview(path, scale=14):
    backdrops = [(0x22, 0x28, 0x2E, 255), (0x6E, 0x72, 0x76, 255), (0x23, 0x90, 0x63, 255)]
    pad = 2
    frames = [make_frame(i) for i in range(4)]
    width = len(frames) * (SIZE + pad) + pad
    height = len(backdrops) * (SIZE + pad) + pad
    canvas = [[(0, 0, 0, 255)] * width for _ in range(height)]
    for row, bg in enumerate(backdrops):
        for y in range(SIZE + pad):
            for x in range(width):
                canvas[pad // 2 + row * (SIZE + pad) + y][x] = bg
        for i, frame in enumerate(frames):
            for y in range(SIZE):
                for x in range(SIZE):
                    if frame[y][x][3]:
                        canvas[pad + row * (SIZE + pad) + y][pad + i * (SIZE + pad) + x] = frame[y][x]
    big = []
    for crow in canvas:
        wide = [px for px in crow for _ in range(scale)]
        for _ in range(scale):
            big.append(wide)
    write_png(path, big)


def main(out_dir, preview_path=None):
    os.makedirs(out_dir, exist_ok=True)
    for i in range(4):
        write_png(os.path.join(out_dir, "interact_sparkle_%d.png" % i), make_frame(i))
    print("wrote 4 sparkle frames to %s" % out_dir)
    if preview_path:
        preview(preview_path)
        print("preview:", preview_path)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out", sys.argv[2] if len(sys.argv) > 2 else None)
