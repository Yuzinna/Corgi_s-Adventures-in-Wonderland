"""
Generates the OPEN version of the orange ClearDoor (two stacked 16x16 tiles, like the closed door).

The door frame (3px each side, top edge, sill) is identical to the closed door so both can be swapped in place.
The body becomes a dark doorway; the leaf swings open to the left and shows as a narrow edge with the knob.
Palette is taken from the closed door in RetroProps1.png. Pure Python (no Pillow).

Usage:  python make_open_door.py <output_dir>
Output: OpenDoor_Upper.png, OpenDoor_Lower.png
"""
import os
import struct
import sys
import zlib

PALETTE = {
    ".": (0, 0, 0, 0),
    "a": (0x00, 0x00, 0x00, 255),   # outline
    "b": (0xFF, 0x80, 0x00, 255),   # orange
    "c": (0xE1, 0x3A, 0x00, 255),   # red-orange frame
    "d": (0xF6, 0x6C, 0x00, 255),   # panel line
    "e": (0xFF, 0xCE, 0x00, 255),   # knob yellow
    "f": (0xFF, 0xE8, 0x6D, 255),   # knob highlight
    "m": (0x16, 0x0C, 0x0C, 255),   # doorway, darkest (top)
    "k": (0x28, 0x16, 0x12, 255),   # doorway
    "l": (0x5C, 0x30, 0x14, 255),   # warm floor glow
    "L": (0xA8, 0x5C, 0x14, 255),   # warm floor glow, bright
}

# x: 0-2 frame (a b c), 3-4 door leaf edge, 5 leaf outline, 6-12 doorway, 13-15 frame (c b a)
UPPER = [
    ".aaaaaaaaaaaaaa.",
    "aabbbbbbbbbbbbaa",
    "abbccccccccccbba",
    "abcaaaaaaaaaacba",
    "abcbcammmmmmmcba",
    "abcdcammmmmmmcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcdcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
]

LOWER = [
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcdcakkkkkkkcba",
    "abcbfakkkkkkkcba",
    "abcbeakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcdcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcakkkkkkkcba",
    "abcbcaklllllkcba",
    "abcbcalLLLLLlcba",
    "abccccccccccccba",
    "adbbbbbbbbbbbbda",
    "aaaaaaaaaaaaaaaa",
]


def write_png(path, rows):
    height, width = len(rows), len(rows[0])
    raw = b"".join(b"\x00" + bytes(c for ch in row for c in PALETTE[ch]) for row in rows)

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


def main(out_dir):
    for name, grid in (("OpenDoor_Upper", UPPER), ("OpenDoor_Lower", LOWER)):
        assert len(grid) == 16 and all(len(r) == 16 for r in grid), name
        os.makedirs(out_dir, exist_ok=True)
        write_png(os.path.join(out_dir, name + ".png"), grid)
    print("wrote OpenDoor_Upper.png, OpenDoor_Lower.png to", out_dir)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "out")
