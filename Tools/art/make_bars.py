"""Решётка двери подземелья (DoorView роняет её при запирании): бесшовная плитка из прутьев в Endesga 32.

dg_bars.png 32×48 — плитка по горизонтали (северная/южная дверь, Tiled по ширине проёма);
dg_bars_side.png 16×32 — плитка по вертикали (боковые двери: прут, видимый сбоку). Запуск: python make_bars.py
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites", "Dungeon")
INK, D, M, L, H = (24, 20, 37), (38, 43, 68), (58, 68, 102), (90, 105, 136), (139, 155, 180)
RUST, RUST_D = (190, 74, 47), (115, 62, 57)


def bar(px, x, y0, y1, spike):
    """Вертикальный прут шириной 6: контур, тень, металл, блик; внизу — остриё."""
    for y in range(y0, y1):
        px[x, y] = INK; px[x + 1, y] = D; px[x + 2, y] = M; px[x + 3, y] = L if y % 7 else H; px[x + 4, y] = M; px[x + 5, y] = INK
    if spike:
        for i, y in enumerate(range(y1, y1 + 4)):
            for dx in range(i, 6 - i):
                px[x + dx, y] = INK if dx in (i, 5 - i) or i == 3 else (L if dx == 3 else M)


def cross(px, w, y, rust):
    for x in range(w):
        px[x, y] = INK; px[x, y + 3] = INK
        px[x, y + 1] = H if x % 8 == 3 else L; px[x, y + 2] = (RUST if x % 11 == 5 else M) if rust else M
    for x in range(2, w, 8):          # заклёпки
        px[x, y + 1] = RUST_D


def main():
    os.makedirs(OUT, exist_ok=True)
    im = Image.new("RGBA", (32, 48), (0, 0, 0, 0)); px = im.load()
    for x in (3, 19): bar(px, x, 0, 44, True)
    cross(px, 32, 6, False); cross(px, 32, 26, True)
    im.save(os.path.join(OUT, "dg_bars.png"))
    im = Image.new("RGBA", (16, 32), (0, 0, 0, 0)); px = im.load()
    for y in range(32):                # прут сбоку: толстая балка с заклёпками
        for x in range(4, 12):
            px[x, y] = INK if x in (4, 11) else (L if x == 6 else (H if x == 7 and y % 9 == 2 else M))
        if y % 8 == 3: px[8, y] = RUST_D
    im.save(os.path.join(OUT, "dg_bars_side.png"))
    print("решётки → Art/Sprites/Dungeon")


if __name__ == "__main__":
    main()
