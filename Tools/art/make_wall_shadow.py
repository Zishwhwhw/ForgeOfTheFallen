"""Тень от стен на полу подземелья (Endesga 32, жёсткая альфа, дизеринг вместо полупрозрачности).

env_wall_shadow.png      32×8 — под северной стеной (тёмный край сверху), бесшовная по горизонтали;
env_wall_shadow_side.png 8×32 — у боковых стен (тёмный край слева; для восточной — flipX), бесшовная по вертикали.
Запуск: python make_wall_shadow.py → Art/Sprites/Env/
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ENV = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites", "Env")
INK, NAVY = (24, 20, 37, 255), (38, 43, 68, 255)


def band(d, a):
    """Цвет пикселя на расстоянии d от стены (a — координата вдоль стены) или None."""
    if d == 0: return INK
    if d == 1: return NAVY
    if d in (2, 3): return NAVY if (a + d) % 2 == 0 else None          # шахматка 50 %
    if d in (4, 5): return NAVY if (a + 2 * d) % 4 == 0 else None      # редкие точки 25 %
    return None


def main():
    top = Image.new("RGBA", (32, 8), (0, 0, 0, 0)); side = Image.new("RGBA", (8, 32), (0, 0, 0, 0))
    for a in range(32):
        for d in range(8):
            c = band(d, a)
            if c: top.putpixel((a, d), c); side.putpixel((d, a), c)
    top.save(os.path.join(ENV, "env_wall_shadow.png")); side.save(os.path.join(ENV, "env_wall_shadow_side.png"))
    print("тени → Art/Sprites/Env/env_wall_shadow(_side).png")


if __name__ == "__main__":
    main()
