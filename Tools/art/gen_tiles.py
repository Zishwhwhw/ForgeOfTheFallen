"""Тайлсеты убежища (пещера-оазис, концепт Research/concepts/02_refuge_cave_oasis.jpg): PixelLab create-tileset, mode=pro, 32 px.

Wang-тайлсеты по углам (lower/upper), общий верх — земляной пол пещеры:
  refuge_lake  — вода озера (низ) / земля (верх), берег-камень
  refuge_chasm — тёмная пропасть пещеры (низ) / та же земля (верх), скальный обрыв
Второй набор берёт плитку земли из первого (upper_reference_image) — пол совпадает пиксель в пиксель.

Запуск: python gen_tiles.py [name ...]  → ArtSource/raw/pixellab/tiles_refuge/<name>/ (tiles/*.png + tileset.json + _sheet.png)
Укладка в Unity — Tools/art/place_tiles.py → Art/Tiles/Refuge, сборщик убежища (SliceScenes.RefugeTiles).
"""
import base64, io, json, os, sys, time
from PIL import Image
import pl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "ArtSource", "raw", "pixellab", "tiles_refuge")
CONCEPT = os.path.join(ROOT, "Research", "concepts", "02_refuge_cave_oasis.jpg")

DIRT = "warm packed earth floor of an underground cave camp, dusty mauve-brown dirt with small pebbles and faint footpaths"


def style_image():
    """Концепт нарисован пикселем ×4: вырезаем низ (земля, берег, озеро, обрыв) и возвращаем к родному размеру."""
    im = Image.open(CONCEPT).convert("RGB").crop((0, 240, 1280, 720))
    return im.resize((im.width // 4, im.height // 4), Image.NEAREST)


SPECS = {
    "refuge_lake": dict(
        lower_description="dark calm underground lake water, deep teal and blue with soft glowing cyan reflections",
        upper_description=DIRT,
        transition_description="low bank of wet dark grey-violet rock along the water",
        transition_size=0.25, lower_walkable=False, upper_walkable=True),
    "refuge_chasm": dict(
        lower_description="bottomless dark cave chasm, near-black deep blue void with faint distant mist",
        upper_description=DIRT,
        transition_description="jagged grey-violet rock cliff edge dropping into the darkness",
        transition_size=0.5, lower_walkable=False, upper_walkable=True),
}


def upper_tile(name):
    """Плитка, где все 4 угла — upper (чистая земля)."""
    data = json.load(open(os.path.join(OUT, name, "tileset.json"), encoding="utf-8"))
    for t in data["tiles"]:
        if all(v == "upper" for v in t["corners"].values()):
            return Image.open(os.path.join(OUT, name, "tiles", t["id"] + ".png"))
    return None


def submit(name):
    body = dict(SPECS[name])
    body.update(mode="pro", tile_size={"width": 32, "height": 32}, view="high top-down",
                style_image=pl.b64img(style_image()))   # палитру задаёт картинка стиля; Endesga — в place_tiles.py
    if name != "refuge_lake" and os.path.exists(os.path.join(OUT, "refuge_lake", "tileset.json")):
        up = upper_tile("refuge_lake")
        if up: body["upper_reference_image"] = pl.b64img(up)
    r = pl.req("POST", "/create-tileset", body, timeout=300)
    return r


def fetch(name, tileset_id):
    d = os.path.join(OUT, name); os.makedirs(os.path.join(d, "tiles"), exist_ok=True)
    t = pl.req("GET", f"/tilesets/{tileset_id}")
    ts = t.get("tileset") or t
    tiles = ts.get("tiles") or (ts.get("tileset_data") or {}).get("tiles") or []
    meta = {"id": tileset_id, "spec": SPECS[name], "tiles": []}
    ims = []
    for tile in tiles:
        img = tile.get("image") or {}
        b = img.get("base64") if isinstance(img, dict) else img
        im = Image.open(io.BytesIO(base64.b64decode(b))).convert("RGBA")
        im.save(os.path.join(d, "tiles", str(tile["id"]) + ".png")); ims.append(im)
        meta["tiles"].append({"id": str(tile["id"]), "corners": tile.get("corners"), "pattern_4x4": tile.get("pattern_4x4")})
    json.dump(meta, open(os.path.join(d, "tileset.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    if ims:
        n = ims[0].width; cols = 5 if len(ims) > 16 else 4; S = 3
        sheet = Image.new("RGBA", (cols * n * S, ((len(ims) + cols - 1) // cols) * n * S), (38, 43, 68, 255))
        for k, im in enumerate(ims):
            b2 = im.resize((n * S, n * S), Image.NEAREST); sheet.paste(b2, ((k % cols) * n * S, (k // cols) * n * S), b2)
        sheet.save(os.path.join(d, "_sheet.png"))
    print(name, "плиток", len(ims), flush=True)


def run(names):
    for name in names:          # по очереди: второй набор берёт землю из первого
        if os.path.exists(os.path.join(OUT, name, "tileset.json")): print(name, "уже есть"); continue
        while True:             # лимит 8 фоновых задач на аккаунт (429) — ждём, пока освободится слот
            try: r = submit(name); break
            except SystemExit as e:
                if "429" not in str(e): raise
                print(name, "очередь занята, жду", flush=True); time.sleep(30)
        tid = r.get("tileset_id") or r.get("id")
        jid = r.get("background_job_id") or r.get("job_id")
        print(name, "отправлено", tid, jid, flush=True)
        for _ in range(180):
            time.sleep(15)
            if jid:
                j = pl.req("GET", f"/background-jobs/{jid}")
                st = j.get("status")
                if st in ("failed", "error", "cancelled"): print(name, "провал", str(j)[:400], flush=True); break
                if st != "completed": continue
            try: fetch(name, tid); break
            except SystemExit as e:
                if jid: print(name, "ошибка чтения", str(e)[:300], flush=True); break
    print("ГОТОВО", flush=True)


if __name__ == "__main__":
    run(sys.argv[1:] or list(SPECS))
