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


def lobby(name, size):
    """Вырезка концепта лобби (ArtSource/concepts/refuge_ring/crops/lobby_*.png, владелец 14.12) → вписать в квадрат size."""
    im = Image.open(os.path.join(ROOT, "ArtSource", "concepts", "refuge_ring", "crops", f"lobby_{name}.png")).convert("RGBA")
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0)); im.thumbnail((size, size), Image.LANCZOS)
    c.paste(im, ((size - im.width) // 2, (size - im.height) // 2)); return c


RL64 = lambda *names: (lambda: [lobby(n, 64) for n in names] + [ref("Refuge/r2_tent.png", 64)])
RL48 = lambda *names: (lambda: [lobby(n, 48) for n in names] + [ref("Refuge/r2_crates.png", 48)])
RL32 = lambda *names: (lambda: [lobby(n, 32) for n in names] + [ref("Refuge/r2_mushrooms.png", 32)])

RF32 = lambda: [ref("Refuge/l3_stump.png", 32), ref("Refuge/r2_mushrooms.png", 32)]
RF48 = lambda: [ref("Refuge/l3_barrels.png", 48), ref("Refuge/r2_rocks.png", 48)]
RF64 = lambda: [ref("Refuge/l3_rug.png", 64), ref("Refuge/r2_rocks.png", 64)]

# подземелье замка (рассыпатель decor_dungeon): стиль — синий камень пола/стен, бочка и укрытие срезов
DG32 = lambda: [ref("Props/prop_barrel.png", 32), ref("Env/env_castle_wall.png", 32)]
DG48 = lambda: [ref("Props/prop_cover.png", 48), ref("Props/prop_barrel.png", 48)]
DG64 = lambda: [ref("Props/prop_cover.png", 64), ref("Props/prop_door_locked.png", 64)]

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
    # убежище v3 «Кольцо» — остров лобби по концепту lobby.webp (владелец 14.12: максимализм, всё забито)
    "l3_campfire": (RL64("campfire"), "big camp bonfire: logs burning with tall warm orange flames in a ring of grey stones, a wooden tripod over it with a hanging black iron cauldron of bubbling orange stew"),
    "l3_tent": (RL64("tent_r"), "survivors' tent: cream canvas tent with two square colourful patches, open front flap showing a rolled bedroll inside, a small wooden chest beside it"),
    "l3_tent_b": (RL64("tent_l", "tent_r"), "small lean-to tent of patched cream canvas over wooden poles, a hanging lantern on the front pole, a green bedroll inside"),
    "l3_jukebox": (RL64("jukebox"), "music automaton built from scrap: riveted brass and iron box on small wheels with a big brass gramophone horn on top, glowing orange tubes, gears and a round speaker grille"),
    "l3_sofa": (RL64("sofa"), "old worn three-seat sofa in faded brown fabric covered with colourful square patches and two cushions, seen from top-down 3/4"),
    "l3_crate_table": (RL48("sofa"), "small low table made of a wooden crate with two tin mugs and a teapot on top"),
    "l3_rug": (RL64("sofa"), "flat rectangular woven rug in faded red and blue with a fringe, lying on the floor, top-down"),
    "l3_notice_board": (RL64("board"), "wooden notice board on two posts with a carved top, covered with pinned yellowed quest papers, a small map and wanted posters"),
    "l3_altar": (RL64("altar"), "mystic stone altar: square grey stone block with a glowing violet rune circle on top, two short stone pillars beside it with floating pink and cyan glowing runes, open books on the floor"),
    "l3_log_bench": (RL48("campfire", "log_bench"), "long wooden log bench: a sawn log lying on its side with a blue cushion on top"),
    "l3_stump": (RL32("stump"), "short sawn tree stump used as a seat, rings visible on top"),
    "l3_firewood": (RL48("firewood"), "neat stack of chopped firewood logs, an axe stuck in the top log"),
    "l3_laundry": (RL64("laundry", "tent_l"), "laundry line: two wooden poles with a rope between them, hanging shirts, trousers and socks in faded colours"),
    "l3_crates_sacks": (RL48("crates"), "pile of supplies: two wooden crates, a burlap grain sack and a blue folded blanket on top"),
    "l3_barrels": (RL48("barrels", "toolbox"), "two wooden barrels with iron bands standing side by side"),
    "l3_toolbox": (RL32("toolbox"), "small red metal toolbox with a handle, a wrench lying beside it"),
    "l3_backpack": (RL32("crates"), "brown leather traveller's backpack with a rolled blanket strapped on top"),
    "l3_books": (RL32("altar"), "small stack of old leather books with a lit candle on top"),
    "l3_bedroll": (RL48("tent_r"), "unrolled green bedroll with a small pillow lying flat on the ground, top-down"),
    "l3_pennants": (RL64("tent_r"), "string of small colourful triangular pennant flags hanging between two thin wooden poles, horizontal"),
    "l3_bridge": (RL64("bridge"), "horizontal rope bridge segment: wooden planks running across with thick ropes along both sides, seen from top-down, spans the full width"),
    "l3_stairs": (RL64("stairs"), "wide wooden staircase going up and away from the viewer, planks with rope railings and a lantern post on one side, seen from top-down 3/4"),
    "l3_crystals": (RL48("bridge", "laundry"), "cluster of glowing cyan cave crystals growing out of a dark violet rock"),
    "l3_cushion": (RL32("campfire"), "single square cushion with a stitched patch lying on the ground"),
    "l3_pot_stand": (RL32("campfire"), "small wooden barrel with a ladle and a wooden bowl on top"),
    # мелкий декор для рассыпателя (заполнение пола, берега, воды) — без земли под предметом
    "d_grass": (RF32, "small tuft of dark green cave grass blades, a few blades, no ground under it, tiny"),
    "d_grass_b": (RF32, "small tuft of yellow-green dry grass with two tiny white flowers, no ground under it, tiny"),
    "d_pebbles": (RF32, "three small grey-violet pebbles lying flat on the ground, top-down, tiny, no ground"),
    "d_reeds": (RF48, "clump of tall green reeds and two brown cattails growing up, seen from low top-down, no ground, no water"),
    "d_lily": (RF32, "two round green lily pads with one small pink flower floating flat, seen from top-down, no water around"),
    "d_water_rock": (RF48, "dark grey-violet boulder sticking out of water with moss on top and two small glowing teal crystals, no water drawn"),
    "d_flagstones": (RF64, "flat patch of irregular grey flagstone paving slabs with dark gaps between them, lying flat on the floor, seen from top-down, roughly round patch"),
    "d_crack": (RF32, "thin dark crack in a dirt floor with two small stones, flat, top-down, tiny"),
    "d_flowers": (RF32, "small cluster of glowing blue and pink cave flowers on short stems, no ground, tiny"),
    "d_bones": (RF32, "small pile of old bones and a cracked skull lying flat on the floor, top-down, tiny"),
    "d_bucket": (RF32, "small wooden bucket with iron band and water inside, tiny"),
    "d_sack": (RF32, "single burlap grain sack tied with rope, slumped, tiny"),
    "d_lantern_floor": (RF32, "small brass lantern standing on the floor with a warm orange flame inside, tiny"),
    "d_shore_rocks": (RF48, "row of small rounded grey stones and pebbles along a shoreline, seen from top-down, no water, no grass"),
    # подземелье замка: убранство комнат (рассыпатель decor_dungeon) и решётки дверей
    "dg_brazier": (DG48, "iron brazier on three legs with burning orange fire and embers, dungeon, standing on the floor"),
    "dg_torch_stand": (DG48, "tall iron torch stand with a burning torch and orange flame on top, dungeon, standing on the floor"),
    "dg_rubble": (DG48, "pile of broken blue-grey stone blocks and rubble with dust, fallen from a castle wall"),
    "dg_pillar_broken": (DG64, "broken blue-grey stone column stump with cracks and moss, the top snapped off, debris at the base"),
    "dg_crates": (DG48, "two stacked old wooden crates with iron corner bands, one with a cracked lid, dungeon storage"),
    "dg_pots": (DG32, "three clay pots and an amphora standing together, one cracked, dungeon"),
    "dg_candles": (DG32, "cluster of melted white candles of different heights with small flames and wax drips on the floor"),
    "dg_statue": (DG64, "small stone gargoyle statue crouching on a square pedestal, weathered blue-grey stone, cracks"),
    "dg_banner": (DG64, "tattered dark red cloth banner hanging from an iron pole stand with a crossbar, torn bottom edge, no emblem"),
    "dg_weapon_rack": (DG48, "wooden weapon rack with two rusty spears and an old shield leaning, dungeon"),
    "dg_chains": (DG48, "heavy rusty iron chains and shackles lying in a heap on the floor"),
    "dg_puddle": (DG48, "flat dark water puddle on the floor reflecting a little blue light, irregular shape, seen from top-down, no floor around it"),
    "dg_moss": (DG32, "flat patch of green moss with tiny white mushrooms growing between floor cracks, seen from top-down, no floor around it"),
    "dg_cracks": (DG48, "thin dark cracks spreading on a stone floor, only the black crack lines and a few small chips, seen from top-down, no floor around it"),
    "dg_cobweb": (DG32, "white dusty cobweb stretched in a corner, triangular, top-down, no wall around it"),
    "dg_grate": (DG32, "square rusty iron floor drain grate, flat, seen from top-down"),
    "dg_skull_pile": (DG32, "small pile of skulls and bones with a melted candle on top, dungeon"),
    "dg_bars": (DG64, "iron portcullis gate of thick vertical bars with horizontal crossbars and spiked bottom ends, wide, front view, no wall around it"),
    "dg_bars_side": (DG32, "narrow iron portcullis seen from the side: one thick vertical iron beam with rivets and a spiked bottom, tall and thin, no wall"),
    # ориентир «разрушенный тронный зал» (GDD §8, решение 13.12) и лавка торговца
    "dg_throne": (DG64, "ruined stone throne with a cracked tall back, torn red velvet cushion, gold trim, rubble at its base, castle throne hall"),
    "dg_merchant_table": (DG64, "long wooden merchant table with a green cloth, small scales, a coin purse and potion bottles on top, front view"),
    "dg_display_stand": (DG32, "small wooden display pedestal with a red cloth on top, empty, for an item for sale"),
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
