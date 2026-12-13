"""Пропсы и пикапы: PixelLab generate-with-style-v2 (стиль = готовые пропсы/оружие, палитра Endesga 32) → варианты на выбор.

Запуск: python gen_props.py [name ...]   (без аргументов — все из SPECS, что ещё не сгенерированы)
Варианты: ArtSource/raw/pixellab/props_v1/<name>/<name>_NN.png + _sheet.png. Очередь уважает лимит 8 задач (429 → ждать).
Выбор и перенос в Assets — Tools/art/place_props.py.
"""
import base64, io, json, os, sys, time
from PIL import Image
import pl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "ArtSource", "raw", "pixellab", "props_v1")
SPR = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites")
STYLE = ("same pixel art as the reference props: crisp pixels, 1px dark outline in the object's own colour family, light from top-left, "
         "one shade and one highlight per material, chunky readable silhouette, low top-down 3/4 view, scrap riveted together with brass staples, "
         "rust and dark steel, ember-orange glow. No text, no letters.")


def ref(rel, size=None):
    im = Image.open(os.path.join(SPR, rel)).convert("RGBA")
    if im.width > im.height * 1.5: im = im.crop((0, 0, im.height, im.height))      # лента кадров → первый кадр
    if size:
        c = Image.new("RGBA", (size, size), (0, 0, 0, 0)); im.thumbnail((size, size), Image.NEAREST)
        c.paste(im, ((size - im.width) // 2, (size - im.height) // 2), im); im = c
    return im


R32 = lambda: [ref("Weapons/weapon_eternal_sword.png", 32), ref("Weapons/weapon_nailgun.png", 32)]
R48 = lambda: [ref("Props/prop_chest.png", 48), ref("Enemies/Skeleton/enemy_skeleton_idle_side.png", 48)]
R64 = lambda: [ref("Props/prop_door_locked.png", 64), ref("Props/prop_training_dummy.png", 64)]

def concept(name, size):
    """Вырезка концепта убежища (ArtSource/refuge_v2/concept_*.png, пиксель ×4) → родной размер, вписать в квадрат size."""
    im = Image.open(os.path.join(ROOT, "ArtSource", "refuge_v2", f"concept_{name}.png")).convert("RGBA")
    im = im.resize((im.width // 4, im.height // 4), Image.NEAREST)
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0)); im.thumbnail((size, size), Image.NEAREST)
    c.paste(im, ((size - im.width) // 2, (size - im.height) // 2)); return c


RC64 = lambda *names: (lambda: [concept(n, 64) for n in names] + [ref("Props/prop_training_dummy.png", 64)])
RC48 = lambda *names: (lambda: [concept(n, 48) for n in names] + [ref("Props/prop_chest.png", 48)])

SPECS = {
    # пропсы комнат (концепт-лист 07: фонтан 1c, святилище 2b, бочки 4b, портал 6b)
    "prop_fountain": (R64, "healing fountain: riveted brass pipe tank with a glass cylinder full of glowing orange liquid with a heart shape inside, pressure gauge, stone base with a small red banner with a brass cross"),
    "prop_shrine": (R64, "small shrine: stone arch with a hanging brass bell above a round stone water basin with blue water, two short red banners with brass crosses"),
    "prop_portal": (R64, "floor portal: round riveted stone ring around a deep glowing ember-orange pit, brass gear arch behind it, seen from low top-down"),
    "prop_cage": (R48, "iron prison cage with thick riveted bars and a brass padlock, empty inside, standing on the floor"),
    "prop_merchant_stall": (R64, "merchant stall: small wooden cart with a red canopy, shelves with colourful potion bottles, a brass lantern hanging, wooden wheel"),
    "prop_barrel": (R48, "stack of two riveted iron-banded wooden crates and a barrel, a small brass gear leaning on them"),
    "prop_cover": (R48, "low broken stone wall chunk reinforced with riveted rusty iron plates, waist-high cover"),
    "prop_crystal": (R32, "large pink-magenta crystal cluster set in a riveted brass base, glowing softly, small"),
    "hazard_spikes": (R32, "floor spike trap tile: sharp steel spikes sticking out of a square riveted iron grate, flat on the floor, top-down"),
    "hazard_lava": (R32, "square floor tile of molten lava: bright orange and yellow glowing magma with dark crust cracks, flat on the floor, top-down, fills the whole tile"),
    # убежище — пещера-оазис у подземного озера, тёплый свет костров среди камня и лома (GDD §9)
    "refuge_campfire": (R48, "campfire: burning logs and bent scrap metal in a ring of stones, bright warm orange flames, cosy"),
    "refuge_tent": (R64, "survivor lean-to shelter made of patched canvas cloth stretched over scrap poles and riveted iron sheets, a bedroll inside"),
    "refuge_scrap_pile": (R48, "pile of scrap: rusty pipes, brass gears, bent iron plates and a broken wheel"),
    "refuge_rock": (R48, "cluster of dark cave boulders with two small stalagmites, grey-blue stone"),
    "refuge_mushrooms": (R32, "small cluster of glowing cyan cave mushrooms on a mossy stone, tiny"),
    "refuge_pedestal": (R48, "round low stone pedestal with a riveted brass rim and two small brass lamps, empty top, seen from low top-down"),
    "refuge_board": (R64, "wide wooden weapon rack board with iron pegs and brass rivets, empty, a small red banner on top, wall-mounted look standing on two legs"),
    "refuge_lantern": (R32, "standing brass lantern on a scrap iron pole with a warm orange flame inside, tiny"),
    "refuge_water": (R32, "square floor tile of dark calm underground lake water: deep blue and teal with small light ripples, flat on the floor, top-down, fills the whole tile"),
    # убежище v2 — строго по концепту 02_refuge_cave_oasis (владелец 14.12: «как концепты»)
    "r2_tent": (RC64("tent", "campfire"), "survivors' tent: cream patched canvas sheet over a wooden pole frame, open front with a bedroll and a small lantern inside, a red cloth flap, wooden crate beside it"),
    "r2_campfire": (RC48("campfire"), "camp bonfire: stacked logs burning with big warm orange flames in a ring of grey stones, a wooden tripod with a hanging iron cooking pot"),
    "r2_log_bench": (RC48("campfire"), "short wooden log bench, a sawn log lying on its side with a small cushion"),
    "r2_portal_arch": (RC64("portal"), "ancient stone portal arch of grey-violet blocks with a swirling glowing purple vortex inside, stone steps in front, two red banners with a golden sun emblem on wooden poles at the sides"),
    "r2_forge_furnace": (RC64("forge"), "Franken's forge furnace: big domed brick furnace with a glowing orange fire mouth, an oval brass-framed mirror on top, copper pipes, red banners with a sun emblem"),
    "r2_workshop": (RC64("forge"), "scrap workshop shed: rusty corrugated metal roof on wooden posts, an anvil, hanging shields and tools, a big brass gear on the wall, crates"),
    "r2_dock": (RC64("dock_lake"), "short wooden pier of planks on posts with a rope railing and a lantern on a post, seen from top-down, planks running vertically"),
    "r2_fence": (RC48("dummies"), "straight section of low rope fence: three short wooden posts linked by a thick sagging rope, horizontal"),
    "r2_banner": (RC48("dummies", "portal"), "tall wooden pole with a hanging red cloth banner with a golden sun emblem, a small lantern at the top"),
    "r2_lantern_post": (RC48("campfire", "tent"), "wooden post with a glowing warm brass lantern hanging from a short arm, a strand of small colourful pennant flags"),
    "r2_crates": (RC48("dock_lake"), "two wooden crates and a small barrel stacked together, rope around them"),
    "r2_mushrooms": (RC48("farm", "lake"), "cluster of glowing pink and cyan cave mushrooms of different heights on a mossy rock"),
    "r2_stalagmite": (RC48("cliff", "lake"), "cluster of three pointed grey-violet stalagmites rising from the floor with small glowing teal crystals at the base"),
    "r2_rocks": (RC48("cliff"), "pile of rounded grey-violet cave boulders with moss patches"),
    "r2_pedestal": (RC48("portal"), "round low stone hero pedestal of grey-violet blocks with a red cloth runner and two small lit brass candles"),
    "r2_weapon_rack": (RC64("dummies", "forge"), "wooden weapon display rack with iron hooks, a small red banner with a golden sun emblem on top, empty pegs, standing on two legs"),
    # пикапы (лист 09: валюта 1b, зелья 2a, бомба 3) — мелко в центре холста 32
    "pickup_gold": (R32, "small pile of three gold coins with a brass rim, tiny, in the center"),
    "pickup_mana": (R32, "small glowing blue mana orb set in a brass riveted cup, tiny, in the center"),
    "pickup_heart": (R32, "small red mechanical heart with brass rivets and a stitched seam, tiny, in the center"),
    "pickup_potion": (R32, "small round red potion bottle with cork stopper and a stitched leather patch, tiny, in the center"),
    "pickup_potion_mana": (R32, "small round blue potion bottle with cork stopper and a stitched leather patch, glowing cyan liquid, tiny, in the center"),
    "pickup_potion_mixed": (R32, "small round potion bottle split half red and half blue liquid, cork stopper, brass band, tiny, in the center"),
    "pickup_bomb": (R32, "small round dark iron bomb with a brass band, an X stitched patch and a short lit fuse with a spark, in the center"),
}


def done(name):
    return os.path.exists(os.path.join(OUT, name, "_sheet.png"))


def submit(name):
    refs, desc = SPECS[name]
    body = {"style_images": [{"image": pl.b64img(im), "width": im.width, "height": im.height} for im in refs()], "description": desc, "style_description": STYLE,
            "no_background": True, "target_palette": {"colors": pl.ENDESGA32, "name": "Endesga 32"}}
    r = pl.req("POST", "/generate-with-style-v2", body, timeout=300)
    return r.get("background_job_id") or r.get("job_id")


def save(name, job):
    d = os.path.join(OUT, name); os.makedirs(d, exist_ok=True)
    lr = job.get("last_response") or job
    imgs = lr.get("quantized_images") or lr.get("images") or []
    ims = []
    for k, it in enumerate(imgs):
        b = it["base64"] if isinstance(it, dict) else it
        im = Image.open(io.BytesIO(base64.b64decode(b))).convert("RGBA"); ims.append(im)
        im.save(os.path.join(d, f"{name}_{k:02d}.png"))
    if not ims: print(name, "пусто:", list(lr)[:20]); return
    n = ims[0].width; cols = 8 if len(ims) >= 32 else 5 if len(ims) >= 25 else 4; S = max(1, 96 // n) + 1
    sheet = Image.new("RGBA", (cols * n * S, ((len(ims) + cols - 1) // cols) * n * S), (38, 43, 68, 255))
    for k, im in enumerate(ims):
        b = im.resize((n * S, n * S), Image.NEAREST); sheet.paste(b, ((k % cols) * n * S, (k // cols) * n * S), b)
    sheet.save(os.path.join(d, "_sheet.png"))
    json.dump({"usage": lr.get("billing_usage") or job.get("usage"), "count": len(ims)}, open(os.path.join(d, "job.json"), "w"))
    print(name, "вариантов", len(ims), flush=True)


def run(names):
    pending = {}
    todo = [n for n in names if not done(n)]
    while todo or pending:
        while todo:
            try:
                pending[todo[0]] = submit(todo[0]); print("отправлено", todo[0], flush=True); todo.pop(0)
            except SystemExit as e:
                if "429" in str(e): break
                print(todo[0], "ошибка", str(e)[:300], flush=True); todo.pop(0)
        for n, jid in list(pending.items()):
            j = pl.req("GET", f"/background-jobs/{jid}")
            if j.get("status") == "completed": save(n, j); del pending[n]
            elif j.get("status") in ("failed", "error", "cancelled"): print(n, "провал", str(j)[:300], flush=True); del pending[n]
        if todo or pending: time.sleep(20)
    print("ГОТОВО", flush=True)


if __name__ == "__main__":
    run(sys.argv[1:] or list(SPECS))
