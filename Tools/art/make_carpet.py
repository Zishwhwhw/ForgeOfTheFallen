"""Ковровая дорожка тронного зала (ориентир Замка, GDD §8): бесшовная по вертикали плитка 96×32 в Endesga 32.

Красное полотно, золотая кайма, ромбы по центру, потёртости. Рисуется SpriteRenderer в режиме Tiled (FullRect).
Запуск: python make_carpet.py → Art/Sprites/Dungeon/dg_carpet.png
"""
import os
import random
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites", "Dungeon", "dg_carpet.png")
INK, RED_D, RED, RED_L = (24, 20, 37), (62, 39, 49), (162, 38, 51), (228, 59, 68)
GOLD_D, GOLD, GOLD_L = (184, 111, 80), (247, 118, 34), (254, 174, 52)


def main():
    W, H = 96, 32
    rnd = random.Random(7)
    im = Image.new("RGBA", (W, H)); px = im.load()
    for y in range(H):
        for x in range(W):
            c = RED
            if x < 2 or x >= W - 2: c = INK
            elif x < 4 or x >= W - 4: c = GOLD_D
            elif x < 6 or x >= W - 6: c = GOLD if (y // 2) % 2 else GOLD_L
            elif x < 8 or x >= W - 8: c = RED_D
            else:
                cx, cy = abs(x - W // 2), abs((y % 32) - 16)
                d = cx * 0.6 + cy
                if 11 <= d < 13: c = GOLD
                elif 6 <= d < 8: c = GOLD_D
                elif d < 3: c = GOLD_L
                elif (x + y) % 9 == 0: c = RED_L
            px[x, y] = c + (255,)
    for _ in range(40):                      # потёртости
        x, y = rnd.randrange(8, W - 8), rnd.randrange(H)
        px[x, y] = RED_D + (255,)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    im.save(OUT); print("ковёр →", os.path.relpath(OUT, ROOT))


if __name__ == "__main__":
    main()
