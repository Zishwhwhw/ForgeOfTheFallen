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
    "prop_portal": (0, "Props"),   # латунная шестерня-арка над огненной ямой — 6b
    "prop_merchant_stall": (14, "Props"),   # тележка с красным навесом и зельями
    "prop_barrel": (0, "Props"),   # ящики + бочка + шестерня — 4b
    "prop_cover": (4, "Props"),   # каменный блок в клёпаном железе
    "prop_crystal": (0, "Props"),
    "hazard_spikes": (4, "Env"),
    "hazard_lava": (9, "Env"),
    # убежище (GDD §9): пещера-оазис, костры, лом, озеро
    "refuge_campfire": (0, "Refuge"),
    "refuge_tent": (0, "Refuge"),
    "refuge_scrap_pile": (2, "Refuge"),
    "refuge_rock": (1, "Refuge"),
    "refuge_mushrooms": (3, "Refuge"),
    "refuge_pedestal": (1, "Refuge"),
    "refuge_board": (2, "Refuge"),
    "refuge_lantern": (0, "Refuge"),
    "refuge_water": (13, "Refuge"),
    "pickup_gold": (0, "Pickups"),   # валюта 1b
    "pickup_mana": (28, "Pickups"),   # шар маны на латунной подставке (чашки не годятся) — пересмотреть
    "pickup_heart": (2, "Pickups"),   # сердце со швом
    "pickup_potion": (1, "Pickups"),   # красное зелье с заплаткой — 2a
    "pickup_potion_mana": (13, "Pickups"),
    "pickup_potion_mixed": (4, "Pickups"),
    "pickup_bomb": (9, "Pickups"),   # бомба с латунным поясом и искрой — 3
}


CROP16 = {"refuge_water"}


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
        im = hard(Image.open(src))
        if name in CROP16:      # у плитки воды рамка по краю — в Tiled видна сетка; берём центр 16×16
            c = (im.width - 16) // 2; im = im.crop((c, c, c + 16, c + 16))
        im.save(out); print(name, "→", os.path.relpath(out, ROOT))
