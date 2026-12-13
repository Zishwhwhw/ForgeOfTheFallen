"""Генерация персонажей (враги, боссы, NPC) в PixelLab: концепт → create-character-pro (стиль = скелет S2) → анимации вбок.

Запуск:  python gen_chars.py create <id> [<id> ...]   — персонажи (10–25 генераций каждый)
         python gen_chars.py animate <id> [...]        — анимации east (по 1–3 генерации)
         python gen_chars.py fetch <id> [...]          — скачать готовое в ArtSource/raw/pixellab/chars/<id>/
Состояние (id персонажей, задания) — ArtSource/jobs_chars_v2.json. Ключ — env PIXELLAB_KEY, в файлы не пишется.
"""
import json, os, sys, time, urllib.request
import pl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ART = os.path.join(ROOT, "ArtSource")
STATE = os.path.join(ART, "jobs_chars_v2.json")
OUT = os.path.join(ART, "raw", "pixellab", "chars")
SKELETON = "7ef9e34d-d041-4c7b-a198-7361f86e8b30"     # эталон стиля врагов (S2, 48 px)
STYLE = ("crisp pixel art, 1px dark outline in the object's own colour family, light from top-left, one shade and one highlight "
         "per material, chibi proportions. Scrap riveted together with brass staples, rust and dark steel, ember-orange glow. "
         "Same pixel style and scale as the reference skeleton. No blood, no text.")

# id → (концепт или None, описание, размер, шаблон тела, атака, смерть)
SPECS = {
    "skeleton_archer": ("e_archer.png", "chibi skeleton archer enemy, dented iron helmet with rivets, tattered red scarf, wooden recurve bow, glowing ember eyes", 48, "mannequin",
                        "draws the bow string back to the cheek and releases an arrow, bow recoils", "gets hit, staggers back and collapses into a pile of bones"),
    "skeleton_shieldbearer": ("e_shieldbearer.png", "chibi skeleton shieldbearer enemy, closed knight helmet, huge riveted iron tower shield with brass bands held in front, glowing ember eyes", 48, "mannequin",
                              "braces behind the tower shield, then shoves it forward hard", "gets hit, drops the tower shield and collapses into a pile of bones"),
    "rat": ("e_rat.png", "small scrap rat enemy, wears a riveted iron helmet and brass goggle, long pink tail, green glowing eyes, small", 48, "cat",
            "crouches and lunges forward biting", "flips over and goes still"),
    "bat": ("e_bat.png", "small mechanical bat enemy, leathery red-purple wings, brass goggles on its head, fanged open mouth", 48, "mannequin",
            "folds the wings and dives forward with fangs bared", "wings crumple, spins and falls to the ground"),
    "slime": ("e_slime.png", "green toxic slime blob enemy with a riveted leather patch stuck on top, two simple dark eyes, small droplets around", 48, "mannequin",
              "squashes down and springs forward with a splash", "wobbles, then melts into a flat puddle"),
    "cultist": ("e_cultist.png", "chibi skeleton cultist healer enemy, purple hooded robe with brass trim, staff topped with a glowing brass cross-gear, glowing eyes", 48, "mannequin",
                "raises the glowing staff and channels a healing beam forward", "robe collapses empty to the floor, staff falls"),
    "mimic": ("e_mimic.png", "mimic treasure chest enemy, riveted iron and wood chest with a brass gear emblem, the lid opens into a mouth with sharp teeth, small legs", 48, "mannequin",
              "lid snaps open wide and the chest lunges forward biting", "lid slams shut and the chest falls apart into planks"),
    "gargoyle": ("e_gargoyle.png", "stone gargoyle enemy, grey stone body with cracks, bat wings, horns, ember-orange glowing mouth, spits rocks", 48, "mannequin",
                 "rears back and spits a glowing rock forward", "cracks apart and crumbles into rubble"),
    "chimera_rat_bat": ("c_ratbat.png", "chimera enemy: scrap rat stitched to bat wings with brass staples, iron helmet, green glowing eyes", 48, "cat",
                        "flaps the wings and lunges forward biting", "wings tear off and it collapses"),
    "chimera_shield_gargoyle": ("c_shieldgarg.png", "chimera enemy: skeleton with stone gargoyle wings and horned helmet, riveted iron shield with brass cross", 64, "mannequin",
                                "raises the shield and spits a glowing rock forward", "wings crumble and the skeleton collapses"),
    "chimera_archer_cultist": ("c_archercult.png", "chimera enemy: hooded purple-robed skeleton archer with a glowing magic bow, brass trim, ember sparks", 48, "mannequin",
                               "draws the glowing bow and releases a magic arrow", "robe collapses empty to the floor, bow falls"),
    "captain_of_the_guard": ("e_captain.png", "chibi skeleton captain of the guard, plumed red crest helmet, brass pauldrons with gear emblem, tattered red tabard, long halberd", 64, "mannequin",
                             "swings the halberd in a wide heavy arc", "drops the halberd, kneels and collapses into bones"),
    "golem": ("b_golem.png", "giant scrap golem boss, castle walls and battlements riveted together into a hulking body, glowing ember heart core in the chest, red banner with brass cross on one shoulder, huge stone fists", 128, "mannequin",
              "raises both huge fists and slams them into the ground", "the heart core flickers out and the body crumbles into rubble"),
    "shield_minion": (None, "small skeleton minion with a big riveted iron round shield and a short spear, glowing ember eyes", 48, "mannequin",
                      "thrusts the short spear forward from behind the shield", "collapses into a pile of bones"),
    "merchant": ("n_merchant.png", "friendly hooded merchant, red hood and scarf, dark face with two glowing yellow eyes, leather apron, brass lantern", 48, "mannequin",
                 "waves a hand in greeting", "angrily raises fists"),
    "mage": (None, "chibi mage hero with a big head, deep blue hooded robe with brass rivets and stitched patches, small brass goggles on the hood, glowing cyan crystal amulet, leather belt with pouches, empty open hands, no weapon", 64, "mannequin",
             "casts a spell with one hand pushed forward", "falls to the knees and collapses"),
    # рыцарь v2 — владелец сгенерировал сам на сайте PixelLab 13.12 (Pro, 8 направлений, 64 px), здесь только анимации
    "knight": (None, "chibi knight hero, horned brass helmet with a T-shaped visor glowing ember-orange, dark blue-grey steel plate armor, short red cape, tall red tower shield with a golden cross", 64, "mannequin",
               "swings an arm forward", "falls to the knees and collapses"),
}
HEROES = {"mage": "quick dash forward, leaning in, robe flowing back", "knight": "quick dash forward behind the raised shield, cape flowing back"}

ANIMS = {   # имя → (режим, параметры)
    "idle": {"mode": "pixminimax", "template_action": "idle breathing"},
    "walk": {"mode": "v3", "template_action": "walking"},
}


def load():
    return json.load(open(STATE, encoding="utf-8")) if os.path.exists(STATE) else {}


def save(s):
    json.dump(s, open(STATE, "w", encoding="utf-8"), ensure_ascii=False, indent=1)


def create(ids):
    s = load()
    for i in ids:
        if i in s and s[i].get("character_id"):
            print(i, "уже есть", s[i]["character_id"]); continue
        concept, desc, size, tmpl, _, _ = SPECS[i]
        body = {"description": desc, "image_size": {"width": size, "height": size}, "view": "low top-down",
                "template_id": tmpl, "style_description": STYLE, "no_background": True,
                "target_palette": {"colors": pl.ENDESGA32, "name": "Endesga 32"}}
        if i != "mage":
            body["style_character_id"] = SKELETON
        else:                                        # герой: стиль — кадр Рыцаря X2
            knight = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites", "Heroes", "Knight", "hero_knight_idle_south.png")
            from PIL import Image
            im = Image.open(knight).convert("RGBA"); im = im.crop((0, 0, im.height, im.height))
            body["reference_image"] = pl.b64img(im)
        if concept:
            body["method"] = "create_from_concept"
            body["concept_image"] = pl.b64img(os.path.join(ART, "concept_crops", concept), 1024)
        r = pl.req("POST", "/create-character-pro", body, timeout=300)
        s[i] = {"character_id": r.get("character_id") or r.get("id"), "job": r.get("background_job_id"), "resp": {k: v for k, v in r.items() if k not in ("images",)}}
        print(i, "→", s[i]["character_id"], r.get("usage"))
        save(s)


def animate(ids, names=None):
    s = load()
    for i in ids:
        cid = s[i]["character_id"]
        _, desc, _, _, attack, death = SPECS[i]
        todo = {"idle": ANIMS["idle"], "walk": ANIMS["walk"],
                "attack": {"mode": "v3", "action_description": attack, "frame_count": 8},
                "death": {"mode": "v3", "action_description": death, "frame_count": 8}}
        if i == "merchant": todo = {"idle": ANIMS["idle"]}
        if i in HEROES: todo = {"idle": ANIMS["idle"], "run": {"mode": "v3", "template_action": "running"},
                                "dash": {"mode": "v3", "action_description": HEROES[i], "frame_count": 6}}
        anims = s[i].setdefault("anims", {})
        for name, p in todo.items():
            if names and name not in names: continue
            if name in anims: continue
            dirs = ["east", "south", "north"] if i in HEROES else ["east"]
            body = dict(character_id=cid, animation_name=name, directions=dirs, **p)
            if "template_action" not in p: body["keep_first_frame"] = False
            r = pl.req("POST", "/animate-character", body, timeout=300)
            anims[name] = {"jobs": r.get("background_job_ids") or r.get("background_job_id"), "usage": r.get("usage")}
            print(i, name, r.get("usage"))
            save(s)


def get(url, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    rq = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0 (art-pipeline)"})
    with urllib.request.urlopen(rq, timeout=120) as resp: open(path, "wb").write(resp.read())


def fetch(ids):
    s = load(); ok = True
    for i in ids:
        c = pl.req("GET", f"/characters/{s[i]['character_id']}")
        d = os.path.join(OUT, i)
        if c.get("status") != "completed":
            print(i, "статус", c.get("status")); ok = False; continue
        for k, u in (c.get("rotation_urls") or {}).items():
            if u: get(u, os.path.join(d, "rotations", k + ".png"))
        for a in c.get("animations") or []:
            for dd in a["directions"]:
                for n, u in enumerate(dd["frames"]):
                    get(u, os.path.join(d, "animations", a["display_name"], dd["direction"], f"{n:03d}.png"))
        json.dump(c, open(os.path.join(d, "character.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(i, "скачано: анимаций", len(c.get("animations") or []), [a["display_name"] for a in c.get("animations") or []])
    return ok


def ready(i, s):
    c = pl.req("GET", f"/characters/{s[i]['character_id']}")
    if c.get("status") != "completed": return False
    want = set(s[i].get("anims", {}))
    have = {a["display_name"] for a in c.get("animations") or [] if all(d["frames"] for d in a["directions"])}
    return want <= have


def wait(ids, limit=3600):
    """Ждать, пока персонажи и заказанные анимации готовы, затем скачать."""
    t = 0
    while t < limit:
        s = load()
        left = [i for i in ids if not ready(i, s)]
        if not left: return fetch(ids)
        print(f"{t}s ждём: {left}", flush=True)
        time.sleep(30); t += 30
    print("таймаут", left)


def status(i, s):
    return pl.req("GET", f"/characters/{s[i]['character_id']}").get("status")


def run(ids, limit=4 * 3600):
    """Очередь под лимит PixelLab (8 задач одновременно): создать → анимировать → скачать. 429 — ждать и повторить."""
    t = 0
    while t < limit:
        s = load(); busy = False
        for i in ids:
            if busy: break
            try:
                if not (i in s and s[i].get("character_id")):
                    create([i]); s = load(); continue
                if status(i, s) == "completed":
                    animate([i]); s = load()
            except SystemExit as e:
                if "429" in str(e): busy = True
                else: print(i, "ошибка:", str(e)[:300], flush=True)
        s = load()
        pending = [i for i in ids if not (i in s and s[i].get("character_id")) or not s[i].get("anims") or not ready(i, s)]
        if not pending:
            fetch(ids); print("ГОТОВО", flush=True); return
        print(f"{t}s в работе: {pending}", flush=True)
        time.sleep(45); t += 45
    print("таймаут")


if __name__ == "__main__":
    cmd, ids = sys.argv[1], sys.argv[2:]
    if ids == ["all"]: ids = list(SPECS)
    {"create": create, "animate": animate, "fetch": fetch, "wait": wait, "run": run}[cmd](ids)
