"""Кадры PixelLab (ArtSource/raw/pixellab/chars/<id>/animations/<clip>/<dir>/NNN.png) → ленты для Unity.

Враги:  Assets/_Project/Art/Sprites/Enemies/<Folder>/enemy_<id>_<clip>_side.png  (windup = первые кадры атаки)
Боссы:  Assets/_Project/Art/Sprites/Bosses/<Folder>/boss_<id>_<clip>_side.png
NPC:    Assets/_Project/Art/Sprites/NPC/<Folder>/npc_<id>_<clip>_side.png
Маг:    Assets/_Project/Art/Sprites/Heroes/Mage/hero_mage_<clip>_<east|north|south>.png (холст 68 → 64, как у Рыцаря)
Кадры ленты одного размера (квадрат), альфа жёсткая. Нарезку и наборы анимаций делает Unity: FotF → Арт → Подключить арт.
Запуск: python pack_chars.py [id ...]   (без аргументов — все скачанные)
"""
import glob, os, sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "ArtSource", "raw", "pixellab", "chars")
SPR = os.path.join(ROOT, "Assets", "_Project", "Art", "Sprites")

BOSSES = {"golem", "shield_minion"}
NPC = {"merchant"}
WINDUP = 3      # сколько первых кадров атаки — замах


def folder(i):
    return "".join(p.capitalize() for p in i.split("_"))


def hard(im):
    im = im.convert("RGBA"); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= 128 else (0, 0, 0, 0)
    return im


def frames(i, clip, d):
    fs = sorted(glob.glob(os.path.join(RAW, i, "animations", clip, d, "*.png")))
    return [hard(Image.open(f)) for f in fs]


def strip(ims, size, out):
    os.makedirs(os.path.dirname(out), exist_ok=True)
    s = Image.new("RGBA", (size * len(ims), size), (0, 0, 0, 0))
    for k, im in enumerate(ims):
        # кадр по центру холста (PixelLab центрирует персонажа и в увеличенном холсте анимации); опора — ноги, её ищет Unity
        s.paste(im, (k * size + (size - im.width) // 2, (size - im.height) // 2), im)
    s.save(out)
    print("  ", os.path.relpath(out, ROOT), len(ims), "кадр.", f"{size}px")


def crop_to(im, size):
    if im.width == size and im.height == size: return im
    l = (im.width - size) // 2; t = (im.height - size) // 2
    return im.crop((l, t, l + size, t + size)) if im.width > size else im


def pack(i):
    base = os.path.join(RAW, i, "animations")
    if not os.path.isdir(base): print(i, "нет анимаций"); return
    clips = sorted(os.listdir(base))
    print(i, clips)
    if i == "mage":
        for clip in clips:
            for d in ("east", "north", "south"):
                ims = [crop_to(im, 64) for im in frames(i, clip, d)]
                if ims: strip(ims, max(max(im.width, im.height) for im in ims), os.path.join(SPR, "Heroes", "Mage", f"hero_mage_{clip}_{d}.png"))
        return
    kind, prefix = ("Bosses", "boss") if i in BOSSES else ("NPC", "npc") if i in NPC else ("Enemies", "enemy")
    out = os.path.join(SPR, kind, folder(i))
    allims = {c: frames(i, c, "east") for c in clips}
    size = max(max(max(im.width, im.height) for im in v) for v in allims.values() if v)
    for clip, ims in allims.items():
        if not ims: continue
        if clip == "attack" and len(ims) > WINDUP + 2:
            strip(ims[:WINDUP], size, os.path.join(out, f"{prefix}_{i}_windup_side.png"))
            ims = ims[WINDUP:]
        strip(ims, size, os.path.join(out, f"{prefix}_{i}_{clip}_side.png"))


if __name__ == "__main__":
    ids = sys.argv[1:] or sorted(os.listdir(RAW))
    for i in ids: pack(i)
