"""Эффекты PixelLab /vfx (ArtSource/raw/pixellab/vfx_v1/<name>) → Assets/_Project/Art/Sprites/VFX/<name>.png.

Лист кадров (json Aseprite) → горизонтальная лента; кадр дополняется прозрачным полем до кратного 8 (по центру),
цвета — ближайшие из Endesga 32, альфа жёсткая (art bible). Нарезку, скорость и повтор подключает ArtWiring.WireFx
(читает тот же job.json). Запуск: python place_vfx.py [name ...]
"""
import json, os, sys
from PIL import Image
import pl

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "ArtSource", "raw", "pixellab", "vfx_v1")
DST = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites", "VFX")
PAL = [tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in pl.ENDESGA32]


def nearest(c, cache={}):
    if c not in cache:
        cache[c] = min(PAL, key=lambda p: (p[0] - c[0]) ** 2 * 3 + (p[1] - c[1]) ** 2 * 4 + (p[2] - c[2]) ** 2 * 2)
    return cache[c]


def ceil8(v): return (v + 7) // 8 * 8


def place(name):
    d = os.path.join(RAW, name)
    sheet = Image.open(os.path.join(d, name + ".png")).convert("RGBA")
    frames = json.load(open(os.path.join(d, name + ".json"), encoding="utf-8"))["frames"]
    if isinstance(frames, dict): frames = list(frames.values())
    w, h = frames[0]["sourceSize"]["w"], frames[0]["sourceSize"]["h"]
    W, H = ceil8(w), ceil8(h); ox, oy = (W - w) // 2, (H - h) // 2
    strip = Image.new("RGBA", (W * len(frames), H), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        r, s = f["frame"], f["spriteSourceSize"]
        part = sheet.crop((r["x"], r["y"], r["x"] + r["w"], r["y"] + r["h"]))
        strip.paste(part, (i * W + ox + s["x"], oy + s["y"]))
    px = strip.load()
    for y in range(strip.height):
        for x in range(strip.width):
            c = px[x, y]
            px[x, y] = (*nearest(c[:3]), 255) if c[3] >= 128 else (0, 0, 0, 0)
    os.makedirs(DST, exist_ok=True)
    strip.save(os.path.join(DST, name + ".png"))
    print(name, f"{len(frames)} кадров {w}x{h} → {W}x{H}")


if __name__ == "__main__":
    names = sys.argv[1:] or sorted(n for n in os.listdir(RAW) if os.path.exists(os.path.join(RAW, n, n + ".png")))
    for n in names: place(n)
