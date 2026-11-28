"""
Generates the game logo "이상한 나라의 코기" shown when the corgi first reaches the hub (Hub_Village).

Pixel-art look: the Korean title is drawn with the project's pixel font Galmuri11 at its native 12 px size
(sharp, no anti-aliasing) and enlarged by whole pixels ("이상한 나라의" x2, "코기" x4, bold), filled with a vertical
colour ramp, outlined in dark navy and given a hard drop shadow. A few twinkles are scattered around and the
English name runs underneath.
The logo is shown on a UI overlay, which the world greyscale post-process does not reach, so it is greyed here
with the same formula as InnerWorldColorRestore.shader (luminance 0.299/0.587/0.114 in linear space, blended by
--grey, default 0.9 = an exploration room before any area is restored). Use --grey 0 for the full-colour logo.
Needs Pillow (the other generators are pure Python; this one has to rasterise the font).

Output (transparent PNG):
  <output_png>   about 300 x 150 px. Shown on a UI overlay at a whole-number scale (point filter).

Usage:  python -B make_title_logo.py <output_png> [preview_png] [--grey 0.9]
  Run from the repository root (the font and the corgi sprite are read from Assets/).
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

FONT = "Assets/TextMesh Pro/Fonts/Korean/Galmuri11.ttf"
FONT_SIZE = 12  # Galmuri11 is crisp at 12 px

OUTLINE = (0x1B, 0x1B, 0x3A, 255)
SHADOW = (0x0D, 0x0D, 0x1F, 200)

# vertical colour ramps, top to bottom
RAMP_TITLE = [(0xFF, 0xF6, 0xB8), (0xFF, 0xE0, 0x66), (0xFF, 0xC2, 0x45), (0xFF, 0x9E, 0x3D)]
RAMP_SUB = [(0xFF, 0xE4, 0xF1), (0xFF, 0xB3, 0xD9), (0xF2, 0x77, 0xB5)]
RAMP_EN = [(0xE8, 0xF6, 0xFF), (0xB8, 0xE4, 0xFF)]
STAR_LIGHT = (0xFF, 0xFF, 0xE0, 255)
STAR_MID = (0xFF, 0xE0, 0x66, 255)


def text_mask(text, scale, bold=False):
    """Binary mask of the text at FONT_SIZE, enlarged by whole pixels. bold draws it twice, one font pixel apart."""
    font = ImageFont.truetype(FONT, FONT_SIZE)
    probe = Image.new("L", (FONT_SIZE * (len(text) + 2), FONT_SIZE * 2), 0)
    draw = ImageDraw.Draw(probe)
    draw.fontmode = "1"
    draw.text((1, 1), text, fill=255, font=font)
    if bold:
        draw.text((2, 1), text, fill=255, font=font)
    box = probe.getbbox()
    mask = probe.crop(box).point(lambda v: 255 if v > 127 else 0)
    return mask.resize((mask.width * scale, mask.height * scale), Image.NEAREST)


def ramp_fill(mask, ramp):
    """Colours the mask with a vertical ramp (bands of equal height)."""
    out = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    px = out.load()
    m = mask.load()
    for y in range(mask.height):
        band = min(len(ramp) - 1, y * len(ramp) // max(1, mask.height))
        r, g, b = ramp[band]
        for x in range(mask.width):
            if m[x, y]:
                px[x, y] = (r, g, b, 255)
    return out


def dilate(mask, radius):
    """Square dilation of a binary mask (outline thickness)."""
    src = mask.load()
    out = Image.new("L", (mask.width + radius * 2, mask.height + radius * 2), 0)
    dst = out.load()
    for y in range(mask.height):
        for x in range(mask.width):
            if src[x, y]:
                for dy in range(-radius, radius + 1):
                    for dx in range(-radius, radius + 1):
                        dst[x + radius + dx, y + radius + dy] = 255
    return out


def stamp(canvas, mask, ramp, x, y, outline=2, shadow=3):
    """Shadow, outline and filled text with its top-left at (x, y) (the outline grows outward)."""
    grown = dilate(mask, outline)
    shadow_img = Image.new("RGBA", grown.size, SHADOW)
    canvas.paste(shadow_img, (x - outline, y - outline + shadow), grown)
    outline_img = Image.new("RGBA", grown.size, OUTLINE)
    canvas.paste(outline_img, (x - outline, y - outline), grown)
    filled = ramp_fill(mask, ramp)
    canvas.paste(filled, (x, y), filled)


def star(canvas, cx, cy, big):
    px = canvas.load()
    points = [(0, 0, STAR_LIGHT)]
    arm = 2 if big else 1
    for i in range(1, arm + 1):
        color = STAR_LIGHT if i == 1 else STAR_MID
        points += [(i, 0, color), (-i, 0, color), (0, i, color), (0, -i, color)]
    for dx, dy, color in points:
        for sy in range(2):
            for sx in range(2):
                x, y = cx + dx * 2 + sx, cy + dy * 2 + sy
                if 0 <= x < canvas.width and 0 <= y < canvas.height:
                    px[x, y] = color


def make_logo():
    sub = text_mask("이상한 나라의", 2)
    title = text_mask("코기", 4, bold=True)
    english = text_mask("Corgi's Adventures in Wonderland", 1)

    width = max(sub.width, title.width, english.width) + 40
    height = 10 + sub.height + 6 + title.height + 8 + english.height + 14
    canvas = Image.new("RGBA", (width, height), (0, 0, 0, 0))

    y = 10
    stamp(canvas, sub, RAMP_SUB, (width - sub.width) // 2, y)
    y += sub.height + 6

    row_x = (width - title.width) // 2
    stamp(canvas, title, RAMP_TITLE, row_x, y, outline=3, shadow=4)
    title_bottom = y + title.height
    y += title.height + 8

    stamp(canvas, english, RAMP_EN, (width - english.width) // 2, y, outline=1, shadow=1)

    # twinkles around the title
    for cx, cy, big in ((row_x - 14, title_bottom - 30, True), (row_x + title.width + 10, title_bottom - 40, True),
                        (row_x - 6, title_bottom - 8, False), (width // 2 + sub.width // 2 + 10, 6, False),
                        (width // 2 - sub.width // 2 - 12, 18, False)):
        star(canvas, cx, cy, big)

    return canvas.crop(canvas.getbbox())


def srgb_to_linear(c):
    c /= 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def linear_to_srgb(c):
    c = min(1.0, max(0.0, c))
    v = c * 12.92 if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055
    return int(round(v * 255))


def greyed(image, blend):
    """Same as InnerWorldColorRestore.shader: lerp(colour, luminance, blend) in linear space."""
    if blend <= 0:
        return image
    out = image.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            lr, lg, lb = srgb_to_linear(r), srgb_to_linear(g), srgb_to_linear(b)
            grey = 0.299 * lr + 0.587 * lg + 0.114 * lb
            px[x, y] = (linear_to_srgb(lr + (grey - lr) * blend), linear_to_srgb(lg + (grey - lg) * blend),
                        linear_to_srgb(lb + (grey - lb) * blend), a)
    return out


def main():
    args = sys.argv[1:]
    grey = 0.9
    if "--grey" in args:
        i = args.index("--grey")
        grey = float(args[i + 1])
        del args[i:i + 2]
    if not args:
        print(__doc__)
        sys.exit(1)

    logo = greyed(make_logo(), grey)
    out = args[0]
    os.makedirs(os.path.dirname(out) or ".", exist_ok=True)
    logo.save(out)
    print("wrote", out, logo.size)

    if len(args) >= 2:
        preview = Image.new("RGBA", (logo.width * 3 + 40, logo.height * 3 + 40), (0x44, 0x4C, 0x66, 255))
        big = logo.resize((logo.width * 3, logo.height * 3), Image.NEAREST)
        preview.paste(big, (20, 20), big)
        preview.save(args[1])
        print("preview:", args[1])


if __name__ == "__main__":
    main()
