"""Сгенерировать Docs/design/configs.md и save-structure.md из схемы баланса, JSON и снимка сейва.

Запуск: python -I Tools/data/gen_design_docs.py  (после правки схемы, JSON или полей сейва).
Руками эти два файла не правят: они перезаписываются.
"""
import json
import os

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SCHEMA = os.path.join(ROOT, "Tools", "data", "balance_schema.json")
BALANCE = os.path.join(ROOT, "Assets", "_Project", "Data", "Balance")
SNAPSHOT = os.path.join(ROOT, "Assets", "Tests", "SaveSamples", "save_schema_snapshot.txt")
OUT = os.path.join(ROOT, "Docs", "design")


def type_str(d):
    t = d.get("type")
    if t == "enum":
        return "enum " + d.get("enum", "")
    if t == "ref":
        return "ссылка → " + d.get("to", "")
    if t == "list":
        it = d.get("items", {})
        return "список " + (type_str(it) if it.get("type") != "object" else "объектов")
    if t == "number":
        t = "число"
    rng = []
    if "min" in d:
        rng.append(f"≥{d['min']}")
    if "max" in d:
        rng.append(f"≤{d['max']}")
    flags = []
    if d.get("calibrate"):
        flags.append("калибровать: null")
    if d.get("optional"):
        flags.append("необязательно")
    if d.get("nullable"):
        flags.append("null = нет")
    return " ".join([t] + rng) + (f" ({', '.join(flags)})" if flags else "")


def configs():
    s = json.load(open(SCHEMA, encoding="utf-8"))
    lines = ["# Конфиги", "",
             "Сгенерировано `Tools/data/gen_design_docs.py` из `Tools/data/balance_schema.json` и `Assets/_Project/Data/Balance/*.json`. Руками не править.",
             "",
             "Путь данных: JSON баланса → импорт (меню **FotF/Данные/Импорт баланса**, авто при изменении JSON) → ScriptableObject → игра. "
             "Значения правит агент по словам владельца; **структуру** (новые поля и виды) — только после ревью владельца (AGENTS.md, правило 1).",
             "", "## Перечисления", ""]
    for name, vals in s["enums"].items():
        lines.append(f"- **{name}**: {', '.join(vals)}")
    for kind, k in s["kinds"].items():
        path = os.path.join(BALANCE, k["file"])
        items = json.load(open(path, encoding="utf-8"))["items"] if os.path.exists(path) else []
        lines += ["", f"## {kind} — `{k['file']}` → `{k['so']}`", "", "| Поле | Тип |", "|---|---|"]
        for f, d in k["fields"].items():
            lines.append(f"| {f} | {type_str(d)} |")
        ids = [it.get("id") for it in items]
        drafts = [it.get("id") for it in items if any(key.startswith("_note_draft") for key in it)]
        lines += ["", f"Записи ({len(ids)}): " + ", ".join(f"`{i}`" for i in ids)]
        if drafts:
            lines.append("Есть черновые числа (✏️, см. [[drafts-review]]): " + ", ".join(f"`{i}`" for i in drafts))
    return "\n".join(lines) + "\n"


def save_structure():
    rows = [l.strip() for l in open(SNAPSHOT, encoding="utf-8") if l.strip() and not l.startswith("#")]
    lines = ["# Структура сейва", "",
             "Сгенерировано `Tools/data/gen_design_docs.py` из `Assets/Tests/SaveSamples/save_schema_snapshot.txt` (его сверяет тест `SaveSchemaSnapshot`). Руками не править.",
             "",
             "**Правило 1:** структура меняется только после ревью владельца. Агент сначала показывает предлагаемые поля, после «да» — код, снимок и эта заметка. "
             "Добавление поля миграции не требует; переименование, удаление, смена типа — `saveVersion + 1` и миграция.",
             "", "Файлы лежат в `Application.persistentDataPath`. В сейве только состояние и id, без чисел баланса.", ""]
    current = None
    for r in rows:
        if "=" in r and "CurrentVersion" in r:
            t, v = r.split(".CurrentVersion=")
            lines += ["", f"## {t} (saveVersion {v})", "", "| Поле | Тип |", "|---|---|"]
            current = t
            continue
        t, rest = r.split(".", 1)
        if t != current:
            lines += ["", f"### {t}", "", "| Поле | Тип |", "|---|---|"]
            current = t
        name, typ = rest.split(":", 1)
        lines.append(f"| {name} | {typ} |")
    lines += ["", "## Сейв новой игры", "", "Все поля по умолчанию: 0 кристаллов, пустые списки; настройки — громкость 1, язык системы, game feel 1, тряска вкл."]
    return "\n".join(lines) + "\n"


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    open(os.path.join(OUT, "configs.md"), "w", encoding="utf-8").write(configs())
    open(os.path.join(OUT, "save-structure.md"), "w", encoding="utf-8").write(save_structure())
    print("OK: configs.md, save-structure.md")
