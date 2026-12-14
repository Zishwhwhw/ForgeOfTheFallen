"""Иконки точек взаимодействия (Endesga 32, 32×32, жёсткая альфа) из готовых спрайтов перекраской.

dg_icon_maxhp — золотое сердце с плюсом (фонтан: +макс. здоровье), из pickup_heart.
Запуск: python make_icons.py → Art/Sprites/Dungeon/dg_icon_*.png
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites")
HEX = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
GOLD = {"a22633": "f77622", "e43b44": "feae34", "f6757a": "fee761", "733e39": "be4a2f", "be4a2f": "d77643"}


def main():
    im = Image.open(os.path.join(ART, "Pickups", "pickup_heart.png")).convert("RGBA")
    px = im.load()
    remap = {HEX(k): HEX(v) for k, v in GOLD.items()}
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and (r, g, b) in remap: px[x, y] = remap[(r, g, b)] + (255,)
    ink, white = HEX("181425") + (255,), HEX("ffffff") + (255,)
    cx, cy = 25, 6                                     # плюс в правом верхнем углу: белый крест в чёрной обводке
    for dx in range(-3, 4):
        for dy in range(-3, 4):
            if (abs(dx) <= 1 and abs(dy) <= 3) or (abs(dy) <= 1 and abs(dx) <= 3): px[cx + dx, cy + dy] = ink
    for d in range(-2, 3):
        px[cx + d, cy] = white; px[cx, cy + d] = white
    out = os.path.join(ART, "Dungeon", "dg_icon_maxhp.png"); im.save(out); print("иконка →", os.path.relpath(out, ROOT))


if __name__ == "__main__":
    main()
