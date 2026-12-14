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
    # убежище v2 по концепту 02_refuge_cave_oasis (владелец 14.12: первая версия «хуйня», делать «как концепты»)
    "r2_tent": (0, "Refuge"),            # кремовый тент на земле
    "r2_campfire": (2, "Refuge"),        # костёр в кольце камней, тренога с котлом
    "r2_log_bench": (0, "Refuge"),
    "r2_portal_arch": (1, "Refuge"),     # каменная арка, фиолетовый вихрь, ступени, знамёна
    "r2_forge_furnace": (13, "Refuge"),  # кирпичная печь с зеркалом и знамёнами
    "r2_workshop": (0, "Refuge"),
    "r2_dock": (4, "Refuge"),
    "r2_fence": (0, "Refuge"),
    "r2_lantern_post": (1, "Refuge"),
    "r2_banner": (1, "Refuge"),
    "r2_crates": (1, "Refuge"),
    "r2_mushrooms": (21, "Refuge"),
    "r2_stalagmite": (2, "Refuge"),
    "r2_rocks": (0, "Refuge"),
    "r2_pedestal": (1, "Refuge"),
    "r2_weapon_rack": (0, "Refuge"),
    # убежище v3 «Кольцо», остров лобби (выбор Claude по концепту lobby.webp, 14.12)
    "l3_campfire": (11, "Refuge"),
    "l3_tent": (3, "Refuge"),
    "l3_tent_b": (6, "Refuge"),
    "l3_jukebox": (0, "Refuge"),
    "l3_sofa": (0, "Refuge"),
    "l3_crate_table": (0, "Refuge"),
    "l3_rug": (0, "Refuge"),
    "l3_notice_board": (11, "Refuge"),
    "l3_altar": (10, "Refuge"),
    "l3_log_bench": (6, "Refuge"),
    "l3_stump": (0, "Refuge"),
    "l3_firewood": (4, "Refuge"),
    "l3_laundry": (5, "Refuge"),
    "l3_crates_sacks": (0, "Refuge"),
    "l3_barrels": (1, "Refuge"),
    "l3_toolbox": (0, "Refuge"),
    "l3_backpack": (1, "Refuge"),
    "l3_books": (1, "Refuge"),
    "l3_bedroll": (4, "Refuge"),
    "l3_pennants": (9, "Refuge"),
    "l3_bridge": (8, "Refuge"),
    "l3_stairs": (3, "Refuge"),
    "l3_crystals": (2, "Refuge"),
    "l3_cushion": (9, "Refuge"),
    "l3_pot_stand": (0, "Refuge"),
    "pickup_gold": (0, "Pickups"),   # валюта 1b
    "pickup_mana": (28, "Pickups"),   # шар маны на латунной подставке (чашки не годятся) — пересмотреть
    "pickup_heart": (2, "Pickups"),   # сердце со швом
    "pickup_potion": (1, "Pickups"),   # красное зелье с заплаткой — 2a
    "pickup_potion_mana": (13, "Pickups"),
    "pickup_potion_mixed": (4, "Pickups"),
    "pickup_bomb": (9, "Pickups"),   # бомба с латунным поясом и искрой — 3
}

# мелкий декор для рассыпателя (Data/Decor): по нескольку вариантов одного предмета — выход → (сырьё, вариант, папка)
EXTRA = {   # выбор Claude по листам 14.12; d_crack и d_flagstones отбракованы (пятна-наклейки, круглые «люки»)
    "d_grass": ("d_grass", 19, "Refuge"), "d_grass_b": ("d_grass_b", 21, "Refuge"), "d_grass_c": ("d_grass", 32, "Refuge"),
    "d_grass_glow": ("d_grass", 49, "Refuge"),
    "d_reeds": ("d_reeds", 0, "Refuge"), "d_reeds_b": ("d_reeds", 7, "Refuge"),
    "d_lily": ("d_lily", 11, "Refuge"), "d_lily_b": ("d_lily", 6, "Refuge"),
    "d_water_rock": ("d_water_rock", 0, "Refuge"), "d_water_rock_b": ("d_water_rock", 8, "Refuge"),
    "d_pebbles": ("d_pebbles", 0, "Refuge"),
    "d_shore_rocks": ("d_shore_rocks", 5, "Refuge"), "d_shore_rocks_b": ("d_shore_rocks", 17, "Refuge"),
    "d_flowers": ("d_flowers", 35, "Refuge"), "d_flowers_b": ("d_flowers", 41, "Refuge"),
    "d_bucket": ("d_bucket", 0, "Refuge"), "d_lantern_floor": ("d_lantern_floor", 4, "Refuge"),
    "d_sack": ("d_sack", 0, "Refuge"), "d_sack_b": ("d_sack", 48, "Refuge"),
    "d_bones": ("d_bones", 1, "Refuge"), "d_bones_b": ("d_bones", 0, "Refuge"),
    # подземелье (рассыпатель decor_dungeon, решётки дверей)
    "dg_brazier": ("dg_brazier", 0, "Dungeon"), "dg_brazier_b": ("dg_brazier", 14, "Dungeon"),
    "dg_torch_stand": ("dg_torch_stand", 1, "Dungeon"), "dg_torch_stand_b": ("dg_torch_stand", 16, "Dungeon"),
    "dg_rubble": ("dg_rubble", 1, "Dungeon"), "dg_rubble_b": ("dg_rubble", 13, "Dungeon"), "dg_rubble_c": ("dg_rubble", 4, "Dungeon"),
    "dg_pillar_broken": ("dg_pillar_broken", 5, "Dungeon"), "dg_pillar_broken_b": ("dg_pillar_broken", 0, "Dungeon"),
    "dg_statue": ("dg_statue", 2, "Dungeon"), "dg_statue_b": ("dg_statue", 9, "Dungeon"),
    "dg_banner": ("dg_banner", 0, "Dungeon"), "dg_banner_b": ("dg_banner", 5, "Dungeon"),
    "dg_crates": ("dg_crates", 0, "Dungeon"), "dg_crates_b": ("dg_crates", 7, "Dungeon"),
    "dg_pots": ("dg_pots", 0, "Dungeon"), "dg_pots_b": ("dg_pots", 1, "Dungeon"),
    "dg_candles": ("dg_candles", 4, "Dungeon"), "dg_candles_b": ("dg_candles", 0, "Dungeon"),
    "dg_weapon_rack": ("dg_weapon_rack", 3, "Dungeon"), "dg_weapon_rack_b": ("dg_weapon_rack", 13, "Dungeon"),
    "dg_chains": ("dg_chains", 1, "Dungeon"), "dg_chains_b": ("dg_chains", 7, "Dungeon"),
    "dg_puddle": ("dg_puddle", 3, "Dungeon"), "dg_puddle_b": ("dg_puddle", 9, "Dungeon"),
    "dg_moss": ("dg_moss", 0, "Dungeon"), "dg_moss_b": ("dg_moss", 20, "Dungeon"),
    "dg_cobweb": ("dg_cobweb", 0, "Dungeon"), "dg_cobweb_b": ("dg_cobweb", 2, "Dungeon"),
    "dg_grate": ("dg_grate", 1, "Dungeon"), "dg_skull_pile": ("dg_skull_pile", 0, "Dungeon"),
    "dg_throne": ("dg_throne", 3, "Dungeon"), "dg_merchant_table": ("dg_merchant_table", 2, "Dungeon"),
    "dg_display_stand": ("dg_display_stand", 0, "Dungeon"),
    "dg_cracks": ("dg_cracks", 1, "Dungeon"), "dg_cracks_b": ("dg_cracks", 8, "Dungeon"), "dg_cracks_c": ("dg_cracks", 4, "Dungeon"),
}

CROP16 = set()

# перекраска по Endesga 32: мох подземелья — тёмный, как мох на плитках стен (яркая зелень читалась кустом)
_MOSS = {"63c74d": "3e8948", "3e8948": "265c42", "265c42": "193c3e", "fee761": "63c74d", "feae34": "3e8948", "ffffff": "8b9bb4", "c0cbdc": "5a6988"}
RECOLOR = {"dg_moss": _MOSS, "dg_moss_b": _MOSS}


def recolor(im, table):
    hx = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
    remap = {hx(k): hx(v) for k, v in table.items()}; px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and (r, g, b) in remap: px[x, y] = remap[(r, g, b)] + (255,)
    return im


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
    for name, (raw, idx, folder) in EXTRA.items():
        src = os.path.join(RAW, raw, f"{raw}_{idx:02d}.png")
        if not os.path.exists(src): print("пропуск", name); continue
        out = os.path.join(SPR, folder, name + ".png"); os.makedirs(os.path.dirname(out), exist_ok=True)
        im = hard(Image.open(src))
        if name in RECOLOR: im = recolor(im, RECOLOR[name])
        im.save(out); print(name, "→", os.path.relpath(out, ROOT))
