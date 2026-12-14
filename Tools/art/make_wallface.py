"""Лицевая сторона северной стены подземелья (вид 3/4): бесшовная по горизонтали плитка 32×32 в Endesga 32.

Кирпичная кладка в цветах плиток замка (env_castle_*): тёмный шов, синий камень с бликом по верхней грани,
мох стекает с верха, внизу тень у пола. Запуск: python make_wallface.py → Art/Sprites/Env/env_castle_wallface.png
"""
import os
import random
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites", "Env", "env_castle_wallface.png")
INK, NAVY, STONE, STONE_L, HI = (24, 20, 37), (38, 43, 68), (58, 68, 102), (90, 105, 136), (139, 155, 180)
MOSS_D, MOSS = (25, 60, 62), (38, 92, 66)
RUST = (115, 62, 57)


def main():
    W = H = 32
    rnd = random.Random(3)
    im = Image.new("RGBA", (W, H)); px = im.load()
    rows = [(2, 9), (10, 17), (18, 25)]                 # три ряда кирпичей, низ (26..31) — цоколь в тени
    for y in range(H):
        for x in range(W):
            px[x, y] = NAVY + (255,)
    for r, (y0, y1) in enumerate(rows):
        off = 0 if r % 2 == 0 else 8
        for bx in range(-16, W + 16, 16):              # кирпич 16 px, шов 1 px
            x0 = bx + off
            for y in range(y0, y1):
                for x in range(x0, x0 + 15):
                    if not 0 <= x < W: continue
                    c = STONE
                    if y == y0: c = STONE_L                # верхняя грань светлее
                    if y == y0 and (x - x0) in (2, 3, 9): c = HI
                    if y == y1 - 1 or x == x0 + 14: c = NAVY   # нижняя/правая тень кирпича
                    px[x, y] = c + (255,)
    for x in range(W):                                   # мох по верху + потёки
        px[x, 0] = MOSS_D + (255,); px[x, 1] = (MOSS if x % 5 else MOSS_D) + (255,)
    for x in (3, 11, 20, 27):
        for y in range(2, 2 + rnd.randrange(2, 6)):
            px[x, y] = (MOSS if y < 4 else MOSS_D) + (255,)
    for _ in range(6):                                   # ржавые подтёки и сколы
        x, y = rnd.randrange(W), rnd.randrange(4, 24)
        px[x, y] = RUST + (255,)
    for y in range(26, H):                               # цоколь: тень к полу
        for x in range(W):
            px[x, y] = (INK if y >= 30 else NAVY if (x + y) % 6 else STONE) + (255,)
    im.save(OUT); print("стена →", os.path.relpath(OUT, ROOT))


if __name__ == "__main__":
    main()
