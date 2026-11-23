"""
Generates the pixel art for the new electric barrier and its power switch.
Pure Python (no Pillow). Style follows the existing electric props (2D Pixel Spacecraft Tileset):
16 px per unit, hard pixels, cyan lightning (99F8FF), orange accents (FFC16A), grey-blue metal.

Output (transparent PNG):
  beam_0..5   64x16  seamless horizontally; drawn with SpriteRenderer "Tiled" so any length works
  post_on_0/1 16x16  emitter post, beam exits to the right (mirror it for the far end)
  post_off    16x16  unpowered post
  flare_0..3  16x16  contact burst where a cube cuts the beam
  switch_on / switch_off  16x16  wall lever

Usage:  python make_electric_barrier.py <output_dir>
"""
import os
import random
import struct
import sys
import zlib

PALETTE = {
    ".": (0, 0, 0, 0),
    "K": (0x18, 0x1C, 0x2C, 255),   # outline
    "L": (0xA2, 0xAB, 0xBA, 255),   # metal light
    "M": (0x84, 0x93, 0xB4, 255),   # metal mid
    "D": (0x5F, 0x70, 0x9B, 255),   # metal dark
    "E": (0x54, 0x63, 0x84, 255),   # metal darker
    "C": (0x63, 0xF8, 0xFF, 255),   # cyan
    "c": (0x28, 0xB0, 0xD6, 255),   # cyan dark
    "W": (0xFF, 0xFF, 0xFF, 255),   # white
    "O": (0xFF, 0xC1, 0x6A, 255),   # orange light
    "o": (0xE9, 0x74, 0x0B, 255),   # orange dark
    "Y": (0xF7, 0xB8, 0x09, 255),   # yellow
    "R": (0xD6, 0x46, 0x3C, 255),   # red lamp
    "r": (0x7A, 0x24, 0x2A, 255),   # red lamp dark
    "G": (0x34, 0x40, 0x5C, 255),   # unpowered lens
}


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


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.px = [["."] * w for _ in range(h)]

    def put(self, x, y, ch):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = ch

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[y][x]
        return "."

    def rect(self, x0, y0, x1, y1, ch):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, ch)

    def line(self, x0, y0, x1, y1, ch):
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            self.put(x0, y0, ch)
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy

    def rows(self):
        return [[PALETTE[c] for c in row] for row in self.px]

    def save(self, path):
        write_png(path, self.w, self.h, self.rows())


# ---------------------------------------------------------------- beam

BEAM_W, BEAM_H, BEAM_STEP = 64, 16, 4


def draw_beam(seed):
    """Seamless lightning strip: the zigzag key points wrap (last == first) so tiles join without a seam."""
    rng = random.Random(seed)
    cv = Canvas(BEAM_W, BEAM_H)
    n = BEAM_W // BEAM_STEP
    ys = [8 + rng.randint(-3, 3) for _ in range(n)]
    ys[0] = 7  # bolt rows 7-8 line up with the post nozzle at every tile start
    ys.append(ys[0])
    pts = [(i * BEAM_STEP, ys[i]) for i in range(n + 1)]

    line_px = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        for t in range(BEAM_STEP + 1):
            x = x0 + t
            y = round(y0 + (y1 - y0) * t / BEAM_STEP)
            line_px.append((x % BEAM_W, y))

    # dark-cyan crackle halo above/below the bolt
    for x, y in line_px:
        if rng.random() < 0.55:
            cv.put(x, y - 1, "c")
        if rng.random() < 0.40:
            cv.put(x, y + 2, "c")
    # 2px thick bolt
    for x, y in line_px:
        cv.put(x, y, "C")
        cv.put(x, y + 1, "C")
    # white-hot core
    for x, y in line_px:
        if rng.random() < 0.5:
            cv.put(x, y, "W")

    # a few forks (kept inside the strip, away from the wrap edges so they never get cut)
    for _ in range(rng.randint(2, 3)):
        i = rng.randint(1, n - 2)
        x, y = pts[i]
        direction = rng.choice((-1, 1))
        length = rng.randint(3, 5)
        for k in range(1, length + 1):
            fx = x + k
            fy = y + direction * k + (1 if direction > 0 else 0)
            cv.put(fx, fy, "C")
            if k == length:
                cv.put(fx, fy, "W")
    return cv


# ---------------------------------------------------------------- posts

def draw_post(state):
    """16x16 pylon, nozzle on the right. state: 'on0', 'on1' or 'off'."""
    cv = Canvas(16, 16)
    # base plate
    cv.rect(2, 13, 13, 15, "K")
    cv.rect(3, 13, 12, 14, "M")
    cv.rect(3, 13, 12, 13, "L")
    cv.rect(3, 14, 12, 14, "D")
    # column
    cv.rect(4, 0, 11, 12, "K")
    cv.rect(5, 1, 10, 12, "M")
    cv.rect(5, 1, 5, 12, "L")
    cv.rect(10, 1, 10, 12, "D")
    cv.rect(5, 1, 10, 1, "L")
    # bands
    cv.rect(5, 3, 10, 3, "D")
    cv.rect(5, 11, 10, 11, "D")
    # lens housing
    cv.rect(5, 5, 10, 10, "K")
    lens = {"on0": "C", "on1": "c", "off": "G"}[state]
    cv.rect(6, 6, 9, 9, lens)
    if state == "on0":
        cv.put(6, 6, "W")
        cv.put(7, 6, "W")
        cv.put(6, 7, "W")
    elif state == "on1":
        cv.put(7, 7, "C")
        cv.put(8, 7, "C")
        cv.put(7, 8, "C")
        cv.put(8, 8, "C")
        cv.put(6, 6, "C")
    # nozzle toward the beam
    cv.rect(11, 6, 15, 9, "K")
    cv.rect(11, 7, 15, 8, "M")
    cv.rect(11, 7, 15, 7, "L")
    if state == "off":
        cv.rect(14, 7, 15, 8, "G")
    else:
        cv.rect(14, 7, 15, 8, "C")
        cv.put(15, 7, "W")
    # rivets
    cv.put(6, 2, "D")
    cv.put(9, 2, "D")
    cv.put(6, 12, "D")
    cv.put(9, 12, "D")
    return cv


# ---------------------------------------------------------------- flare

def draw_flare(seed):
    """Burst at the point where a cube cuts the beam. Centered at (8, 8)."""
    rng = random.Random(seed)
    cv = Canvas(16, 16)
    dirs = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)]
    rng.shuffle(dirs)
    for dx, dy in dirs[: rng.randint(5, 7)]:
        length = rng.randint(2, 5) if (dx == 0 or dy == 0) else rng.randint(2, 4)
        for k in range(1, length + 1):
            x, y = 8 + dx * k, 8 + dy * k
            cv.put(x, y, "C" if k < length else "W")
        if rng.random() < 0.6:
            cv.put(8 + dx * (length + 1), 8 + dy * (length + 1), "O")
    cv.rect(7, 7, 8, 8, "W")
    cv.put(6, 8, "C")
    cv.put(9, 7, "C")
    cv.put(8, 6, "C")
    cv.put(7, 9, "C")
    return cv


# ---------------------------------------------------------------- switch

def draw_switch(on):
    """Floor lever. on=True: lever thrown right with a cyan lamp (powered). off: lever left, red lamp."""
    cv = Canvas(16, 16)
    # base
    cv.rect(2, 10, 13, 15, "K")
    cv.rect(3, 11, 12, 14, "M")
    cv.rect(3, 11, 12, 11, "L")
    cv.rect(3, 14, 12, 14, "D")
    # lamp (left side of the base)
    cv.rect(4, 12, 6, 13, "K")
    lamp = ("C", "W") if on else ("R", "r")
    cv.rect(5, 12, 5, 13, lamp[0])
    cv.put(5, 12, lamp[1])
    # pivot hub
    cv.rect(7, 8, 10, 11, "K")
    cv.rect(8, 9, 9, 10, "E")
    cv.put(8, 9, "L")
    # lever arm and knob
    if on:
        cv.line(9, 9, 12, 2, "K")
        cv.line(8, 9, 11, 3, "L")
        cv.rect(11, 0, 14, 3, "K")
        cv.rect(12, 1, 13, 2, "Y")
        cv.put(12, 1, "W")
    else:
        cv.line(8, 9, 4, 2, "K")
        cv.line(9, 9, 5, 3, "D")
        cv.rect(1, 0, 4, 3, "K")
        cv.rect(2, 1, 3, 2, "o")
        cv.put(2, 1, "O")
    return cv


def main(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    count = 0
    for i in range(6):
        draw_beam(100 + i).save(os.path.join(out_dir, f"beam_{i}.png"))
        count += 1
    for name, state in (("post_on_0", "on0"), ("post_on_1", "on1"), ("post_off", "off")):
        draw_post(state).save(os.path.join(out_dir, name + ".png"))
        count += 1
    for i in range(4):
        draw_flare(200 + i).save(os.path.join(out_dir, f"flare_{i}.png"))
        count += 1
    draw_switch(True).save(os.path.join(out_dir, "switch_on.png"))
    draw_switch(False).save(os.path.join(out_dir, "switch_off.png"))
    count += 2
    print("wrote", count, "sprites to", out_dir)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out")
