"""
Generates the forest scenery sprites: a small tree, a tree stump, an enormous ancient tree and two piles of leaves.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py.

Style: matches the "Platformer Tileset - Pixelart Grasslands" decor sheet the meadow rooms already use (Tree1, Tree2, Bush, TreeStump).
  * 8 pixels per unit (the decor sheet is 8 PPU, so a pixel here is twice as big as in the 16 PPU props).
  * Foliage is built from small leaf clumps in three greens (#1EBC73 light, #239063 mid, #165A4C dark) with dark speckles and a
    dark grey-green outline (#313638) that is broken on the lit side, light from the upper left. No black outline.
  * Bark is three browns (#9E5639 light, #6E3027 body, #412429 outline / grooves).
  * Two tones are added that the decor sheet does not have: pale cut wood for the stump top and a little orange for the leaf piles.

Output (transparent PNGs) in <output_dir>. The bottom row of every sprite is the ground line (the prefabs pivot there).
  forest_small_tree.png      26x38  young tree, round crown, flared foot
  forest_stump.png           28x20  cut stump with growth rings
  forest_ancient_tree.png    96x160 enormous gnarled tree: flared roots, hollow, three limbs, heavy crown (12 x 20 units)
  forest_leaf_pile_a.png     36x14  pile of fallen leaves
  forest_leaf_pile_b.png     22x9   smaller pile

Usage:  python -B make_forest_decor.py <output_dir> [preview_png]
  preview_png (optional) is a contact sheet; keep it outside Assets/.
"""
import math
import os
import random
import sys

from make_color_props import Canvas, write_png, make_preview, CLEAR

# --- colours (taken from Assets/02_Resources/texture/Platformer Tileset - Pixelart Grasslands/.../Decor.png) ---
OUT = (0x31, 0x36, 0x38, 255)        # dark grey-green outline and crevices
LEAF_L = (0x1E, 0xBC, 0x73, 255)
LEAF_M = (0x23, 0x90, 0x63, 255)
LEAF_D = (0x16, 0x5A, 0x4C, 255)
BARK_O = (0x41, 0x24, 0x29, 255)     # bark outline, grooves
BARK = (0x6E, 0x30, 0x27, 255)       # bark body
BARK_L = (0x9E, 0x56, 0x39, 255)     # bark light
HOLE = (0x15, 0x12, 0x17, 255)       # hollow, darkest
# added tones
WOOD_PALE = (0xC9, 0x8E, 0x62, 255)  # cut wood
LEAF_ORANGE = (0xC9, 0x79, 0x2E, 255)
LEAF_BROWN = (0x9E, 0x56, 0x39, 255)

DARKER = {LEAF_L: LEAF_M, LEAF_M: LEAF_D, LEAF_D: OUT, LEAF_ORANGE: LEAF_BROWN, LEAF_BROWN: BARK}   # one step darker, for leaf undersides

LIGHT = (-0.55, -0.83)               # direction the light comes FROM (upper left)
TONES = [LEAF_D, LEAF_M, LEAF_L]     # dark -> light


def h(x, y, seed=0):
    """Deterministic hash to [0, 1)."""
    n = (x * 73856093) ^ (y * 19349663) ^ (seed * 83492791)
    n = (n ^ (n >> 13)) * 1274126177
    n ^= n >> 16
    return (n & 0xFFFF) / 65536.0


# ------------------------------------------------------------------ shapes

def ellipse_mask(w, hgt, cx, cy, rx, ry, rng, wobble=0.0, bumps_n=40):
    """Set of (x, y) inside an ellipse. wobble adds a per-angle bump to the radius (scalloped edge)."""
    bumps = [1.0 + wobble * (rng.random() * 2 - 1) for _ in range(bumps_n)]
    pts = set()
    for y in range(max(0, int(cy - ry - 3)), min(hgt, int(cy + ry + 4))):
        for x in range(max(0, int(cx - rx - 3)), min(w, int(cx + rx + 4))):
            dx, dy = (x - cx) / rx, (y - cy) / ry
            d = math.hypot(dx, dy)
            ang = (math.atan2(dy, dx) + math.pi) / (2 * math.pi) * bumps_n
            i0 = int(ang)
            f = ang - i0
            b = bumps[i0 % bumps_n] * (1 - f) + bumps[(i0 + 1) % bumps_n] * f
            if d <= b:
                pts.add((x, y))
    return pts


def disc(cx, cy, r):
    pts = set()
    ri = int(math.ceil(r))
    for y in range(int(cy) - ri, int(cy) + ri + 1):
        for x in range(int(cx) - ri, int(cx) + ri + 1):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                pts.add((x, y))
    return pts


def stroke(points, w0, w1, steps_per_px=1.0):
    """Thick tapered polyline: stamps discs along the path. points = [(x, y), ...], width goes from w0 to w1."""
    pts = set()
    total = sum(math.hypot(points[i + 1][0] - points[i][0], points[i + 1][1] - points[i][1]) for i in range(len(points) - 1))
    done = 0.0
    for i in range(len(points) - 1):
        (x0, y0), (x1, y1) = points[i], points[i + 1]
        seg = math.hypot(x1 - x0, y1 - y0)
        n = max(1, int(seg * steps_per_px * 2))
        for k in range(n + 1):
            t = k / n
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            f = (done + seg * t) / total if total else 0
            pts |= disc(x, y, (w0 + (w1 - w0) * f) / 2.0)
        done += seg
    return pts


def n4(x, y):
    return ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1))


# ------------------------------------------------------------------ foliage

def foliage(c, blobs, seed, clump=2.1, edge_wobble=0.1, scallops=0.6, ground_limit=None):
    """
    Draws leaf clumps. blobs = [(cx, cy, rx, ry), ...]. Returns the set of painted pixels.
    The union of the ellipses (plus small bumps along the edge) is split into small clumps (nearest random centre). Every clump gets
    one green by how much its normal faces the light and by its height in the whole crown, then single pixels are flipped one tone
    up or down for the speckled look. The boundary gets the dark outline (heavy on the shadow side, broken on the lit side) and
    a few dark crevice pixels are sprinkled between clumps.
    """
    rng = random.Random(seed)
    mask = set()
    for (cx, cy, rx, ry) in blobs:
        mask |= ellipse_mask(c.w, c.h, cx, cy, rx, ry, rng, edge_wobble)
    if not mask:
        return mask

    # little leaf bumps along the edge: scalloping
    edge = [p for p in mask if any(q not in mask for q in n4(*p))]
    for _ in range(int(len(edge) * scallops / 6)):
        x, y = rng.choice(edge)
        mask |= disc(x + rng.uniform(-0.8, 0.8), y + rng.uniform(-0.8, 0.8), rng.choice((1.3, 1.6, 2.0)))
    mask = {p for p in mask if 0 <= p[0] < c.w and 0 <= p[1] < c.h}

    xs = [p[0] for p in mask]
    ys = [p[1] for p in mask]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    span_y = float(max(1, y1 - y0))

    n_clumps = max(5, int(len(mask) / (clump * clump * 2.0)))
    centres, tries = [], 0
    while len(centres) < n_clumps and tries < n_clumps * 40:
        tries += 1
        p = (rng.randint(x0, x1), rng.randint(y0, y1))
        if p in mask and all((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2 >= (clump * 0.75) ** 2 for q in centres):
            centres.append(p)

    def clump_of(x, y):
        bi, bd = 0, 1e9
        for i, (qx, qy) in enumerate(centres):
            d = (x - qx) ** 2 + (y - qy) ** 2 * 1.2
            if d < bd:
                bi, bd = i, d
        return bi

    owner = {p: clump_of(*p) for p in mask}
    level = []                                   # tone index 0 dark, 1 mid, 2 light, per clump
    for (qx, qy) in centres:
        best, best_d = None, 1e9
        for (cx, cy, rx, ry) in blobs:
            d = ((qx - cx) / rx) ** 2 + ((qy - cy) / ry) ** 2
            if d < best_d:
                best, best_d = (cx, cy, rx, ry), d
        cx, cy, rx, ry = best
        nx, ny = (qx - cx) / rx, (qy - cy) / ry
        lit = nx * LIGHT[0] + ny * LIGHT[1]
        height = 0.5 - (qy - y0) / span_y        # +0.5 at the top of the crown, -0.5 at the bottom
        v = 0.7 * lit + 0.9 * height + 0.5 * (rng.random() * 2 - 1)
        level.append(2 if v > 0.34 else (1 if v > -0.30 else 0))

    def tone_idx(x, y):
        i = level[owner[(x, y)]]
        r = h(x, y, seed + 5)
        if r < 0.10 and i > 0:
            i -= 1
        elif r > 0.93 and i < 2:
            i += 1
        return i

    boundary = []
    for (x, y) in mask:
        c.set(x, y, TONES[tone_idx(x, y)])
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in mask:
                boundary.append((x, y, dx, dy))
                break

    for (x, y, dx, dy) in boundary:
        lit_side = (dx < 0) or (dy < 0)
        keep = 0.5 if lit_side else 0.96
        if h(x, y, seed) < keep:
            c.set(x, y, OUT)
        else:
            c.set(x, y, LEAF_D)

    # crevices between clumps (more on the dark clumps), and dark specks inside
    for (x, y) in mask:
        a = owner[(x, y)]
        for dx, dy in ((1, 0), (0, 1)):
            q = (x + dx, y + dy)
            if q in mask and owner[q] != a:
                dark = level[owner[q]] == 0 or level[a] == 0
                if h(x, y, seed + 7) < (0.34 if dark else 0.10):
                    c.set(q[0], q[1], OUT)
        if level[a] <= 1 and h(x, y, seed + 9) < 0.035:
            c.set(x, y, LEAF_D)
    return mask


# ------------------------------------------------------------------ bark

def bark(c, mask, seed, grooves=0.17, protect=None):
    """
    Paints a set of pixels as bark. Boundary pixels get the dark outline. Inside, tones follow how far the pixel is from the lit
    edge across the piece's thinner direction (light bark near the lit left / top edge, body in the middle, dark streaks on the
    shadow side). Tones come in short vertical runs (ridges) instead of single noisy pixels.
    """
    protect = protect or set()

    def inside(p):
        return p in mask or p in protect

    def run(x, y, dx, dy):
        n = 0
        while (x + dx * (n + 1), y + dy * (n + 1)) in mask and n < 40:
            n += 1
        return n

    for (x, y) in mask:
        if any(not inside(q) for q in n4(x, y)):
            c.set(x, y, BARK_O)
            continue
        dl, dr = run(x, y, -1, 0), run(x, y, 1, 0)
        dt, db = run(x, y, 0, -1), run(x, y, 0, 1)
        sh, sv = dl + dr + 1, dt + db + 1
        u = dl / float(sh) if sh <= sv else dt / float(sv)
        ridge = h(x, y // 4, seed)                  # same value for 4 rows: short vertical ridges
        ridge2 = h(x // 2, y // 7, seed + 3)        # longer, wider grooves
        if u < 0.28:
            col = BARK_L if ridge < 0.55 else BARK
        elif u < 0.66:
            col = BARK_O if ridge2 < grooves else (BARK_L if ridge < 0.10 else BARK)
        else:
            col = BARK_O if (ridge2 < grooves * 2.2 or ridge < 0.22) else BARK
        c.set(x, y, col)


def moss_patch(c, cx, cy, r, mask, seed):
    """One coherent patch of moss: light on the upper left, dark on the lower right, speckled edge, clipped to mask."""
    for (x, y) in disc(cx, cy, r):
        if (x, y) not in mask:
            continue
        edge = any(q not in disc_cache(cx, cy, r) for q in n4(x, y))
        s = ((x - cx) * LIGHT[0] + (y - cy) * LIGHT[1]) / max(1.0, r)
        s += 0.35 * (h(x, y, seed) * 2 - 1)
        if edge and h(x, y, seed + 1) < 0.35:
            continue
        c.set(x, y, LEAF_L if s > 0.35 else (LEAF_M if s > -0.30 else LEAF_D))


_disc_cache = {}


def disc_cache(cx, cy, r):
    key = (cx, cy, r)
    if key not in _disc_cache:
        _disc_cache[key] = disc(cx, cy, r)
    return _disc_cache[key]


def moss(c, mask, seed, patches, region=None, radii=(2.2, 2.8, 3.4)):
    rng = random.Random(seed)
    pts = sorted(p for p in mask if region is None or region(p))
    for _ in range(patches):
        if not pts:
            break
        cx, cy = rng.choice(pts)
        moss_patch(c, cx, cy, rng.choice(radii), mask, rng.randint(0, 999))


def jitter_edge(mask, seed, amount=1, knobs=0, knob_r=(2.0, 3.2)):
    """Makes a silhouette less regular: row-wise sideways noise plus a few knobs bulging from the edge."""
    rng = random.Random(seed)
    out = set(mask)
    edge = [p for p in mask if any(q not in mask for q in n4(*p))]
    for _ in range(knobs):
        x, y = rng.choice(edge)
        out |= disc(x + rng.uniform(-1.2, 1.2), y + rng.uniform(-1.2, 1.2), rng.uniform(*knob_r))
    for (x, y) in edge:
        r = h(x, y, seed)
        if r < 0.16:
            for q in n4(x, y):
                if h(q[0], q[1], seed + 1) < 0.35:
                    out.add(q)
        elif r > 0.90 and (x, y) in out:
            out.discard((x, y))
    return out


# ------------------------------------------------------------------ the pieces

def make_small_tree():
    c = Canvas(26, 38)
    trunk = set()
    for y in range(23, 38):
        t = (y - 23) / 14.0
        cx = 13 + 0.6 * math.sin(t * 2.4)
        half = 2.0 + 2.8 * (t ** 3.2)
        for x in range(int(round(cx - half)), int(round(cx + half)) + 1):
            trunk.add((x, y))
    trunk = jitter_edge(trunk, 3, knobs=0)
    trunk = {p for p in trunk if p[1] < 38}
    bark(c, trunk, 21, grooves=0.16)
    branch = stroke([(13, 28), (18, 22)], 2.4, 1.6)
    bark(c, branch - trunk, 22)
    foliage(c, [(13, 13.5, 11.5, 10.5), (6.5, 17, 6.0, 5.5), (19.5, 17, 6.0, 5.5), (13, 6.5, 7.0, 5.5)],
            5, clump=2.0, edge_wobble=0.12)
    return c


def make_stump():
    c = Canvas(28, 20)
    rng = random.Random(31)
    body = set()
    cx = 14.0
    for y in range(6, 20):
        t = (y - 6) / 13.0
        half = 8.2 + 4.8 * (t ** 3)
        for x in range(int(round(cx - half)), int(round(cx + half)) + 1):
            body.add((x, y))
    body |= stroke([(5, 17.5), (1.2, 19)], 3.4, 1.4)
    body |= stroke([(23, 17.5), (26.8, 19)], 3.4, 1.4)
    body = jitter_edge(body, 4)
    body = {p for p in body if 0 <= p[0] < 28 and 5 <= p[1] < 20}
    bark(c, body, 41, grooves=0.2)
    top = ellipse_mask(28, 20, 14, 6.2, 9.4, 4.2, rng, 0.0)
    for (x, y) in top:
        c.set(x, y, WOOD_PALE)
    for k in (0.68, 0.38):
        for (x, y) in top:
            d = math.hypot((x - 14) / 9.4, (y - 6.2) / 4.2)
            if abs(d - k) < 0.085:
                c.set(x, y, BARK_L)
    c.set(14, 6, BARK_L)
    c.set(15, 6, BARK_L)
    for (x, y) in top:
        if any(q not in top for q in n4(x, y)):
            c.set(x, y, BARK_O if (y >= 6 or h(x, y, 5) < 0.5) else BARK_L)
    return c


def make_ancient_tree():
    W, H = 96, 160
    c = Canvas(W, H)
    rng = random.Random(77)
    ground = 159

    def trunk_cx(y):
        return 48 + 2.6 * math.sin((y - 70) / 21.0)

    def trunk_hw(y):
        t = ground - y
        if t < 0:
            return 0
        flare = 24.0 * math.exp(-t / 9.5)
        body = 14.5 - 2.0 * (t / 80.0) if t <= 80 else 12.5
        # slow wobble down the trunk so the edge is not a clean curve
        return body + flare + 1.3 * math.sin(t / 7.0) + 0.9 * math.sin(t / 3.1 + 1.3)

    trunk = set()
    for y in range(80, ground + 1):
        cx, hw = trunk_cx(y), trunk_hw(y)
        for x in range(int(round(cx - hw)), int(round(cx + hw)) + 1):
            trunk.add((x, y))
    trunk = jitter_edge(trunk, 12, knobs=7, knob_r=(2.2, 3.6))

    roots = set()
    roots |= stroke([(36, 138), (26, 149), (14, 155), (4, 159)], 10.0, 2.6)
    roots |= stroke([(60, 140), (70, 150), (82, 155), (93, 159)], 10.0, 2.6)
    roots |= stroke([(41, 148), (35, 156), (28, 159)], 6.5, 2.2)
    roots |= stroke([(56, 148), (62, 156), (70, 159)], 6.5, 2.2)

    limbs = set()
    limbs |= stroke([(43, 92), (35, 80), (24, 70), (12, 62), (6, 54)], 15.0, 4.5)        # left, long
    limbs |= stroke([(53, 92), (62, 78), (74, 68), (86, 62), (90, 52)], 14.0, 4.5)       # right, long
    limbs |= stroke([(48, 90), (47, 70), (50, 52), (48, 36)], 12.5, 6.0)                 # middle
    limbs |= stroke([(40, 106), (27, 101), (16, 104), (9, 112)], 6.4, 2.6)               # low bough, left
    limbs |= stroke([(58, 111), (72, 106), (83, 108), (88, 116)], 6.4, 2.6)              # low bough, right
    # dead stubs: broken branches without leaves
    stubs = set()
    stubs |= stroke([(36, 126), (28, 123), (23, 118)], 5.0, 2.4)
    stubs |= stroke([(60, 136), (68, 133), (72, 127)], 5.0, 2.2)
    stubs |= stroke([(14, 62), (10, 70), (11, 78)], 3.2, 1.4)
    stubs |= stroke([(80, 66), (86, 72), (84, 80)], 3.0, 1.4)

    everything = jitter_edge(trunk | roots | limbs | stubs, 13, knobs=4, knob_r=(1.6, 2.4))
    bark(c, everything, 101, grooves=0.18)

    # hollow in the trunk: an irregular dark opening with a lit lower lip
    hollow = ellipse_mask(W, H, 43, 118, 5.6, 9.6, rng, 0.16, bumps_n=16)
    hollow |= ellipse_mask(W, H, 44, 124, 4.0, 6.0, rng, 0.1, bumps_n=12)
    for (x, y) in hollow:
        c.set(x, y, HOLE)
    for (x, y) in hollow:
        if any(q not in hollow for q in n4(x, y)):
            c.set(x, y, BARK_O)
    for (x, y) in hollow:
        if (x, y + 1) not in hollow and h(x, y, 9) < 0.7:
            c.set(x, y, BARK_L)
    for x in range(37, 50):
        for y in (107, 108):
            if (x, y) in everything and (x, y) not in hollow and h(x, y, 4) < 0.45:
                c.set(x, y, BARK_L)

    # moss: a few real patches on the shady right side, on the root tops and on the upper side of the limbs
    moss(c, {p for p in trunk if p[0] >= 52 and 100 < p[1] < 146}, 102, 3, radii=(3.2, 4.0, 4.6))
    moss(c, {p for p in roots if p[1] < 154}, 103, 4, radii=(2.6, 3.4))
    moss(c, {p for p in limbs if p[1] > 64 and p not in trunk}, 104, 3, radii=(2.4, 3.0))

    # crown: clusters at the limb tips and over the fork, with sky showing in between
    foliage(c, [(48, 24, 24, 15), (30, 33, 13, 10), (66, 32, 13, 10), (48, 11, 15, 8)], 201, clump=2.2, edge_wobble=0.12)
    foliage(c, [(11, 46, 12, 9), (6, 53, 6, 5)], 202, clump=2.1, edge_wobble=0.12)
    foliage(c, [(84, 45, 12, 9), (89, 52, 6, 5)], 203, clump=2.1, edge_wobble=0.12)
    foliage(c, [(12, 106, 9, 6.5), (6, 112, 5, 4)], 204, clump=2.0, edge_wobble=0.12)
    foliage(c, [(86, 110, 9, 6.5), (91, 116, 5, 4)], 205, clump=2.0, edge_wobble=0.12)
    foliage(c, [(25, 71, 7, 5.5)], 206, clump=2.0, edge_wobble=0.12)
    foliage(c, [(72, 70, 7, 5.5)], 207, clump=2.0, edge_wobble=0.12)
    return c


def make_leaf_pile(w, hgt, seed, rows_gap=2):
    """Fallen leaves heaped into a flat mound. Leaves are shingled: drawn from the top row down so lower leaves overlap."""
    c = Canvas(w, hgt)
    rng = random.Random(seed)
    cx = w / 2.0 + rng.uniform(-0.8, 0.8)
    top_of = {}
    for x in range(w):
        t = (x - cx) / (w / 2.0)
        if abs(t) >= 1.0:
            continue
        top_of[x] = hgt - 1 - (hgt - 2) * (1 - t * t) ** 0.62 * (0.93 + 0.07 * math.cos(t * 6 + seed))
    mound = {(x, y) for x, top in top_of.items() for y in range(int(round(top)), hgt)}

    shapes = [
        [(1, 0), (2, 0), (3, 0), (0, 1), (1, 1), (2, 1), (3, 1)],      # leaf, tip to the right
        [(0, 0), (1, 0), (2, 0), (1, 1), (2, 1), (3, 1)],              # leaf, tilted down-right
        [(1, 0), (2, 0), (0, 1), (1, 1), (2, 1)],                      # short leaf
        [(0, 1), (1, 1), (2, 1), (3, 1), (1, 0), (2, 0)],              # leaf, tilted
    ]
    rows = sorted({y for (_, y) in mound})
    for y in rows:
        x = -rng.randint(0, 2)
        while x < w:
            shape = rng.choice(shapes)
            # light from the upper left: lighter near the top-left of the mound
            lit = -((x - cx) / (w / 2.0)) * 0.55 + (1 - y / float(hgt)) * 1.0
            r = rng.random()
            if r < 0.09:
                col, hi = LEAF_ORANGE, LEAF_BROWN
            elif r < 0.22:
                col, hi = LEAF_BROWN, LEAF_ORANGE
            else:
                v = lit + rng.uniform(-0.45, 0.45)
                col = LEAF_L if v > 0.62 else (LEAF_M if v > 0.05 else LEAF_D)
                hi = LEAF_L if col == LEAF_M else (LEAF_M if col == LEAF_D else LEAF_L)
            under = DARKER.get(col, col)
            bottom = max(dy for _, dy in shape)
            for dx, dy in shape:
                px, py = x + dx, y + dy
                if (px, py) in mound:
                    if dy == bottom and rng.random() < 0.6:
                        c.set(px, py, under)                 # the lower edge of a leaf is in its own shadow: reads as shingles
                    elif dy == 0 and col != LEAF_L and rng.random() < 0.5:
                        c.set(px, py, hi)                    # the upper edge catches the light
                    else:
                        c.set(px, py, col)
            x += rng.randint(2, 4)
    # dark underside and crevices
    for (x, y) in mound:
        below = (x, y + 1) in mound
        if not below:
            c.set(x, y, OUT if h(x, y, seed) < 0.9 else LEAF_D)
        elif (x - 1, y) not in mound or (x + 1, y) not in mound:
            c.set(x, y, OUT if h(x, y, seed + 1) < 0.8 else LEAF_D)
        elif h(x, y, seed + 2) < 0.05:
            c.set(x, y, OUT)
        elif (x, y - 1) not in mound and h(x, y, seed + 3) < 0.45:
            c.set(x, y, LEAF_D)           # a shadow line on the crest keeps the shape readable
    # a few loose leaves around the foot
    for _ in range(max(2, w // 12)):
        x = rng.choice((rng.randint(0, 2), rng.randint(w - 4, w - 2)))
        col = rng.choice((LEAF_BROWN, LEAF_ORANGE, LEAF_M))
        c.set(x, hgt - 1, col)
        c.set(x + 1, hgt - 1, col)
    return c


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)

    out_dir = sys.argv[1]
    preview_path = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)

    items = [
        ("forest_small_tree", make_small_tree()),
        ("forest_stump", make_stump()),
        ("forest_ancient_tree", make_ancient_tree()),
        ("forest_leaf_pile_a", make_leaf_pile(36, 14, 3)),
        ("forest_leaf_pile_b", make_leaf_pile(22, 9, 8)),
    ]
    for name, canvas in items:
        write_png(os.path.join(out_dir, name + ".png"), canvas)
        print("wrote %s.png %dx%d" % (name, canvas.w, canvas.h))

    if preview_path:
        write_png(preview_path, make_preview(items))
        print("preview:", preview_path)


if __name__ == "__main__":
    main()
