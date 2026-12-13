"""Выбранные варианты пропсов/пикапов (ArtSource/raw/pixellab/props_v1) → Assets/_Project/Art/Sprites.

PICKS: имя → (номер варианта, папка в Art/Sprites). Альфа жёсткая. Запуск: python place_props.py
Сборщик среза («FotF → Собрать → Срез») подставляет эти спрайты вместо серых заглушек.
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "ArtSource", "raw", "pixellab", "props_v1")
SPR = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites")

PICKS = {   # выбор Claude по концепт-листам 07/09 (владелец доверил мелкие ассеты, 27.11)
    "prop_fountain": (0, "Props"),       # стеклянный бак с сердцем, манометр, знамя — 1c
    "prop_shrine": (8, "Props"),         # каменная арка, латунный колокол, знамёна — 2b
    "prop_cage": (0, "Props"),
    "prop_portal": (None, "Props"),
    "prop_merchant_stall": (None, "Props"),
    "prop_barrel": (None, "Props"),
    "prop_cover": (None, "Props"),
    "prop_crystal": (None, "Props"),
    "hazard_spikes": (None, "Env"),
    "hazard_lava": (None, "Env"),
    "pickup_gold": (None, "Pickups"),
    "pickup_mana": (None, "Pickups"),
    "pickup_heart": (None, "Pickups"),
    "pickup_potion": (None, "Pickups"),
    "pickup_bomb": (None, "Pickups"),
}


def hard(im):
    im = im.convert("RGBA"); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= 128 else (0, 0, 0, 0)
    return im


if __name__ == "__main__":
    for name, (idx, folder) in PICKS.items():
        src = os.path.join(RAW, name, f"{name}_{idx:02d}.png") if idx is not None else None
        if not src or not os.path.exists(src): print("пропуск", name); continue
        out = os.path.join(SPR, folder, name + ".png"); os.makedirs(os.path.dirname(out), exist_ok=True)
        hard(Image.open(src)).save(out); print(name, "→", os.path.relpath(out, ROOT))
