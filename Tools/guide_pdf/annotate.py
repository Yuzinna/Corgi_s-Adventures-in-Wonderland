"""스크린샷에 노란 번호 배지(그림 설명의 1, 2, 3)를 찍어 fig/에 넣는다.

저장소 루트에서:
    python Tools/guide_pdf/annotate.py 원본.png Tools/guide_pdf/fig/savepoint.png 1114,760,1 300,200,2
    python Tools/guide_pdf/annotate.py 원본.png 결과.png 40,30,1 --r 18 --crop 0,0,1280,720

배지는 "x,y,번호"(원본 픽셀 좌표, 왼쪽 위가 0,0)로 준다. 자르기(--crop)는 배지를 찍은 뒤에 한다.
반지름 --r은 2560x1440 게임 화면에 36(기본), 작은 창 캡처에 18 정도가 맞다.
필요한 패키지: pillow
"""
import argparse

from PIL import Image, ImageDraw, ImageFont

FONT = r"C:\Windows\Fonts\malgunbd.ttf"


def badge(im, x, y, n, r):
    d = ImageDraw.Draw(im)
    font = ImageFont.truetype(FONT, max(12, int(r * 1.25)))
    d.ellipse((x - r - 4, y - r - 4, x + r + 4, y + r + 4), fill=(0, 0, 0))
    d.ellipse((x - r, y - r, x + r, y + r), fill=(255, 214, 0))
    t = str(n)
    bb = d.textbbox((0, 0), t, font=font)
    d.text((x - (bb[2] - bb[0]) / 2 - bb[0], y - (bb[3] - bb[1]) / 2 - bb[1] - 2), t, font=font, fill=(0, 0, 0))


def main():
    ap = argparse.ArgumentParser(description="스크린샷에 번호 배지를 찍는다")
    ap.add_argument("src")
    ap.add_argument("dst")
    ap.add_argument("badges", nargs="*", help="x,y,번호")
    ap.add_argument("--r", type=int, default=36, help="배지 반지름(px)")
    ap.add_argument("--crop", help="x0,y0,x1,y1")
    a = ap.parse_args()

    im = Image.open(a.src).convert("RGB")
    for b in a.badges:
        x, y, n = b.split(",")
        badge(im, int(x), int(y), n, a.r)
    if a.crop:
        im = im.crop(tuple(int(v) for v in a.crop.split(",")))
    im.save(a.dst, optimize=True)
    print(a.dst, im.size)


if __name__ == "__main__":
    main()
