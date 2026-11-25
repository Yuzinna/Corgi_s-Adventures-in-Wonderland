"""The painters of make_terrain_tiles.py: lumpy ground (earth, rose rock, basalt), bricks, lava, thin ledges and the animated scenery."""
import math

from make_color_props import Canvas
from terrain_lib import T, Painter, Geom, h, rgb, lit_side


# ------------------------------------------------------------------ lumpy ground (earth, rose rock, basalt)

def lumps(variant, n=3, jitter=1.8, seed=0):
    """Periodic (wraps every 16 px) jittered-grid seeds for lumpy textures, so neighbouring tiles continue each other."""
    seeds = []
    for j in range(n):
        for i in range(n):
            sx = (i + 0.5) * T / n + (h(i, j, variant * 7 + seed + 1) - 0.5) * 2 * jitter
            sy = (j + 0.5) * T / n + (h(i, j, variant * 7 + seed + 2) - 0.5) * 2 * jitter
            seeds.append((sx, sy, i + j * n))
    return seeds


def lump_at(seeds, x, y):
    """(cell index, dx, dy to its seed, gap between the nearest and second nearest distance, index of the second nearest cell)"""
    best = second = 99.0
    bi, bdx, bdy, si = 0, 0.0, 0.0, 0
    for sx, sy, idx in seeds:
        dx = x + 0.5 - sx
        dy = y + 0.5 - sy
        dx -= T * round(dx / T)
        dy -= T * round(dy / T)
        dist = math.hypot(dx, dy)
        if dist < best:
            second, si = best, bi
            best, bi, bdx, bdy = dist, idx, dx, dy
        elif dist < second:
            second, si = dist, idx
    return bi, bdx, bdy, second - best, si


class Pal:
    def __init__(self, **kw):
        self.__dict__.update({k: rgb(v) if isinstance(v, str) else v for k, v in kw.items()})


MEADOW = Pal(out="#1F1016", cap_out="#0E3B2F", cap_hi="#5BE39A", cap_l="#1EBC73", cap_m="#239063", cap_d="#165A4C",
             l="#9E5639", l2="#8A4733", m="#6E3027", d="#412429", dd="#2A171D",
             feat_a="#8A7B90", feat_b="#625565", feat_c="#3E3546")
PINK = Pal(out="#2A1030", cap_out="#5C2A63", cap_hi="#FFFFFF", cap_l="#FFE3EF", cap_m="#F4B3D2", cap_d="#C77AA8",
           l="#E08FB8", l2="#C46C9C", m="#9A4A7E", d="#5E2A5C", dd="#3A1840",
           feat_a="#FFE3F0", feat_b="#FF9CCB", feat_c="#D45FA0")
BASALT = Pal(out="#0C0810", cap_out="#0C0810", cap_hi="#0C0810", cap_l="#0C0810", cap_m="#0C0810", cap_d="#0C0810",
             l="#5B4A68", l2="#463754", m="#2E2339", d="#1D1526", dd="#120C18",
             crack_a="#FF5A1F", crack_b="#FFB02E", crack_c="#FFE9A0", crack_d="#B3260F",
             feat_a="#5B4A68", feat_b="#2E2339", feat_c="#1D1526")


class Lumpy(Painter):
    """Ground made of lumps with a lit upper left. Optional cap (grass / frost) on every upward-facing edge, optional glowing cracks."""

    def __init__(self, pal, cap=False, depth=(4, 7), cracks=False, feature="pebble", lip=False, corner_radius=3.0):
        self.pal, self.cap, self.depth, self.cracks, self.feature, self.lip = pal, cap, depth, cracks, feature, lip
        self.corner_radius = corner_radius

    def prepare(self, g, variant, frame):
        lo, hi = self.depth
        depth = []
        x = 0
        while x < T:
            run = 2 + int(h(x, variant, 11) * 2)
            d = lo + int(h(x, variant, 12) * (hi - lo + 1))
            depth += [d] * run
            x += run
        depth = depth[:T]
        p = self.pal
        feat = {}
        for i in range(1 if self.feature == "crystal" else 2):
            if self.feature == "crystal" and h(i, variant, 34) < 0.5:
                continue
            fx = 3 + int(h(i, variant, 31) * 9)
            fy = 6 + int(h(i, variant, 32) * 7)
            kind = int(h(i, variant, 33) * 2)
            if self.feature == "crystal":
                cells = {(1, 0): p.feat_a, (0, 1): p.feat_a, (1, 1): p.cap_hi, (2, 1): p.feat_b, (1, 2): p.feat_b, (2, 2): p.feat_c}
            elif kind == 0:
                cells = {(0, 0): p.feat_b, (1, 0): p.feat_a, (2, 0): p.feat_b, (0, 1): p.feat_c, (1, 1): p.feat_b, (2, 1): p.feat_c}
            else:
                cells = {(0, 0): p.d, (1, 1): p.d, (2, 1): p.d, (3, 2): p.d, (4, 2): p.d, (-1, -1): p.d}
            if self.cracks:
                cells = {}
            if cells and all(g.inside(fx + cx, fy + cy, 4) and g.dtop[(fx + cx, fy + cy)] > 7 for cx, cy in cells):
                for (cx, cy), col in cells.items():
                    feat[(fx + cx, fy + cy)] = col
        if self.cracks:
            feat = self.veins(g, variant)
        return depth, lumps(variant), feat

    def veins(self, g, variant):
        """Glowing cracks: one or two wandering veins of 7..12 px that stay clear of the tile border (so every variant fits next to every other)."""
        p = self.pal
        dirs = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)]
        core = {}
        for k in range(2):
            if h(k, variant, 90) < 0.3:
                continue
            x = 3 + int(h(k, variant, 91) * 10)
            y = 3 + int(h(k, variant, 92) * 10)
            di = int(h(k, variant, 93) * 8)
            for step in range(7 + int(h(k, variant, 94) * 6)):
                if not g.inside(x, y, 3) or not (2 <= x <= 13 and 2 <= y <= 13):
                    break
                r = h(x, y, variant + 96)
                core[(x, y)] = p.crack_c if r < 0.1 else (p.crack_b if r < 0.4 else p.crack_a)
                t = h(step, k * 7 + variant, 95)
                if t < 0.3:
                    di = (di + 1) % 8
                elif t < 0.6:
                    di = (di - 1) % 8
                x, y = x + dirs[di][0], y + dirs[di][1]
        feat = dict(core)
        for (x, y) in core:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                q = (x + dx, y + dy)
                if q not in core and g.inside(q[0], q[1], 2) and h(q[0], q[1], variant + 97) < 0.6:
                    feat[q] = p.crack_d
        return feat

    def pixel(self, g, x, y, variant, frame, ctx):
        depth, seeds, feat = ctx
        p = self.pal
        d = g.d[(x, y)]
        c = g.dtop[(x, y)]
        t = depth[x]
        in_cap = self.cap and c <= t
        if d <= 1.0:
            return p.cap_out if in_cap else p.out
        if in_cap:
            f = (c - 2) / max(1.0, t - 2)
            r = h(x, y, variant + 3)
            if c >= t:
                return p.cap_d
            if f < 0.2:
                return p.cap_hi if r < 0.25 else p.cap_l
            if f < 0.55:
                return p.cap_l if r < 0.55 else p.cap_m
            return p.cap_m if r < 0.7 else p.cap_d
        if self.cap and c == t + 1:
            return p.dd
        side = lit_side(g, x, y)
        if d < 2.0:
            return p.l if side > 0 else (p.d if side < 0 else p.m)
        if (x, y) in feat:
            return feat[(x, y)]
        idx, dx, dy, gap, idx2 = lump_at(seeds, x, y)
        if d < 3.0 and side < 0:
            return p.d if h(x, y, variant + 9) < 0.5 else p.m
        if gap < 0.9:
            return p.d if h(x, y, variant + 8) < 0.65 else p.m
        tone = h(idx, variant, 41)
        lit = (dx + dy * 1.2) < -1.2
        if self.lip and 1 < c < 4:
            return p.l if h(x, y, variant + 20) < 0.4 else p.m
        if lit:
            return p.l if tone > 0.35 else p.l2
        return p.m if tone > 0.12 else p.d


# ------------------------------------------------------------------ bricks

STONE = Pal(out="#1C1522", l="#9A91A5", l2="#837A90", m="#625565", d="#3E3546", mortar="#2A2233",
            moss_l="#1EBC73", moss_m="#239063", moss_d="#165A4C")
EMBER = Pal(out="#0C0810", l="#5E4B70", l2="#4B3B5C", m="#3A2D47", d="#241A2E", mortar="#150E1C",
            glow_a="#FF5A1F", glow_b="#FFB02E")


class Brick(Painter):
    """Bricks in two courses of 8 px (every other course shifted by 4), so the pattern runs through neighbouring tiles."""
    corner_radius = 2.0

    def __init__(self, pal, moss=False, ember=False):
        self.pal, self.moss, self.ember = pal, moss, ember

    def prepare(self, g, variant, frame):
        mt = []
        x = 0
        while x < T:
            run = 2 + int(h(x, variant, 61) * 2)
            mt += [2 + int(h(x, variant, 62) * 3)] * run
            x += run
        return mt[:T]

    def pixel(self, g, x, y, variant, frame, ctx):
        p = self.pal
        d = g.d[(x, y)]
        c = g.dtop[(x, y)]
        if d <= 1.0:
            return p.out
        if self.moss and c <= ctx[x]:
            if c >= ctx[x]:
                return p.moss_d
            return p.moss_l if h(x, y, variant + 4) < 0.35 else p.moss_m
        course, yy = divmod(y, 8)
        off = 0 if course % 2 == 0 else 4
        xx = (x + off) % 8
        brick = ((x + off) // 8, course)
        if yy == 7 or xx == 7:
            if self.ember and h(x, y, variant + 77) < 0.08:
                return p.glow_a if h(x, y, variant + 78) < 0.7 else p.glow_b
            return p.mortar
        tone = h(brick[0] % 2, brick[1], variant + 5)
        base = p.m if tone < 0.55 else p.l2
        if yy == 0 or xx == 0:
            return p.l if base is p.l2 else p.l2
        if yy == 6 or xx == 6:
            return p.d if base is p.m else p.m
        r = h(x, y, variant + 6)
        if r < 0.07:
            return p.d
        if r < 0.11:
            return p.l2
        return base


# ------------------------------------------------------------------ lava

LAVA_OUT = rgb("#2B0A0C")
LAVA = [rgb(c) for c in ("#FFF4B8", "#FFD95A", "#FFA526", "#FF6A13", "#D4290F", "#A31A0B", "#7A1209")]
# 0 white-hot  1 yellow  2 amber  3 orange  4 red  5 deep red  6 darkest
FRAMES = 8


def lava_field(x, y, frame):
    """Heat 0..1, periodic in x and y (16 px) and in time (8 frames): two diagonal waves bent by a slow swirl, so no lattice shows."""
    t = frame * 2 * math.pi / FRAMES
    wx = x + 2.6 * math.sin(2 * math.pi * y / 16.0 + t)
    wy = y + 2.6 * math.sin(2 * math.pi * x / 16.0 - t)
    a = math.sin(2 * math.pi * (wx / 16.0 + wy / 16.0) + t)
    b = math.sin(2 * math.pi * (wx / 16.0 - wy / 16.0) - 2 * t)
    return 0.5 + (a + 0.8 * b) / 3.6


class LavaPainter(Painter):
    corner_radius = 2.0
    BUBBLES = [(11, 7, 3)]

    def pixel(self, g, x, y, variant, frame, ctx):
        d = g.d[(x, y)]
        c = g.dtop[(x, y)]
        # the surface waves up and down by one pixel, the crest travelling right 2 px per frame
        wave = 1 if math.sin(2 * math.pi * (x / 8.0 - frame / float(FRAMES) * 2)) > 0.25 else 0
        if c <= 7:
            row = c - wave                    # 1 = the first lava row under the (waving) surface
            if row <= 0:
                return None
            if row == 1:
                return LAVA[0] if (x + frame * 2) % 8 < 2 else LAVA[1]
            if row == 2:
                return LAVA[1] if h(x, y, frame) < 0.22 else LAVA[2]
            if row == 3 and h(x, y, frame + 9) < 0.4:
                return LAVA[3]
        if d <= 1.0:
            return LAVA_OUT                   # sides and bottom: dark crust
        if d < 2.0 and c > 7:
            return LAVA[5] if h(x, y, 9) < 0.5 else LAVA[4]
        for bx, by, f0 in self.BUBBLES:       # bubbles popping
            k = (frame - f0) % FRAMES
            if k < 4 and g.d.get((bx, by), 0) >= 4:
                dx, dy = x - bx, y - by
                if k == 0 and dx == 0 and dy == 0:
                    return LAVA[1]
                if k == 1 and abs(dx) + abs(dy) <= 1:
                    return LAVA[1] if (dx, dy) == (0, 0) else LAVA[2]
                if k == 2 and max(abs(dx), abs(dy)) == 1 and abs(dx) + abs(dy) <= 2:
                    return LAVA[0] if abs(dx) + abs(dy) == 1 else LAVA[2]
                if k == 3 and max(abs(dx), abs(dy)) == 2 and abs(dx) + abs(dy) == 2:
                    return LAVA[3]
        hv = lava_field(x, y, frame)
        depth_shade = min(1.0, max(0.0, (c - 3) / 10.0)) if c < 99 else 0.55
        v = hv - depth_shade * 0.25
        if v > 0.8:
            return LAVA[2]
        if v > 0.58:
            return LAVA[3]
        if v > 0.36:
            return LAVA[4]
        if v > 0.16:
            return LAVA[5]
        return LAVA[6]


class LavaFallPainter(Painter):
    """A 14 px wide stream: dark crust at both sides, bright stripes that run down 2 px per frame."""
    corner_radius = 0

    def __init__(self, kind):
        self.kind = kind   # top, mid, end, single

    def pixel(self, g, x, y, variant, frame, ctx):
        if x in (0, 15):
            return None
        if x in (1, 14):
            return LAVA_OUT
        if x in (2, 13):
            return LAVA[5]
        k = self.kind
        if k in ("top", "single") and y < 3:
            return LAVA[0] if y == 0 else (LAVA[1] if y == 1 else LAVA[2])
        if k in ("end", "single") and y >= 12:
            if h(x, y, frame + 3) < 0.35 + (y - 12) * 0.2:       # the stream breaks into drops
                return None
        ph = (y + frame * 2) / 16.0
        v = 0.5 + 0.3 * math.sin(2 * math.pi * (ph + math.sin(x * 0.8) * 0.12)) + 0.2 * math.sin(2 * math.pi * (ph * 2 + x / 14.0))
        if v > 0.88:
            return LAVA[1]
        if v > 0.7:
            return LAVA[2]
        if v > 0.45:
            return LAVA[3]
        if v > 0.28:
            return LAVA[4]
        return LAVA[5]


# ------------------------------------------------------------------ thin ledge

def ledge_geom(kind, variant):
    """A ledge about 9-11 px tall hanging from the top of the tile. kind: single / left / mid / right."""
    left = kind in ("mid", "right")
    right = kind in ("mid", "left")
    size = 3 * T
    empty = [[True] * size for _ in range(size)]

    def bottom(xm):
        return 8 + int(h(xm // 4, variant, 71) * 3)      # runs of 4 px, 8..10 rows tall

    for px in range(-T, 2 * T):
        cell = px // T
        if not (cell == 0 or (cell == -1 and left) or (cell == 1 and right)):
            continue
        for py in range(0, bottom(px % T) + 1):
            empty[py + T][px + T] = False
    if not left:                                   # round the open ends
        empty[T][T] = True
        empty[bottom(0) + T][T] = True
    if not right:
        empty[T][2 * T - 1] = True
        empty[bottom(T - 1) + T][2 * T - 1] = True
    return Geom.custom(empty)


# ------------------------------------------------------------------ animated scenery (16x16, bottom aligned, no outline like the Grasslands tufts)

G_D = rgb("#165A4C")
G_M = rgb("#239063")
G_L = rgb("#1EBC73")
G_HI = rgb("#5BE39A")


def sway(f, phase=0.0, amp=1.0, frames=4):
    return amp * math.sin(2 * math.pi * f / frames + phase)


def draw_blade(cv, x0, height, bend, cols):
    """A one pixel blade from the ground (y = 15) up; the tip leans by `bend` pixels."""
    for i in range(height):
        t = i / float(max(1, height - 1))
        x = int(round(x0 + bend * t * t))
        y = 15 - i
        col = cols[0] if i < height * 0.35 else (cols[1] if i < height - 1 else cols[2])
        cv.set(x, y, col)


def grass_tuft(f, tall=False):
    cv = Canvas(T, T)
    n = 7
    for i in range(n):
        x0 = 1 + i * 2 + (i % 2)
        hgt = (8 + int(h(i, 1, 5 if tall else 4) * 6)) if tall else (4 + int(h(i, 1, 4) * 4))
        bend = sway(f, i * 0.9, 1.6 if tall else 1.2)
        cols = (G_D, G_M, G_HI if h(i, 2, 3) < 0.5 else G_L)
        draw_blade(cv, x0, hgt, bend, cols)
    return cv


FLOWERS = {
    "pink": ("#FFB3D9", "#F277B5", "#C74A8C", "#FFD65C"),
    "yellow": ("#FFF0A0", "#FFD65C", "#E0A83C", "#E07B1A"),
    "white": ("#FFFFFF", "#DCE6EE", "#AFC0CC", "#FFD65C"),
    "blue": ("#BBD4FF", "#6FA8FF", "#4A6FD0", "#FFD65C"),
}


def flower_patch(f, colour):
    hi, mid, lo, centre = [rgb(c) for c in FLOWERS[colour]]
    cv = Canvas(T, T)
    for i, x0 in enumerate((2, 6, 9, 13)):                    # small grass between the flowers
        draw_blade(cv, x0, 3 + (i % 2) * 2, sway(f, i * 1.3, 1.0), (G_D, G_M, G_L))
    for x0, hgt, ph in ((5, 8, 0.0), (11, 11, 1.7)):
        bend = sway(f, ph, 1.4)
        draw_blade(cv, x0, hgt, bend, (G_M, G_M, G_M))
        tip_x = int(round(x0 + bend))
        tip_y = 15 - hgt + 1
        for dx, dy, col in ((0, -1, hi), (-1, 0, hi), (1, 0, mid), (0, 1, lo), (0, 0, centre)):
            cv.set(tip_x + dx, tip_y + dy, col)
        cv.set(int(round(x0 + bend * 0.2)) + 1, 15 - hgt // 2, G_L)   # a leaf
    return cv


def vine_piece(kind, f):
    """Hanging vine. The stem sways with a period of 16 px and 4 frames, so pieces stack without a seam."""
    cv = Canvas(T, T)
    rows = range(T)
    last = {"top": 15, "mid": 15, "end": 10, "single": 8}[kind]
    first = {"top": 0, "mid": 0, "end": 0, "single": 0}[kind]
    for y in rows:
        if y > last:
            break
        x = 8 + int(round(1.3 * math.sin(2 * math.pi * (y / 16.0 + f / 4.0))))
        cv.set(x, y, G_D)
        cv.set(x + 1, y, G_M if y % 3 else G_L)
    # leaves, alternating sides every 6 px (y = 3 left, y = 9 right, y = 15 left ...)
    for y, side in ((3, -1), (9, 1), (14, -1)):
        if y > last - (1 if kind in ("end", "single") else 0):
            continue
        x = 8 + int(round(1.3 * math.sin(2 * math.pi * (y / 16.0 + f / 4.0))))
        lift = int(round(sway(f, 0.8 + y, 0.8)))
        for i in range(1, 4):
            lx = x + (side * i if side < 0 else i + 1)
            cv.set(lx, y + lift + (i // 3), G_M)
            cv.set(lx, y + lift + (i // 3) - 1, G_L if i < 3 else G_M)
        cv.set(x + (side * 4 if side < 0 else 5), y + lift + 1, G_D)
    if kind in ("top", "single"):                                # fixed to the ceiling: a darker knot
        for x in range(6, 11):
            cv.set(x, 0, G_D)
        for x in range(7, 10):
            cv.set(x, 1, G_D)
    if kind in ("end", "single"):                                # a pink bud at the tip
        x = 8 + int(round(1.3 * math.sin(2 * math.pi * (last / 16.0 + f / 4.0))))
        for dx, dy, col in ((0, 1, rgb("#C74A8C")), (1, 1, rgb("#F277B5")), (0, 2, rgb("#F277B5")), (1, 2, rgb("#FFB3D9")), (1, 3, rgb("#C74A8C"))):
            cv.set(x + dx, last + dy, col)
    return cv
