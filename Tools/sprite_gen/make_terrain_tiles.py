"""
Generates the terrain tiles for the meadow (chapter 1) and the lava mountain (chapter 3): 16x16 tiles at 16 pixels per unit.
Pure Python (no Pillow), re-uses the Canvas / PNG writer of make_color_props.py. terrain_lib.py holds the shared geometry,
terrain_painters.py the painters.

What it makes
  * "blob" terrains: one sprite per 8-neighbour situation (the 47 distinct ones), so a Rule Tile can pick the right piece for
    flats, corners, inner corners, pillars, ceilings and single blocks. The art is drawn from the real neighbourhood, so
    neighbouring pieces line up on their own (one pixel dark outline, rim light from the upper left).
      MeadowGrass   grass-capped earth          MeadowSoil    plain earth
      MeadowStone   mossy stone bricks          PinkRock      rose stone with a pale frost cap (pink mountain)
      MagmaRock     basalt with glowing cracks  BasaltBrick   dark ember bricks
      LavaPool      animated lava (8 frames)
  * ledge:     MeadowLedge     thin grass ledge (single / left / middle / right)
  * animated:  MeadowGrassTuft, MeadowTallGrass, MeadowFlower{Pink,Yellow,White,Blue}, MeadowVine (top / middle / end), LavaFall

Output in <output_dir>: one PNG sheet per set (16 columns, 16 px cells, no gaps) and tiles_spec.json, which describes every sheet
and every Rule Tile / Animated Tile (neighbour rules, sprite names, animation speed). Corgi/Setup Terrain Tiles reads that file
and builds the sprites and tile assets.

Style: the colours of the "Platformer Tileset - Pixelart Grasslands" art the meadow already uses (greens #1EBC73 #239063 #165A4C,
earth #9E5639 #6E3027 #412429, stones #625565 #3E3546) with the dark one-pixel outline of the Retro cave tiles, so the pieces read
well against the bright forest background. Lava is a hot ramp from deep red to white-hot yellow (the old lava was three flat colours).

Usage:  python -B make_terrain_tiles.py <output_dir> [preview_dir]
  preview_dir (optional) gets sample maps and strips; keep it outside Assets/.
"""
import json
import os
import sys

from make_color_props import write_png
from terrain_lib import (T, Sheet, blob_set, blob_keys, key_to_rule, reduce_key, render_geom, render_piece, simulate, scaled, composite,
                         Canvas, h)
from terrain_painters import (Lumpy, Brick, LavaPainter, LavaFallPainter, MEADOW, PINK, BASALT, STONE, EMBER, FRAMES,
                              ledge_geom, grass_tuft, flower_patch, vine_piece, FLOWERS)

# animation speeds in frames per second
SPEED_LAVA = 6.0
SPEED_FALL = 10.0
SPEED_SWAY = 3.0

SKY = (116, 190, 235, 255)
ROCKBG = (86, 60, 96, 255)


def preview_map(rows, sheet_pieces):
    return simulate(rows, sheet_pieces, bg=lambda x, y: SKY)


SAMPLE = [
    "....................................",
    "..........##........................",
    ".....###..##...####.................",
    "..#######..###.#####...##...........",
    "..#########.#######...####..........",
    "#########....#####..####...#####....",
    "###########.......#########.#####...",
    "###########..##..###########.#####..",
    "####################################",
    "####################################",
]


def blob_with_preview(sheet, name, painter, preview_dir, **kw):
    spec = blob_set(sheet, name, painter, **kw)
    if preview_dir:
        by_name = dict(zip(sheet.names, sheet.canvases))
        rule_by_key = {}
        for r in spec["rules"]:
            rule_by_key[tuple(r["neighbors"])] = r

        def pick(key, cx, cy):
            r = rule_by_key[tuple(key_to_rule(key))]
            names = r["sprites"]
            if r["output"] == "Random":
                return by_name[names[int(h(cx, cy, 7) * len(names)) % len(names)]]
            return by_name[names[0]]

        write_png(os.path.join(preview_dir, "prev_%s.png" % name), scaled(simulate(SAMPLE, pick, bg=lambda x, y: SKY), 4))
    return spec


def animated_spec(name, sheet, frame_names, speed, collider="None"):
    return {"type": "animated", "name": name, "sheet": sheet.name, "collider": collider, "speed": speed, "sprites": frame_names}


def add_frames(sheet, base, canvases):
    names = []
    for i, cv in enumerate(canvases):
        names.append(sheet.add("%s_f%d" % (base, i), cv))
    return names


def build_meadow(sheets, tiles, preview_dir):
    sh = Sheet("tiles_meadow")
    sheets.append(sh)
    tiles.append(dict(blob_with_preview(sh, "MeadowGrass", Lumpy(MEADOW, cap=True, depth=(4, 7)), preview_dir, edge_variants=3), folder="Meadow"))
    tiles.append(dict(blob_with_preview(sh, "MeadowSoil", Lumpy(MEADOW, cap=False, lip=True), preview_dir), folder="Meadow"))
    tiles.append(dict(blob_with_preview(sh, "MeadowStone", Brick(STONE, moss=True), preview_dir, interior_variants=3, edge_variants=2), folder="Meadow"))

    # ledge: left end, middle (2 variants), right end, single
    ledge_painter = Lumpy(MEADOW, cap=True, depth=(3, 4), corner_radius=0)
    rules, strip = [], []
    for kind, neigh in (("single", [0, 0, 0, 2, 2, 0, 0, 0]), ("left", [0, 0, 0, 2, 1, 0, 0, 0]),
                        ("mid", [0, 0, 0, 1, 1, 0, 0, 0]), ("right", [0, 0, 0, 1, 2, 0, 0, 0])):
        names = []
        for v in range(2 if kind == "mid" else 1):
            cv = render_geom(ledge_geom(kind, v), ledge_painter, v, 0)
            names.append(sh.add("MeadowLedge_%s_v%d" % (kind, v), cv))
            strip.append(cv)
        rules.append({"neighbors": neigh, "sprites": names, "output": "Random" if len(names) > 1 else "Single", "speed": 0.0})
    tiles.append({"type": "rule", "name": "MeadowLedge", "folder": "Meadow", "sheet": sh.name, "collider": "Sprite",
                  "defaultSprite": "MeadowLedge_single_v0", "rules": rules})
    if preview_dir:
        strip_cv = Canvas(T * 8, T * 2)
        for y in range(T * 2):
            for x in range(T * 8):
                strip_cv.px[y][x] = SKY
        pieces = strip   # single, left, mid v0, mid v1, right
        x = 0
        for p in (pieces[1], pieces[2], pieces[3], pieces[2], pieces[4], pieces[0]):
            composite(strip_cv, p, x, 8)
            x += T
        write_png(os.path.join(preview_dir, "prev_MeadowLedge.png"), scaled(strip_cv, 6))

    # animated scenery (own sheet)
    sd = Sheet("tiles_meadow_decor")
    sheets.append(sd)
    decor = []
    tiles.append(animated_spec("MeadowGrassTuft", sd, add_frames(sd, "MeadowGrassTuft", [grass_tuft(f) for f in range(4)]), SPEED_SWAY) | {"folder": "Meadow"})
    decor.append(sd.canvases[-4:])
    tiles.append(animated_spec("MeadowTallGrass", sd, add_frames(sd, "MeadowTallGrass", [grass_tuft(f, True) for f in range(4)]), SPEED_SWAY) | {"folder": "Meadow"})
    decor.append(sd.canvases[-4:])
    for colour in ("pink", "yellow", "white", "blue"):
        nm = "MeadowFlower" + colour.capitalize()
        tiles.append(animated_spec(nm, sd, add_frames(sd, nm, [flower_patch(f, colour) for f in range(4)]), SPEED_SWAY) | {"folder": "Meadow"})
        decor.append(sd.canvases[-4:])
    vine_rules = []
    for kind, neigh in (("top", [0, 2, 0, 0, 0, 0, 1, 0]), ("mid", [0, 1, 0, 0, 0, 0, 1, 0]),
                        ("end", [0, 1, 0, 0, 0, 0, 2, 0]), ("single", [0, 2, 0, 0, 0, 0, 2, 0])):
        names = add_frames(sd, "MeadowVine_" + kind, [vine_piece(kind, f) for f in range(4)])
        decor.append(sd.canvases[-4:])
        vine_rules.append({"neighbors": neigh, "sprites": names, "output": "Animation", "speed": SPEED_SWAY})
    tiles.append({"type": "rule", "name": "MeadowVine", "folder": "Meadow", "sheet": sd.name, "collider": "None",
                  "defaultSprite": "MeadowVine_mid_f0", "rules": vine_rules})
    if preview_dir:
        write_strip(os.path.join(preview_dir, "prev_meadow_decor.png"), decor, SKY)


def write_strip(path, rows_of_frames, bg, scale=5):
    cols = max(len(r) for r in rows_of_frames)
    cv = Canvas(cols * (T + 2), len(rows_of_frames) * (T + 2))
    for y in range(cv.h):
        for x in range(cv.w):
            cv.px[y][x] = bg
    for ry, frames in enumerate(rows_of_frames):
        for i, f in enumerate(frames):
            composite(cv, f, i * (T + 2) + 1, ry * (T + 2) + 1)
    write_png(path, scaled(cv, scale))


def build_mountain(sheets, tiles, preview_dir):
    sh = Sheet("tiles_mountain")
    sheets.append(sh)
    tiles.append(dict(blob_with_preview(sh, "PinkRock", Lumpy(PINK, cap=True, depth=(3, 5), feature="crystal"), preview_dir, edge_variants=3), folder="PinkMountain"))
    tiles.append(dict(blob_with_preview(sh, "MagmaRock", Lumpy(BASALT, cracks=True, corner_radius=2.0), preview_dir), folder="PinkMountain"))
    tiles.append(dict(blob_with_preview(sh, "BasaltBrick", Brick(EMBER, ember=True), preview_dir, interior_variants=3), folder="PinkMountain"))


def build_lava(sheets, tiles, preview_dir):
    sh = Sheet("tiles_lava")
    sheets.append(sh)
    spec = blob_set(sh, "LavaPool", LavaPainter(), frames=FRAMES, collider="Grid", speed=SPEED_LAVA)
    tiles.append(dict(spec, folder="Lava"))
    fall_rules, fall_frames = [], []
    for kind, neigh in (("top", [0, 2, 0, 0, 0, 0, 1, 0]), ("mid", [0, 1, 0, 0, 0, 0, 1, 0]),
                        ("end", [0, 1, 0, 0, 0, 0, 2, 0]), ("single", [0, 2, 0, 0, 0, 0, 2, 0])):
        painter = LavaFallPainter(kind)
        names, canv = [], []
        for f in range(FRAMES):
            cv = render_piece_plain(painter, f)
            names.append(sh.add("LavaFall_%s_f%d" % (kind, f), cv))
            canv.append(cv)
        fall_frames.append(canv)
        fall_rules.append({"neighbors": neigh, "sprites": names, "output": "Animation", "speed": SPEED_FALL})
    tiles.append({"type": "rule", "name": "LavaFall", "folder": "Lava", "sheet": sh.name, "collider": "Grid",
                  "defaultSprite": "LavaFall_mid_f0", "rules": fall_rules})
    if preview_dir:
        # lava pool: a pit between two ground blocks, shown over 4 of the 8 frames
        by_name = dict(zip(sh.names, sh.canvases))
        rule_by_key = {tuple(r["neighbors"]): r for r in spec["rules"]}
        out = Canvas(T * 10 * 4 + 12, T * 4)
        for y in range(out.h):
            for x in range(out.w):
                out.px[y][x] = ROCKBG
        for i, f in enumerate((0, 2, 4, 6)):
            def pick(key, cx, cy, f=f):
                r = rule_by_key[tuple(key_to_rule(key))]
                return by_name[r["sprites"][f]]
            pool = [".LLLLLLLL.", ".LLLLLLLL.", ".LLLLLLLL.", ".........."]
            cv = simulate(pool, pick, bg=lambda x, y: ROCKBG, filled="L")
            composite(out, cv, i * (T * 10 + 4), 0)
        write_png(os.path.join(preview_dir, "prev_LavaPool.png"), scaled(out, 3))
        write_strip(os.path.join(preview_dir, "prev_LavaFall.png"), fall_frames, ROCKBG)


def render_piece_plain(painter, frame):
    """A piece without neighbours (used by the stream tiles, which draw their own shape)."""
    from terrain_lib import Geom
    full = [[False] * (3 * T) for _ in range(3 * T)]
    g = Geom.custom(full)
    return render_geom(g, painter, 0, frame)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else "."
    preview_dir = sys.argv[2] if len(sys.argv) > 2 else None
    os.makedirs(out_dir, exist_ok=True)
    if preview_dir:
        os.makedirs(preview_dir, exist_ok=True)

    sheets, tiles = [], []
    build_meadow(sheets, tiles, preview_dir)
    build_mountain(sheets, tiles, preview_dir)
    build_lava(sheets, tiles, preview_dir)

    for sh in sheets:
        write_png(os.path.join(out_dir, sh.name + ".png"), sh.build())
    with open(os.path.join(out_dir, "tiles_spec.json"), "w", encoding="utf-8") as f:
        json.dump({"sheets": [sh.spec() for sh in sheets], "tiles": tiles}, f, indent=1)
    print("wrote %d sheets, %d tiles to %s" % (len(sheets), len(tiles), out_dir))


if __name__ == "__main__":
    main()
