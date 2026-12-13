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


ENDESGA32 = [tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in (
    "be4a2f d77643 ead4aa e4a672 b86f50 733e39 3e2731 a22633 e43b44 f77622 feae34 fee761 63c74d 3e8948 265c42 193c3e "
    "124e89 0099db 2ce8f5 ffffff c0cbdc 8b9bb4 5a6988 3a4466 262b44 181425 ff0044 68386c b55088 f6757a e8b796 c28569").split()]


def endesga(im):
    """Art bible §3: только палитра Endesga 32 (ближайший цвет, взвешенный RGB), альфа жёсткая."""
    import numpy as np
    a = np.asarray(im.convert("RGBA")).astype(np.int32)
    pal = np.array(ENDESGA32, dtype=np.int32)
    rgb = a[..., :3].reshape(-1, 1, 3)
    w = np.array([3, 4, 2], dtype=np.int32)
    idx = (((rgb - pal[None]) ** 2) * w).sum(-1).argmin(-1)
    out = pal[idx].reshape(a.shape[0], a.shape[1], 3)
    alpha = np.where(a[..., 3] >= 128, 255, 0)
    return Image.fromarray(np.dstack([out, alpha]).astype(np.uint8), "RGBA")


def strip(ims, size, out):
    size = (size + 7) // 8 * 8          # канвас кратен 8 (art bible §2)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    s = Image.new("RGBA", (size * len(ims), size), (0, 0, 0, 0))
    for k, im in enumerate(ims):
        # кадр по центру холста (PixelLab центрирует персонажа и в увеличенном холсте анимации); опора — ноги, её ищет Unity
        s.paste(im, (k * size + (size - im.width) // 2, (size - im.height) // 2), im)
    s.save(out)
    s = endesga(s)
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
    if i in ("mage", "knight"):
        for clip in clips:
            for d in ("east", "north", "south"):
                ims = [crop_to(im, 64) for im in frames(i, clip, d)]
                if ims: strip(ims, max(max(im.width, im.height) for im in ims), os.path.join(SPR, "Heroes", i.capitalize(), f"hero_{i}_{clip}_{d}.png"))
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
