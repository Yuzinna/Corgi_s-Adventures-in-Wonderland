"""
Generates the art of the exploration main menu (scene World/MainMenu/Menu_Title, progress.md 3-85).

The picture: a dawn over the grey Wonderland. On the left a column for the logo and the menu, on the right the world the corgi sits
and looks at from a grassy ledge: the cave mountain with its glowing mouth, the big hub tree with the village at its foot on the meadow
hills, and the pink mountains. The menu greys the layers with the shader Corgi/UI/TitleColorReveal and gives the colour back in circles
over the landmarks of the areas the save has restored, so every layer here is drawn in full colour.

Every layer is 640 x 270 px (one art pixel = 4 canvas units on the 1920 x 1080 canvas; 270 = 1080 / 4). The important part sits in the
middle 480 px (16:9); the extra 80 px on both sides fill wider screens. Point filter, no compression.

Output (transparent PNGs unless noted) in <output_dir>:
  title_sky.png          640x270  opaque dawn gradient (dithered bands) with stars
  title_clouds.png       320x64   tileable cloud strip (scrolled sideways by the menu)
  title_far.png          640x270  far ranges: dusk hills (left), cave mountain, pink mountains
  title_hills.png        640x270  meadow hills, village huts and lamps, the big hub tree
  title_ground.png       640x270  the grassy ledge (right) and the dark meadow under the menu (left)
  title_shade.png        64x8     horizontal dark gradient behind the menu column (stretched)
  ui_panel.png           24x24    9-slice window (border 8)
  ui_keycap.png          16x16    9-slice key cap (border 5)
  ui_slider_track.png    12x6     9-slice slider groove (border 3)
  ui_slider_fill.png     12x6     9-slice slider fill (border 3)
  ui_slider_knob.png     14x10    bone-shaped knob
  ui_paw.png             9x8      menu cursor (a paw print)
  ui_gem_empty.png       8x8      empty gem socket (the lit gems are HubProps/gem_*.png)

Landmark centres (art pixels from the top-left of the 640 x 270 layers) used by TitleBackdrop for the colour circles:
  meadow (300, 196)   cave mouth (262, 150)   pink mountains (556, 104)   corgi on the ledge (512, 222)

Usage:  python -B make_title_menu.py <output_dir> [preview_png]
  Run from the repository root (the hub tree and hut sprites are read from Assets/). Needs Pillow.
"""
import math
import os
import random
import sys

from PIL import Image

W, H = 640, 270
HORIZON = 176

TREE_PNG = "Assets/02_Resources/Sprites/Props/ForestDecor/forest_ancient_tree.png"

BAYER4 = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def hexc(value, alpha=255):
    value = value.lstrip("#")
    return (int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16), alpha)


# --- palette ---------------------------------------------------------------------------------------------------------------------
SKY = [hexc(c) for c in ("1B1C40", "26285A", "353674", "4B4589", "675596", "8A65A0", "B277A6", "D88EA5", "F0AA9E", "F8C99E", "FBE2B0")]
STAR_A = hexc("FFF4D6")
STAR_B = hexc("C8C4FF")

DUSK_L = hexc("6B5E98")
DUSK_M = hexc("574C80")
DUSK_D = hexc("443B69")

CAVE_L = hexc("7E8DB0")
CAVE_M = hexc("5C6A8E")
CAVE_D = hexc("424C6C")
CAVE_DD = hexc("2E3550")
CAVE_MOUTH = hexc("12131F")
CRYSTAL_L = hexc("A6FFF2")
CRYSTAL_M = hexc("4FD9C9")
CRYSTAL_D = hexc("2A9C9C")

PINK_HI = hexc("FFE2F1")
PINK_L = hexc("F4A8D3")
PINK_M = hexc("DB7DB8")
PINK_D = hexc("AD568F")
PINK_DD = hexc("7C3B6A")
LAVA = hexc("FF8A4C")
LAVA_HI = hexc("FFD27A")

HILL_FAR_L = hexc("5BAE7E")
HILL_FAR = hexc("458F6C")
HILL_FAR_D = hexc("356F57")
HILL_L = hexc("8EDC7A")
HILL_M = hexc("5DBB6E")
HILL_D = hexc("3E9259")
HILL_DD = hexc("2C6E4A")
FLOWER_Y = hexc("FFE066")
FLOWER_P = hexc("FF8FB8")
FLOWER_W = hexc("FFFFFF")

ROOF_L = hexc("D9A06B")
ROOF_D = hexc("A96A42")
SLATE_L = hexc("8E9FB8")
SLATE_D = hexc("5C6E8C")
WALL = hexc("D8C9A8")
WALL_D = hexc("A89878")
WINDOW = hexc("FFE38A")
DOOR = hexc("3A2A30")
POST = hexc("4A3A40")

GRASS_L = hexc("62C46E")
GRASS_M = hexc("44A05E")
GRASS_D = hexc("2F7A4C")
GRASS_DD = hexc("235C3E")
SOIL_L = hexc("8A5A3C")
SOIL_M = hexc("6A422E")
SOIL_D = hexc("4C2E22")
SOIL_DD = hexc("33201A")
ROCK_L = hexc("A3A7B8")
ROCK_D = hexc("6E7286")
SHADOW_L = hexc("2E5E48")
SHADOW_M = hexc("234A3A")
SHADOW_D = hexc("1A372C")

UI_FILL = hexc("15162E", 236)
UI_EDGE_L = hexc("F2E6C8")
UI_EDGE_D = hexc("8A7FA8")
UI_SHADOW = hexc("080812", 200)
KEY_TOP = hexc("F4EEDC")
KEY_SIDE = hexc("BDB39A")
KEY_EDGE = hexc("3A3550")
TRACK = hexc("2B2A4A")
TRACK_EDGE = hexc("0E0E1E")
FILL_L = hexc("FFE38A")
FILL_D = hexc("E0A84A")
BONE = hexc("FFF6E2")
BONE_D = hexc("C9B89A")
BONE_EDGE = hexc("3A3044")
PAW = hexc("FFE38A")
PAW_D = hexc("C98A3A")


# --- helpers ---------------------------------------------------------------------------------------------------------------------
def new_layer(width=W, height=H):
    return Image.new("RGBA", (width, height), (0, 0, 0, 0))


def put(img, x, y, color):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), color)


def dither_pick(x, y, t, a, b):
    """Ordered-dither blend: returns b with probability t (0..1), else a."""
    return b if BAYER4[y % 4][x % 4] < t * 16 else a


def ridge(rng, x0, x1, base, rough, smooth=3):
    """Random height profile (top y per column) between x0 and x1 around 'base'."""
    n = x1 - x0 + 1
    pts = [base + rng.uniform(-rough, rough) for _ in range(n // 8 + 2)]
    out = []
    for i in range(n):
        f = i / 8.0
        k = int(f)
        t = f - k
        t = t * t * (3 - 2 * t)
        out.append(pts[k] * (1 - t) + pts[k + 1] * t)
    for _ in range(smooth):
        out = [(out[max(0, i - 1)] + out[i] * 2 + out[min(n - 1, i + 1)]) / 4.0 for i in range(n)]
    return out


def mountain(img, rng, peak_x, peak_y, left, right, base_y, light, mid, dark, deep, jag=2.0, snow=None):
    """A peak with a noisy ridge: slopes facing left are lit, slopes facing right are dark, creases run down from the notches."""
    x0, x1 = peak_x - left, peak_x + right
    n = x1 - x0 + 1
    # noise: two octaves of smoothed random values, stronger away from the summit
    coarse = [rng.uniform(-1, 1) for _ in range(n // 10 + 3)]
    fine = [rng.uniform(-1, 1) for _ in range(n // 3 + 3)]

    def sample(points, f):
        k = int(f)
        t = f - k
        t = t * t * (3 - 2 * t)
        return points[k] * (1 - t) + points[k + 1] * t

    top = {}
    for i in range(n):
        x = x0 + i
        t = (peak_x - x) / float(left) if x < peak_x else (x - peak_x) / float(right)
        envelope = peak_y + (base_y - peak_y) * (t ** 1.15)
        rough = jag * (0.4 + 2.2 * t)
        y = envelope + sample(coarse, i / 10.0) * rough * 2.2 + sample(fine, i / 3.0) * rough * 0.6
        top[x] = int(round(min(base_y, max(peak_y, y))))
    top[peak_x] = peak_y
    for x in range(x0, x1 + 1):
        t0 = top[x]
        slope = top.get(x + 1, t0) - top.get(x - 1, t0)
        facing_left = slope < 0 or (slope == 0 and x < peak_x)
        height = base_y - peak_y + 1
        for y in range(max(0, t0), base_y + 1):
            depth = y - t0
            down = (y - peak_y) / float(height)
            if facing_left:
                if depth < 3:
                    color = light
                else:
                    color = dither_pick(x, y, min(1.0, down * 0.9), mid, dark)
            else:
                if depth < 2:
                    color = dark
                else:
                    color = dither_pick(x, y, min(1.0, 0.25 + down * 0.7), dark, deep)
            put(img, x, y, color)
        if snow is not None and t0 - peak_y < 7 + (2 if facing_left else 0):
            put(img, x, t0, snow)
            if facing_left:
                put(img, x, t0 + 1, snow)
    # creases from the notches of the ridge
    for x in range(x0 + 3, x1 - 3):
        if top[x] > top[x - 2] and top[x] >= top[x + 2] and rng.random() < 0.7:
            cx, y = x, top[x] + 2
            for k in range(rng.randint(8, 22)):
                put(img, cx, y + k, deep if cx >= peak_x else dark)
                if rng.random() < 0.3:
                    cx += 1 if cx < peak_x else -1
    return top


# --- layers ----------------------------------------------------------------------------------------------------------------------
def make_sky(rng):
    img = Image.new("RGBA", (W, H), SKY[-1])
    bands = len(SKY) - 1
    for y in range(H):
        f = min(1.0, y / float(HORIZON + 6)) * bands
        k = min(bands - 1, int(f))
        t = f - k
        for x in range(W):
            img.putpixel((x, y), dither_pick(x, y, t, SKY[k], SKY[k + 1]))
    # stars in the upper sky, thinning towards the horizon
    for _ in range(120):
        x = rng.randrange(W)
        y = int(rng.random() ** 1.8 * 110)
        img.putpixel((x, y), STAR_A if rng.random() < 0.6 else STAR_B)
    for _ in range(9):
        x, y = rng.randrange(8, W - 8), rng.randrange(6, 70)
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            img.putpixel((x + dx, y + dy), STAR_A)
    return img


def make_clouds(rng):
    cw, ch = 320, 64
    img = new_layer(cw, ch)
    light, mid, shade = hexc("FFF1E6", 235), hexc("F2C9D2", 225), hexc("C79AB8", 210)
    for _ in range(7):
        cx = rng.randrange(cw)
        cy = rng.randrange(18, 48)
        length = rng.randint(30, 60)
        for b in range(rng.randint(4, 7)):
            bx = cx + rng.randint(-length // 2, length // 2)
            by = cy + rng.randint(-4, 2)
            r = rng.randint(5, 10)
            for y in range(by - r, by + r // 2 + 1):
                for x in range(bx - r - 3, bx + r + 4):
                    nx = (x - bx) / float(r + 3)
                    ny = (y - by) / float(r)
                    if nx * nx + ny * ny <= 1.0:
                        xx = x % cw
                        if 0 <= y < ch:
                            color = light if ny < -0.15 else (mid if ny < 0.25 else shade)
                            img.putpixel((xx, y), color)
    return img


def make_far(rng):
    img = new_layer()
    # dusk hills on the left, behind the menu column
    prof = ridge(rng, 0, 260, 150, 14)
    for i, top in enumerate(prof):
        x = i
        for y in range(int(top), H):
            depth = y - int(top)
            color = DUSK_L if depth < 2 else dither_pick(x, y, min(1.0, depth / 40.0), DUSK_M, DUSK_D)
            put(img, x, y, color)
    # the cave mountain
    mountain(img, rng, 250, 82, 92, 96, HORIZON + 24, CAVE_L, CAVE_M, CAVE_D, CAVE_DD, jag=4.5)
    mountain(img, rng, 300, 112, 40, 52, HORIZON + 24, CAVE_L, CAVE_M, CAVE_D, CAVE_DD, jag=3.0)
    # cave mouth with glowing crystals
    mx, my = 262, 150
    for y in range(my - 14, my + 14):
        for x in range(mx - 13, mx + 14):
            nx, ny = (x - mx) / 12.5, (y - my) / 14.0
            if ny > -1 and nx * nx + min(0.0, ny) ** 2 <= 1.0 and y <= my + 12:
                put(img, x, y, CAVE_MOUTH)
    for x in range(mx - 14, mx + 15):
        for y in range(my - 15, my + 13):
            if img.getpixel((x, y)) == CAVE_MOUTH:
                for dx, dy in ((1, 0), (-1, 0), (0, -1)):
                    p = img.getpixel((x + dx, y + dy)) if 0 <= x + dx < W and 0 <= y + dy < H else None
                    if p is not None and p != CAVE_MOUTH and p[3] > 0:
                        put(img, x + dx, y + dy, CAVE_DD)
    crystals = [(mx - 9, my + 10, 5), (mx - 4, my + 11, 3), (mx + 6, my + 9, 6), (mx + 10, my + 11, 3), (mx - 20, my + 8, 4),
                (mx + 19, my + 6, 5), (mx + 1, my - 6, 3), (mx - 30, my + 14, 3), (mx + 28, my + 12, 4)]
    for cx, cy, size in crystals:
        for k in range(size):
            half = max(0, (size - k) // 2)
            for dx in range(-half, half + 1):
                put(img, cx + dx, cy - k, CRYSTAL_M if dx < 0 else CRYSTAL_D)
            put(img, cx - half, cy - k, CRYSTAL_L)
        put(img, cx, cy - size, CRYSTAL_L)
    # the pink mountains
    mountain(img, rng, 520, 62, 70, 80, HORIZON + 26, PINK_L, PINK_M, PINK_D, PINK_DD, jag=4.2, snow=PINK_HI)
    mountain(img, rng, 610, 84, 60, 70, HORIZON + 26, PINK_L, PINK_M, PINK_D, PINK_DD, jag=3.8, snow=PINK_HI)
    mountain(img, rng, 462, 104, 48, 40, HORIZON + 26, PINK_L, PINK_M, PINK_D, PINK_DD, jag=3.0)
    # a thin lava seam glowing on the big peak
    x, y = 540, 112
    for k in range(30):
        put(img, x, y, LAVA)
        if k % 3 == 0:
            put(img, x + 1, y, LAVA_HI)
        y += 1
        if rng.random() < 0.45:
            x += rng.choice((-1, 1))
    return img


def hut(img, x, base, roof_light, roof_dark, window_lit=True):
    """A tiny village house, 13 x 11, standing on 'base'."""
    for y in range(base - 5, base + 1):
        for dx in range(-5, 6):
            put(img, x + dx, y, WALL if dx < 3 else WALL_D)
    for k in range(6):
        y = base - 6 - k
        for dx in range(-7 + k, 8 - k):
            put(img, x + dx, y, roof_light if dx < 1 else roof_dark)
    put(img, x, base - 12, roof_dark)
    for y in range(base - 3, base + 1):
        put(img, x + 2, y, DOOR)
        put(img, x + 3, y, DOOR)
    if window_lit:
        put(img, x - 3, base - 3, WINDOW)
        put(img, x - 2, base - 3, WINDOW)
        put(img, x - 3, base - 2, WINDOW)
        put(img, x - 2, base - 2, WINDOW)


def lamp(img, x, base):
    for y in range(base - 6, base + 1):
        put(img, x, y, POST)
    put(img, x - 1, base - 7, WINDOW)
    put(img, x, base - 7, LAVA_HI)
    put(img, x + 1, base - 7, WINDOW)
    put(img, x, base - 8, WINDOW)


def make_hills(rng):
    img = new_layer()
    # far meadow ridge
    prof_far = ridge(rng, 0, W - 1, 178, 7)
    for i, top in enumerate(prof_far):
        x = i
        top += max(0.0, (150 - x) * 0.12)
        for y in range(int(top), H):
            depth = y - int(top)
            color = HILL_FAR_L if depth < 2 else dither_pick(x, y, min(1.0, depth / 26.0), HILL_FAR, HILL_FAR_D)
            put(img, x, y, color)
    # the big hub tree on the far ridge
    tree = Image.open(TREE_PNG).convert("RGBA")
    tx, tbase = 382, 196
    img.alpha_composite(tree, (tx - tree.width // 2, tbase - tree.height))
    # near meadow hill (village sits here)
    prof = ridge(rng, 0, W - 1, 196, 6)
    for i, top in enumerate(prof):
        x = i
        for y in range(int(top), H):
            depth = y - int(top)
            if depth < 1:
                color = HILL_L
            elif depth < 3:
                color = HILL_M
            else:
                color = dither_pick(x, y, min(1.0, (depth - 3) / 30.0), HILL_M, HILL_D)
            put(img, x, y, color)
    # flowers
    for _ in range(140):
        x = rng.randrange(150, W)
        top = int(prof[x])
        y = top + rng.randint(2, 40)
        if y < H:
            put(img, x, y, rng.choice((FLOWER_Y, FLOWER_P, FLOWER_W, FLOWER_Y)))
    # village at the tree's foot
    def ground(x):
        return int(prof[x]) + 1

    hut(img, 336, ground(336), ROOF_L, ROOF_D)
    hut(img, 356, ground(356) + 1, SLATE_L, SLATE_D)
    hut(img, 418, ground(418), ROOF_L, ROOF_D, window_lit=False)
    hut(img, 440, ground(440) + 1, SLATE_L, SLATE_D)
    lamp(img, 326, ground(326))
    lamp(img, 400, ground(400))
    lamp(img, 456, ground(456))
    # the path across the hill
    for x in range(300, 480):
        y = ground(x) + 3 + int(2 * math.sin(x / 13.0))
        put(img, x, y, WALL_D)
        if x % 3:
            put(img, x, y + 1, WALL_D)
    return img


def make_ground(rng):
    img = new_layer()
    # dark meadow under the menu column (left), rising to the right where it meets the ledge
    prof = ridge(rng, 0, 470, 238, 5)
    for x, top in enumerate(prof):
        top = int(top)
        for y in range(top, H):
            depth = y - top
            color = SHADOW_L if depth < 2 else dither_pick(x, y, min(1.0, depth / 18.0), SHADOW_M, SHADOW_D)
            put(img, x, y, color)
        if rng.random() < 0.35:
            for k in range(rng.randint(1, 3)):
                put(img, x, top - k - 1, SHADOW_L)
    # the grassy ledge the corgi sits on (right)
    left_edge = 444
    top_y = 228
    lip = {}
    for x in range(left_edge, W):
        t = (x - left_edge)
        lip[x] = top_y + (0 if t > 6 else (6 - t) // 2) + int(1.2 * math.sin(x / 9.0))
    for x in range(left_edge, W):
        top = lip[x]
        for y in range(top, H):
            depth = y - top
            if depth < 2:
                color = GRASS_L if depth == 0 else GRASS_M
            elif depth < 5:
                color = dither_pick(x, y, (depth - 2) / 3.0, GRASS_M, GRASS_D)
            elif depth < 7:
                color = GRASS_DD
            else:
                color = dither_pick(x, y, min(1.0, (depth - 7) / 30.0), SOIL_M, SOIL_D)
                if x < left_edge + 3:
                    color = SOIL_DD
            put(img, x, y, color)
        # grass tufts
        if rng.random() < 0.5:
            for k in range(rng.randint(1, 3)):
                put(img, x, top - k - 1, GRASS_L if k == 0 else GRASS_M)
    # pebbles and roots in the soil
    for _ in range(26):
        x = rng.randrange(left_edge + 4, W - 2)
        y = rng.randrange(lip[x] + 10, H - 2)
        put(img, x, y, ROCK_L)
        put(img, x + 1, y, ROCK_D)
        put(img, x, y + 1, ROCK_D)
    for _ in range(10):
        x = rng.randrange(left_edge + 4, W - 2)
        y = lip[x] + rng.randint(8, 18)
        for k in range(rng.randint(3, 7)):
            put(img, x + k, y + (k // 3), SOIL_DD)
    # flowers on the ledge
    for _ in range(22):
        x = rng.randrange(left_edge + 6, W)
        put(img, x, lip[x] - 2, rng.choice((FLOWER_Y, FLOWER_P, FLOWER_W)))
        put(img, x, lip[x] - 1, GRASS_D)
    return img


def make_shade():
    img = new_layer(64, 8)
    for x in range(64):
        a = int(170 * (1 - x / 63.0) ** 1.6)
        for y in range(8):
            img.putpixel((x, y), (10, 10, 28, a))
    return img


# --- UI pieces -------------------------------------------------------------------------------------------------------------------
def make_panel():
    s = 24
    img = new_layer(s, s)
    for y in range(s):
        for x in range(s):
            inside = 2 <= x < s - 2 and 2 <= y < s - 2
            corner = (x in (0, s - 1) and y in (0, 1, s - 2, s - 1)) or (y in (0, s - 1) and x in (0, 1, s - 2, s - 1))
            if corner:
                continue
            if x in (0, s - 1) or y in (0, s - 1):
                img.putpixel((x, y), UI_SHADOW if y == s - 1 or x == s - 1 else UI_EDGE_D)
            elif x == 1 or y == 1:
                img.putpixel((x, y), UI_EDGE_L)
            elif x == s - 2 or y == s - 2:
                img.putpixel((x, y), UI_EDGE_D)
            elif inside:
                img.putpixel((x, y), UI_FILL)
    for x, y in ((1, 1), (s - 2, 1), (1, s - 2), (s - 2, s - 2)):
        img.putpixel((x, y), (0, 0, 0, 0))
    for x, y in ((2, 2), (s - 3, 2), (2, s - 3), (s - 3, s - 3)):
        img.putpixel((x, y), UI_EDGE_D)
    return img


def make_keycap():
    s = 16
    img = new_layer(s, s)
    for y in range(s):
        for x in range(s):
            if (x in (0, s - 1) and y in (0, s - 1)):
                continue
            if x in (0, s - 1) or y in (0, s - 1):
                img.putpixel((x, y), KEY_EDGE)
            elif y >= s - 4:
                img.putpixel((x, y), KEY_SIDE)
            else:
                img.putpixel((x, y), KEY_TOP)
    return img


def make_track(fill_light, fill_dark):
    w, h = 12, 6
    img = new_layer(w, h)
    for y in range(h):
        for x in range(w):
            if (x in (0, w - 1) and y in (0, h - 1)):
                continue
            if x in (0, w - 1) or y in (0, h - 1):
                img.putpixel((x, y), TRACK_EDGE)
            else:
                img.putpixel((x, y), fill_light if y < h // 2 else fill_dark)
    return img


def make_knob():
    w, h = 14, 10
    img = new_layer(w, h)
    rows = ["..XX......XX..", ".XooX....XooX.", "XoooXXXXXXoooX", "XooooooooooooX", ".XoooooooooooX",
            ".XooooooooooX.", "XooooooooooooX", "XoooXXXXXXoooX", ".XooX....XooX.", "..XX......XX.."]
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch == "X":
                img.putpixel((x, y), BONE_EDGE)
            elif ch == "o":
                img.putpixel((x, y), BONE if y < 6 else BONE_D)
    return img


def make_paw():
    rows = [".o.o.o...", "ooooooo..", ".o.o.o...", "..ooo....", ".ooooo...", ".ooooo...", "..ooo....", "........."]
    rows = ["X.X.X....", "X.X.X....", ".........", ".XXX.....", "XXXXX....", "XXXXX....", ".XXX.....", "........."]
    img = new_layer(9, 8)
    pads = [(0, 0), (2, 0), (4, 0)]
    for x, y in pads:
        img.putpixel((x, y), PAW)
        img.putpixel((x, y + 1), PAW_D)
    for y, row in enumerate(rows[3:], start=3):
        for x, ch in enumerate(row):
            if ch == "X":
                img.putpixel((x, y), PAW if y < 6 else PAW_D)
    return img


def make_gem_empty():
    rows = ["..XXXX..", ".XooooX.", "XooooooX", "XooooooX", "XooooooX", "XooooooX", ".XooooX.", "..XXXX.."]
    img = new_layer(8, 8)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch == "X":
                img.putpixel((x, y), hexc("2A2840"))
            elif ch == "o":
                img.putpixel((x, y), hexc("5A5878") if (x + y) % 3 else hexc("6E6C8E"))
    return img


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    out_dir = sys.argv[1]
    os.makedirs(out_dir, exist_ok=True)
    rng = random.Random(3085)

    layers = {
        "title_sky": make_sky(rng),
        "title_clouds": make_clouds(rng),
        "title_far": make_far(rng),
        "title_hills": make_hills(rng),
        "title_ground": make_ground(rng),
        "title_shade": make_shade(),
        "ui_panel": make_panel(),
        "ui_keycap": make_keycap(),
        "ui_slider_track": make_track(TRACK, TRACK),
        "ui_slider_fill": make_track(FILL_L, FILL_D),
        "ui_slider_knob": make_knob(),
        "ui_paw": make_paw(),
        "ui_gem_empty": make_gem_empty(),
    }
    for name, img in layers.items():
        img.save(os.path.join(out_dir, name + ".png"))
        print("wrote", name, img.size)

    if len(sys.argv) > 2:
        preview = layers["title_sky"].copy()
        clouds = layers["title_clouds"]
        for x0 in range(0, W, clouds.width):
            preview.alpha_composite(clouds, (x0, 8))
        for name in ("title_far", "title_hills", "title_ground"):
            preview.alpha_composite(layers[name])
        shade = layers["title_shade"].resize((300, H), Image.NEAREST)
        preview.alpha_composite(shade, (0, 0))
        preview.resize((W * 2, H * 2), Image.NEAREST).save(sys.argv[2])
        print("preview", sys.argv[2])


if __name__ == "__main__":
    main()
