"""
Generates the pixel art for the thorn barrier (the meadow version of the electric barrier) and its wooden lever.
Pure Python (no Pillow). 16 px per unit, hard pixels, the greens / browns of the meadow tiles and the Grasslands art.

The electric barrier is a metal pylon with a lightning beam; in the meadow that does not fit, so the same object is drawn as two
wooden stakes with a thorny vine stretched between them. Same sizes and file names as make_electric_barrier.py, so ThornBarrier
(a prefab variant of ElectricBarrier) only swaps sprites; the behaviour is unchanged.

Output (transparent PNG):
  beam_0..5   64x16  thorny vine strip, seamless horizontally (drawn "Tiled", so any length works). The six frames sway a little
              differently; the barrier shows them in random order, which reads as the vine rustling.
  post_on_0/1 16x16  wooden stake with a red berry, the vine leaves it to the right (mirror it for the far end)
  post_off    16x16  the same stake with a withered vine and a dried berry
  flare_0..3  16x16  burst of leaves and thorns where a cube cuts the vine
  switch_on / switch_off  16x16  wooden lever: off = leaning left, closed bud, dead sprout; on = leaning right, open flower, green sprout

Usage:  python make_thorn_barrier.py <output_dir> [preview_png]
"""
import math
import os
import random
import sys

from make_electric_barrier import write_png

PALETTE = {
    ".": (0, 0, 0, 0),
    "K": (0x13, 0x25, 0x1B, 255),   # outline of the vine
    "k": (0x2A, 0x17, 0x1D, 255),   # outline of the wood
    "g": (0x16, 0x5A, 0x4C, 255),   # vine dark
    "G": (0x23, 0x90, 0x63, 255),   # vine mid
    "H": (0x1E, 0xBC, 0x73, 255),   # vine light
    "h": (0x5B, 0xE3, 0x9A, 255),   # vine highlight
    "T": (0xF4, 0xE7, 0xA0, 255),   # thorn
    "t": (0xC9, 0xB2, 0x6A, 255),   # thorn shade
    "R": (0xD6, 0x46, 0x3C, 255),   # thorn tip / berry
    "r": (0x8E, 0x24, 0x30, 255),   # berry dark
    "B": (0xA6, 0x5E, 0x3E, 255),   # bark light
    "b": (0x6E, 0x30, 0x27, 255),   # bark mid
    "d": (0x48, 0x26, 0x28, 255),   # bark dark
    "X": (0x8A, 0x6A, 0x3C, 255),   # withered
    "x": (0x5B, 0x43, 0x26, 255),   # withered dark
    "P": (0xF2, 0x77, 0xB5, 255),   # petal
    "p": (0xFF, 0xB3, 0xD9, 255),   # petal light
    "q": (0xC7, 0x4A, 0x8C, 255),   # petal dark
    "Y": (0xFF, 0xD6, 0x5C, 255),   # flower centre
    "y": (0xE0, 0xA8, 0x3C, 255),   # flower centre dark
    "W": (0xFF, 0xFF, 0xFF, 255),
    "S": (0x7A, 0x6A, 0x5E, 255),   # dried berry
}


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

    def outline(self, ch):
        marks = []
        for y in range(self.h):
            for x in range(self.w):
                if self.px[y][x] != ".":
                    continue
                if any(self.get(x + dx, y + dy) != "." for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    marks.append((x, y))
        for x, y in marks:
            self.px[y][x] = ch

    def crop(self, x0, x1):
        out = Canvas(x1 - x0, self.h)
        for y in range(self.h):
            out.px[y] = self.px[y][x0:x1]
        return out

    def rows(self):
        return [[PALETTE[c] for c in row] for row in self.px]

    def save(self, path):
        write_png(path, self.w, self.h, self.rows())


# ---------------------------------------------------------------- beam

BEAM_W = 64
THORNS = [(6, -1), (15, 1), (23, -1), (31, 1), (40, -1), (47, 1), (55, -1)]   # (x, side): -1 above the vine, +1 below
LEAVES = [(11, -1), (36, 1), (51, -1)]


def vine_top(x, frame):
    """Row of the top of the 4 px thick vine at column x. The sway fades to nothing at x = 0 / 64 so the strip joins the post."""
    env = math.sin(math.pi * (x % BEAM_W) / BEAM_W)
    centre = 7.5 + 1.8 * env * math.sin(2 * math.pi * x / 32.0 + frame * 2 * math.pi / 6.0)
    return int(round(centre - 1.5))


def draw_beam(frame):
    wide = Canvas(BEAM_W * 3, 16)
    for x in range(BEAM_W * 3):
        top = vine_top(x, frame)
        for i, ch in enumerate(("H", "G", "G", "g")):
            wide.put(x, top + i, ch)
        if x % 6 == 0:
            wide.put(x, top, "h")
        if x % 6 == 3:
            wide.put(x, top + 2, "g")
    for copy in range(3):
        base = copy * BEAM_W
        for tx, side in THORNS:
            x = base + tx
            top = vine_top(x, frame)
            lean = 1 if (tx // 8) % 2 == 0 else -1
            if side < 0:
                yb = top - 1
                wide.put(x, yb, "T")
                wide.put(x + 1, yb, "t")
                wide.put(x, yb - 1, "T")
                wide.put(x + lean, yb - 2, "T")
                wide.put(x + lean, yb - 3, "R")
            else:
                yb = top + 4
                wide.put(x, yb, "T")
                wide.put(x + 1, yb, "t")
                wide.put(x + 1, yb + 1, "T")
                wide.put(x + 1 + lean, yb + 2, "T")
                wide.put(x + 1 + lean, yb + 3, "R")
        for lx, side in LEAVES:
            x = base + lx
            top = vine_top(x, frame)
            if side < 0:
                yb = top - 1
                for dx, dy, ch in ((0, 0, "H"), (1, -1, "h"), (2, -1, "H"), (3, -2, "G"), (1, 0, "G"), (2, 0, "G")):
                    wide.put(x + dx, yb + dy, ch)
            else:
                yb = top + 4
                for dx, dy, ch in ((0, 0, "H"), (1, 1, "h"), (2, 1, "H"), (3, 2, "G"), (1, 0, "G"), (2, 0, "G")):
                    wide.put(x + dx, yb + dy, ch)
    wide.outline("K")
    return wide.crop(BEAM_W, BEAM_W * 2)


# ---------------------------------------------------------------- posts

def draw_post(state):
    """16x16 stake. The vine leaves on the right at rows 6-9 (the same rows the beam strip starts on)."""
    cv = Canvas(16, 16)
    off = state == "off"
    # roots
    cv.rect(2, 13, 13, 15, "k")
    cv.rect(3, 13, 12, 14, "b")
    cv.rect(3, 13, 12, 13, "B")
    cv.rect(3, 14, 12, 14, "d")
    # trunk
    cv.rect(4, 2, 11, 13, "k")
    cv.rect(5, 3, 10, 12, "b")
    cv.rect(5, 3, 5, 12, "B")
    cv.rect(10, 3, 10, 12, "d")
    for x, y in ((7, 4), (8, 11), (6, 9), (9, 12)):
        cv.put(x, y, "d")
    # mossy top
    moss = ("x", "X", "X") if off else ("H", "G", "g")
    cv.rect(4, 1, 11, 2, "k")
    cv.rect(5, 1, 10, 2, moss[1])
    cv.rect(5, 1, 7, 1, moss[0])
    cv.rect(9, 2, 10, 2, moss[2])
    if not off:
        for x, y, ch in ((6, 0, "H"), (7, 0, "h"), (8, 0, "H"), (9, 0, "G")):
            cv.put(x, y, ch)
    # berry (the "lens")
    cv.rect(5, 5, 10, 10, "k")
    if state == "on0":
        cv.rect(6, 6, 9, 9, "R")
        cv.put(6, 6, "W")
        cv.put(7, 6, "W")
        cv.put(6, 7, "W")
    elif state == "on1":
        cv.rect(6, 6, 9, 9, "r")
        cv.rect(7, 7, 8, 8, "R")
        cv.put(6, 6, "R")
    else:
        cv.rect(6, 6, 9, 9, "S")
        cv.put(6, 6, "X")
        cv.put(9, 9, "x")
    # the vine leaving to the right
    cv.rect(11, 5, 15, 10, "K")
    body = ("X", "X", "x", "x") if off else ("H", "G", "G", "g")
    for i, ch in enumerate(body):
        cv.rect(11, 6 + i, 15, 6 + i, ch)
    # small thorns on the left side of the stake
    if not off:
        for y in (4, 9):
            cv.put(3, y, "T")
            cv.put(2, y, "R")
    return cv


# ---------------------------------------------------------------- flare

def draw_flare(seed):
    """Leaves and thorn bits flying off where a cube cuts the vine. Centred at (8, 8)."""
    rng = random.Random(seed)
    cv = Canvas(16, 16)
    dirs = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)]
    rng.shuffle(dirs)
    for dx, dy in dirs[: rng.randint(5, 7)]:
        length = rng.randint(2, 5) if (dx == 0 or dy == 0) else rng.randint(2, 4)
        for k in range(1, length + 1):
            x, y = 8 + dx * k, 8 + dy * k
            cv.put(x, y, ("H" if k % 2 else "G") if k < length else "T")
        if rng.random() < 0.6:
            cv.put(8 + dx * (length + 1), 8 + dy * (length + 1), "R")
    cv.rect(7, 7, 8, 8, "T")
    cv.put(6, 8, "H")
    cv.put(9, 7, "G")
    cv.put(8, 6, "h")
    cv.put(7, 9, "g")
    return cv


# ---------------------------------------------------------------- lever

def draw_switch(on):
    """Wooden lever on a mossy stump. A sprout on the left shows the state too: dead when off, green when on."""
    cv = Canvas(16, 16)
    # stump
    cv.rect(2, 10, 13, 15, "k")
    cv.rect(3, 11, 12, 14, "b")
    cv.rect(3, 11, 12, 11, "B")
    cv.rect(3, 14, 12, 14, "d")
    cv.rect(9, 12, 11, 13, "d")
    # moss on the stump
    for x in (3, 4, 5, 10, 11, 12):
        cv.put(x, 11, "H" if on else "X")
    # sprout
    cv.put(5, 10, "G" if on else "x")
    if on:
        cv.put(4, 9, "H")
        cv.put(6, 9, "H")
        cv.put(5, 9, "G")
    else:
        cv.put(4, 9, "x")
    # pivot
    cv.rect(7, 8, 10, 11, "k")
    cv.rect(8, 9, 9, 10, "b")
    cv.put(8, 9, "B")
    if on:
        cv.line(9, 9, 12, 4, "k")
        cv.line(8, 9, 11, 4, "B")
        # open flower: petals around a yellow centre
        for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
            cv.put(12 + dx, 2 + dy, "k")
        cv.rect(11, 0, 13, 4, "k")
        for x, y, ch in ((12, 0, "p"), (11, 1, "p"), (13, 1, "P"), (12, 1, "Y"), (11, 2, "P"), (12, 2, "y"), (13, 2, "P"), (12, 3, "q"), (11, 3, "q"), (13, 3, "q")):
            cv.put(x, y, ch)
    else:
        cv.line(8, 9, 4, 4, "k")
        cv.line(9, 9, 5, 4, "d")
        # closed bud: green sepals with a pink tip
        cv.rect(2, 0, 5, 4, "k")
        for x, y, ch in ((3, 0, "P"), (4, 0, "p"), (3, 1, "P"), (4, 1, "q"), (3, 2, "G"), (4, 2, "G"), (3, 3, "g"), (4, 3, "G")):
            cv.put(x, y, ch)
    return cv


def main(out_dir, preview_path=None):
    os.makedirs(out_dir, exist_ok=True)
    count = 0
    beams = []
    for i in range(6):
        cv = draw_beam(i)
        beams.append(cv)
        cv.save(os.path.join(out_dir, "beam_%d.png" % i))
        count += 1
    posts = {}
    for name, state in (("post_on_0", "on0"), ("post_on_1", "on1"), ("post_off", "off")):
        posts[name] = draw_post(state)
        posts[name].save(os.path.join(out_dir, name + ".png"))
        count += 1
    flares = []
    for i in range(4):
        cv = draw_flare(200 + i)
        flares.append(cv)
        cv.save(os.path.join(out_dir, "flare_%d.png" % i))
        count += 1
    sw = {True: draw_switch(True), False: draw_switch(False)}
    sw[True].save(os.path.join(out_dir, "switch_on.png"))
    sw[False].save(os.path.join(out_dir, "switch_off.png"))
    count += 2
    print("wrote", count, "sprites to", out_dir)

    if preview_path:
        # a row per frame: post, two beam tiles, mirrored post (as the barrier is built), on a sky blue background
        sky = (116, 190, 235, 255)
        rows = []
        for i in range(6):
            row_cv = Canvas(16 + 64 * 2 + 16, 16)
            for y in range(16):
                for x in range(16):
                    row_cv.px[y][x] = posts["post_on_0"].px[y][x]
                    row_cv.px[y][16 + 128 + x] = posts["post_on_1"].px[y][15 - x]
                for x in range(64):
                    row_cv.px[y][16 + x] = beams[i].px[y][x]
                    row_cv.px[y][16 + 64 + x] = beams[i].px[y][x]
            rows.append(row_cv)
        scale = 6
        out = [[sky] * (16 + 128 + 16 + 4) for _ in range(len(rows) * 17 + 17 * 2)]
        for ri, row_cv in enumerate(rows):
            for y in range(16):
                for x in range(row_cv.w):
                    c = row_cv.px[y][x]
                    if c != ".":
                        out[ri * 17 + y][x + 2] = PALETTE[c]
        extra = [posts["post_off"], sw[False], sw[True]] + flares
        for i, cv in enumerate(extra):
            for y in range(16):
                for x in range(16):
                    c = cv.px[y][x]
                    if c != ".":
                        out[len(rows) * 17 + y][2 + i * 17 + x] = PALETTE[c]
        # scale
        scaled = []
        for row in out:
            big = [px for px in row for _ in range(scale)]
            for _ in range(scale):
                scaled.append(big)
        write_png(preview_path, len(scaled[0]), len(scaled), scaled)
        print("preview:", preview_path)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out", sys.argv[2] if len(sys.argv) > 2 else None)
