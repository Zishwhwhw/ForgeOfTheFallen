"""Тайлсеты убежища (gen_tiles.py) → Assets/_Project/Art/Tiles/Refuge/<set>/.

Каждая плитка: <set>_<NW><NE><SW><SE>.png, где буква угла L (низ: вода/пропасть) или U (верх: земля).
По этим именам сборщик убежища (SliceScenes.RefugeTiles) подбирает плитку под углы сетки (Wang по углам).
Палитра — Endesga 32 (art bible), альфа жёсткая. Запуск: python place_tiles.py
"""
import json, os
from PIL import Image
from pack_chars import endesga

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "ArtSource", "raw", "pixellab", "tiles_refuge")
DST = os.path.join(ROOT, "Assets", "_Project", "Art", "Tiles", "Refuge")
L = {"lower": "L", "upper": "U", "transition": "T"}

if __name__ == "__main__":
    for name in sorted(os.listdir(RAW)):
        meta_path = os.path.join(RAW, name, "tileset.json")
        if not os.path.exists(meta_path): continue
        meta = json.load(open(meta_path, encoding="utf-8"))
        out = os.path.join(DST, name); os.makedirs(out, exist_ok=True)
        seen = set()
        for t in meta["tiles"]:
            c = t["corners"]; code = "".join(L[c[k]] for k in ("NW", "NE", "SW", "SE"))
            if code in seen: continue          # близнецы (только у transition_size=1.0) — берём первый
            seen.add(code)
            im = endesga(Image.open(os.path.join(RAW, name, "tiles", t["id"] + ".png")))
            im.save(os.path.join(out, f"{name}_{code}.png"))
        print(name, "плиток", len(seen))
