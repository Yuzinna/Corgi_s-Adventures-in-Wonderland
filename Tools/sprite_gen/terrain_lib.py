"""Shared code of make_terrain_tiles.py: the 47-piece blob geometry, the Painter base class, sheets and the Rule Tile description."""
import math

from make_color_props import Canvas

T = 16
COLUMNS = 16
R = 7  # how far (pixels) the shading looks for an empty neighbour

# order of the 8 neighbours as Unity lists them in a Rule Tile (x right, y UP)
POS = [(-1, 1), (0, 1), (1, 1), (-1, 0), (1, 0), (-1, -1), (0, -1), (1, -1)]
NW, N, NE, W, E, SW, S, SE = range(8)
# the same neighbours in image coordinates (y down) are (x, -y)


def rgb(hexstr, a=255):
    hexstr = hexstr.lstrip("#")
    return (int(hexstr[0:2], 16), int(hexstr[2:4], 16), int(hexstr[4:6], 16), a)


def h(x, y, seed=0):
    """Deterministic hash to [0, 1)."""
    n = (x * 73856093) ^ (y * 19349663) ^ (seed * 83492791)
    n = (n ^ (n >> 13)) * 1274126177
    n ^= n >> 16
    return (n & 0xFFFF) / 65536.0


# ------------------------------------------------------------------ the 47 pieces

def blob_keys():
    """The 47 distinct neighbourhoods. A diagonal only matters when both orthogonal neighbours are filled."""
    seen = set()
    for m in range(256):
        f = [(m >> i) & 1 for i in range(8)]
        n, e, s, w = f[N], f[E], f[S], f[W]
        f[NW] = f[NW] if (n and w) else 0
        f[NE] = f[NE] if (n and e) else 0
        f[SW] = f[SW] if (s and w) else 0
        f[SE] = f[SE] if (s and e) else 0
        seen.add(tuple(f))
    return sorted(seen)


def key_to_rule(key):
    """Neighbour list for a Rule Tile: 1 = This, 2 = NotThis, 0 = don't care (diagonals next to an empty side)."""
    n, e, s, w = key[N], key[E], key[S], key[W]
    out = [0] * 8
    for i in (N, E, S, W):
        out[i] = 1 if key[i] else 2
    out[NW] = (1 if key[NW] else 2) if (n and w) else 0
    out[NE] = (1 if key[NE] else 2) if (n and e) else 0
    out[SW] = (1 if key[SW] else 2) if (s and w) else 0
    out[SE] = (1 if key[SE] else 2) if (s and e) else 0
    return out


class Geom:
    """The shape of one piece and, for every pixel, how it sits against the empty space around it."""

    def __init__(self, key, corner_radius=3.0):
        self.key = key
        cell = {(-1, 1): key[NW], (0, 1): key[N], (1, 1): key[NE], (-1, 0): key[W], (1, 0): key[E],
                (-1, -1): key[SW], (0, -1): key[S], (1, -1): key[SE], (0, 0): 1}
        size = 3 * T
        self.empty = [[not cell[((px - T) // T, -((py - T) // T))] for px in range(size)] for py in range(size)]
        # round the convex corners (only where both sides are open)
        r = corner_radius
        if r > 0:
            for cx, cy, open_ in ((0, 0, not key[N] and not key[W]), (T - 1, 0, not key[N] and not key[E]),
                                  (0, T - 1, not key[S] and not key[W]), (T - 1, T - 1, not key[S] and not key[E])):
                if not open_:
                    continue
                for dy in range(int(r)):
                    for dx in range(int(r)):
                        x = dx if cx == 0 else T - 1 - dx
                        y = dy if cy == 0 else T - 1 - dy
                        if math.hypot(dx - r + 0.5, dy - r + 0.5) > r:
                            self.empty[y + T][x + T] = True
        self.measure()

    @classmethod
    def custom(cls, empty):
        """A piece with a hand-made shape: empty[py + 16][px + 16] is True for open pixels (48 x 48, the tile is the middle)."""
        g = cls.__new__(cls)
        g.key = None
        g.empty = empty
        g.measure()
        return g

    def measure(self):
        self.d = {}      # (x, y) -> distance to the nearest empty pixel
        self.vec = {}    # (x, y) -> (dx, dy) towards it
        self.dtop = {}   # straight up to the first empty pixel (1 = the top row of a surface)
        self.dbot = {}   # ... straight down
        for y in range(T):
            for x in range(T):
                if self.empty[y + T][x + T]:
                    continue
                best, bv = 99.0, (0, 0)
                for dy in range(-R, R + 1):
                    for dx in range(-R, R + 1):
                        if not self.empty[y + dy + T][x + dx + T]:
                            continue
                        dist = math.hypot(dx, dy)
                        if dist < best:
                            best, bv = dist, (dx, dy)
                # straight up / down to the first empty pixel (1 = the pixel next to it is empty)
                up = 1
                while up <= R and not self.empty[y - up + T][x + T]:
                    up += 1
                down = 1
                while down <= R and not self.empty[y + down + T][x + T]:
                    down += 1
                self.d[(x, y)] = best
                self.vec[(x, y)] = bv
                self.dtop[(x, y)] = up if up <= R else 99
                self.dbot[(x, y)] = down if down <= R else 99

    def solid(self, x, y):
        return not self.empty[y + T][x + T]

    def inside(self, x, y, margin):
        """True if the pixel is at least `margin` pixels away from every open edge."""
        return self.d.get((x, y), 0) >= margin


GEOMS = {}


def geom_for(key, corner_radius):
    k = (key, corner_radius)
    if k not in GEOMS:
        GEOMS[k] = Geom(key, corner_radius)
    return GEOMS[k]


def render_piece(key, painter, variant=0, frame=0):
    return render_geom(geom_for(key, painter.corner_radius), painter, variant, frame)


def render_geom(g, painter, variant=0, frame=0):
    cv = Canvas(T, T)
    ctx = painter.prepare(g, variant, frame)
    for y in range(T):
        for x in range(T):
            if g.solid(x, y):
                c = painter.pixel(g, x, y, variant, frame, ctx)
                if c is not None:
                    cv.set(x, y, c)
    return cv


# ------------------------------------------------------------------ painters

class Painter:
    corner_radius = 3.0

    def prepare(self, g, variant, frame):
        return None

    def pixel(self, g, x, y, variant, frame, ctx):
        raise NotImplementedError


def lit_side(g, x, y):
    """+1 when the nearest open edge faces the light (up / left), -1 when it faces away (down / right), 0 when neutral."""
    vx, vy = g.vec[(x, y)]
    s = (-vx * 0.55) + (-vy * 0.83)
    return 1 if s > 0.2 else (-1 if s < -0.2 else 0)


# ------------------------------------------------------------------ assembling sheets

class Sheet:
    def __init__(self, name):
        self.name = name
        self.names = []
        self.canvases = []

    def add(self, sprite_name, canvas):
        self.names.append(sprite_name)
        self.canvases.append(canvas)
        return sprite_name

    def build(self):
        rows = (len(self.canvases) + COLUMNS - 1) // COLUMNS
        sheet = Canvas(COLUMNS * T, rows * T)
        for i, cv in enumerate(self.canvases):
            ox, oy = (i % COLUMNS) * T, (i // COLUMNS) * T
            for y in range(T):
                for x in range(T):
                    c = cv.px[y][x]
                    if c[3]:
                        sheet.set(ox + x, oy + y, c)
        return sheet

    def spec(self):
        return {"name": self.name, "png": self.name + ".png", "columns": COLUMNS, "cell": T, "sprites": self.names}


def blob_set(sheet, tile_name, painter, frames=1, collider="Grid", speed=0.0, interior_variants=4, edge_variants=3):
    """Adds the 47 pieces of a terrain to the sheet and returns the Rule Tile description."""
    rules = []
    keys = blob_keys()
    interior = tuple([1] * 8)
    for key in keys:
        is_interior = key == interior
        is_edge = (not key[N]) + (not key[E]) + (not key[S]) + (not key[W]) == 1  # a straight edge (one open side)
        nvar = interior_variants if is_interior else (edge_variants if is_edge else 1)
        if frames > 1:
            nvar = 1
        sprites = []
        for v in range(nvar):
            for f in range(frames):
                name = "%s_%s_v%d_f%d" % (tile_name, "".join(str(b) for b in key), v, f)
                sheet.add(name, render_piece(key, painter, v, f))
                sprites.append(name)
        output = "Animation" if frames > 1 else ("Random" if nvar > 1 else "Single")
        rules.append({"neighbors": key_to_rule(key), "sprites": sprites, "output": output, "speed": speed})
    # the piece shown when nothing matches / in the palette: a single block
    single = tuple([0] * 8)
    default = [r for r in rules if r["neighbors"] == key_to_rule(single)][0]["sprites"][0]
    return {"type": "rule", "name": tile_name, "sheet": sheet.name, "collider": collider, "defaultSprite": default, "rules": rules}




# ------------------------------------------------------------------ previews (a sample map built the way the Rule Tile would)

def reduce_key(f):
    """Reduced key of a raw 8-flag neighbourhood [NW,N,NE,W,E,SW,S,SE]."""
    f = list(f)
    n, e, s, w = f[N], f[E], f[S], f[W]
    f[NW] = f[NW] if (n and w) else 0
    f[NE] = f[NE] if (n and e) else 0
    f[SW] = f[SW] if (s and w) else 0
    f[SE] = f[SE] if (s and e) else 0
    return tuple(f)


def simulate(rows, pick, bg=None, filled="#"):
    """Draws a map ('#' = this terrain). pick(key, cx, cy) returns the Canvas of the piece for that cell."""
    hgt, wid = len(rows), max(len(r) for r in rows)
    grid = [[(rows[y][x] if x < len(rows[y]) else ".") == filled for x in range(wid)] for y in range(hgt)]

    def at(x, y):
        return grid[y][x] if 0 <= x < wid and 0 <= y < hgt else False

    cv = Canvas(wid * T, hgt * T)
    if bg is not None:
        for y in range(hgt * T):
            for x in range(wid * T):
                cv.px[y][x] = bg(x, y) if callable(bg) else bg
    for cy in range(hgt):
        for cx in range(wid):
            if not grid[cy][cx]:
                continue
            raw = [at(cx - 1, cy - 1), at(cx, cy - 1), at(cx + 1, cy - 1), at(cx - 1, cy), at(cx + 1, cy),
                   at(cx - 1, cy + 1), at(cx, cy + 1), at(cx + 1, cy + 1)]
            piece = pick(reduce_key([1 if b else 0 for b in raw]), cx, cy)
            for y in range(T):
                for x in range(T):
                    c = piece.px[y][x]
                    if c[3]:
                        cv.px[cy * T + y][cx * T + x] = c
    return cv


def scaled(cv, k):
    out = Canvas(cv.w * k, cv.h * k)
    for y in range(cv.h):
        for x in range(cv.w):
            c = cv.px[y][x]
            for dy in range(k):
                row = out.px[y * k + dy]
                for dx in range(k):
                    row[x * k + dx] = c
    return out


def composite(base, top, ox, oy):
    for y in range(top.h):
        for x in range(top.w):
            c = top.px[y][x]
            if c[3]:
                base.set(ox + x, oy + y, c)
