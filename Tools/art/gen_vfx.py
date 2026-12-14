"""Боевые эффекты: PixelLab /vfx (художник эффектов, lite) → лист кадров + json.

Запуск: python gen_vfx.py [name ...]   (без аргументов — все из SPECS, что ещё не сгенерированы)
Сырьё: ArtSource/raw/pixellab/vfx_v1/<name>/<name>.png|.json|.gif. Перенос в Assets — place_vfx.py
(квантование в Endesga 32, жёсткая альфа, кадр кратен 8 — art bible).
"""
import json, os, sys, time, urllib.request
import pl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "ArtSource", "raw", "pixellab", "vfx_v1")

PAL = ("Strict pixel art for a top-down 2D roguelike (32 px tiles, hero is 48 px tall), crisp pixels, no anti-aliasing, no blur, "
       "hard-edged alpha, 1px dark outline (#181425) on smoke and solid shapes. Use only these colours: "
       "#ffffff #fee761 #feae34 #f77622 #be4a2f #a22633 #3e2731 #181425 #c0cbdc #8b9bb4 #5a6988 #3a4466 "
       "#2ce8f5 #0099db #124e89 #63c74d #3e8948 #b55088 #68386c #ead4aa. Transparent background. ")

SPECS = {
    "fx_explosion": "Bomb explosion seen from top-down, about 64x64 px, 9 frames, 16 fps, plays once. Frame 1 a white flash, then a round "
                    "yellow-orange fireball that swells with a dark red rim, a ring of bright sparks flying outward, then it breaks into "
                    "grey-brown smoke puffs that drift up and fade. Chunky, punchy, readable.",
    "fx_hit_spark": "Small hit impact spark when a weapon hits an enemy, about 24x24 px, 4 frames, 20 fps, plays once: a white-yellow "
                    "star burst with 5 short sharp lines shooting outward, turning orange and vanishing.",
    "fx_wall_hit": "Small impact on a stone wall, about 24x24 px, 4 frames, 20 fps, plays once: a few grey stone chips and a tiny "
                   "dust puff flying back, with one yellow spark.",
    "fx_muzzle_flash": "Muzzle flash of a nail gun firing to the right, about 24x16 px, 3 frames, 24 fps, plays once: a short "
                       "white-yellow cone of fire pointing right with two side sparks, then a tiny grey smoke wisp.",
    "fx_death_puff": "Enemy death poof seen from top-down, about 40x40 px, 7 frames, 14 fps, plays once: a ring of grey-violet "
                     "smoke balls bursts out and fades, with a few small white sparkles and dust specks.",
    "fx_fire_bolt": "Fire magic projectile flying to the right, about 24x16 px, 4 frames, 12 fps, looping: a bright yellow-white "
                    "fireball head with a flickering orange and red flame tail behind it to the left.",
    "fx_frost_shard": "Ice magic projectile flying to the right, about 24x16 px, 4 frames, 12 fps, looping: a sharp pale cyan ice "
                      "shard pointing right with white glints and a short trail of tiny blue snow sparkles behind it.",
    "fx_spark_bolt": "Lightning magic projectile flying to the right, about 24x16 px, 4 frames, 16 fps, looping: a jagged white-cyan "
                     "electric spark ball with tiny crackling lightning arcs flickering around it.",
    "fx_storm_orb": "Storm magic orb projectile, about 24x24 px, 6 frames, 12 fps, looping: a violet and cyan swirling energy "
                    "sphere with a bright white core and small lightning sparks orbiting it.",
    "fx_arrow": "Wooden arrow flying to the right, about 24x8 px, 2 frames, 12 fps, looping: brown shaft, grey iron tip pointing "
                "right, white-red fletching, two faint white speed lines behind.",
    "fx_pellet": "Shotgun pellet flying to the right, about 12x8 px, 2 frames, 16 fps, looping: a tiny hot glowing orange-yellow "
                 "metal ball with a short spark streak behind it.",
    "fx_fire_hit": "Fire impact when a fireball hits, about 32x32 px, 5 frames, 16 fps, plays once: a small burst of orange and "
                   "yellow flames that flares up and collapses into embers and a wisp of smoke.",
    "fx_frost_hit": "Frost impact when an ice shard hits, about 32x32 px, 5 frames, 16 fps, plays once: pale cyan ice crystals "
                    "burst outward in a star, then shatter into tiny white flakes.",
    "fx_shock_hit": "Electric impact, about 32x32 px, 5 frames, 20 fps, plays once: white-cyan lightning arcs crackle outward in "
                    "a burst, a bright flash in the middle, then fade.",
    "fx_pickup_sparkle": "Pickup sparkle on gold and items, about 24x24 px, 6 frames, 10 fps, looping: three small four-pointed "
                         "yellow and white stars twinkle and pop in turn.",
    "fx_heal": "Healing effect on the hero, about 32x40 px, 8 frames, 12 fps, plays once: small green plus signs and green "
               "sparkles rise up from the bottom and fade near the top.",
    "fx_dash_dust": "Dust puff left behind when the hero dashes, seen from top-down, about 32x16 px, 5 frames, 16 fps, plays once: "
                    "a low cloud of beige-brown dust balls spreads sideways and fades.",
    "fx_enemy_bolt": "Dark magic projectile of an enemy cultist flying to the right, about 16x16 px, 4 frames, 12 fps, looping: "
                     "a magenta-violet glowing orb with a dark purple core and a short wavy trail.",
}


def done(name):
    return os.path.exists(os.path.join(OUT, name, name + ".png"))


def submit(name):
    r = pl.req("POST", "/vfx", {"description": PAL + SPECS[name], "artist": "lite", "name": name}, timeout=300)
    return r.get("background_job_id") or r.get("job_id")


def save(name, job):
    d = os.path.join(OUT, name); os.makedirs(d, exist_ok=True)
    lr = job.get("last_response") or job
    files = lr.get("files") or {}
    items = files.items() if isinstance(files, dict) else [(f.get("name") or f.get("filename"), f.get("url")) for f in files]
    got = []
    for fname, url in items:
        if isinstance(url, dict): url = url.get("url")
        if not url or not fname or fname.endswith(".zip"): continue
        ext = os.path.splitext(fname)[1]
        if fname.endswith("-normals.png"): continue
        with urllib.request.urlopen(url, timeout=120) as r: open(os.path.join(d, name + ext), "wb").write(r.read())
        got.append(ext)
    meta = {k: lr.get(k) for k in ("effect_id", "edit_url", "message", "canvas", "frames", "fps", "loop", "anchor")}
    json.dump(meta, open(os.path.join(d, "job.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(name, "файлы", got, "кадров", lr.get("frames"), "холст", lr.get("canvas"), flush=True)


def run(names):
    pending = {}
    todo = [n for n in names if not done(n)]
    while todo or pending:
        while todo and len(pending) < 8:
            try:
                pending[todo[0]] = submit(todo[0]); print("отправлено", todo[0], flush=True); todo.pop(0)
            except SystemExit as e:
                if "429" in str(e): break
                print(todo[0], "ошибка", str(e)[:400], flush=True); todo.pop(0)
        for n, jid in list(pending.items()):
            j = pl.req("GET", f"/background-jobs/{jid}")
            if j.get("status") == "completed":
                try: save(n, j)
                except Exception as e: print(n, "сохранение не удалось", e, json.dumps(j)[:600], flush=True)
                del pending[n]
            elif j.get("status") in ("failed", "error", "cancelled"): print(n, "провал", str(j)[:400], flush=True); del pending[n]
        if todo or pending: time.sleep(10)
    print("ГОТОВО", flush=True)


if __name__ == "__main__":
    run(sys.argv[1:] or list(SPECS))
