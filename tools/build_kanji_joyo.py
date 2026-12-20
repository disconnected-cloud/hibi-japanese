# Все 2136 кандзи дзёё: недостающие знаки дописываются в конец kanji*.json своего уровня (уже выученные не сдвигаются).
# Уровень — по старому JLPT из KANJIDIC2 (4 → N5, 3 → N4, 2 → N3 для 1–4 класса и частых, иначе N2, остальное → N1).
# Чтения и число черт — KANJIDIC2 (EDRDG, CC BY-SA 4.0); значения и примеры — вручную, tools/kanji_joyo/*.txt
# (знак|значение|слово[чтение]=перевод|…), каждая пара «слово + чтение» сверяется с JMdict.
# python -X utf8 tools/build_kanji_joyo.py <проект> <kanjidic2-all.json> <jmdict-eng.json> [--check]   (полный JMdict: в -rus нет статей без русского перевода)
import glob, json, os, sys, collections
proj, kdp, jmp = sys.argv[1:4]
CHECK = "--check" in sys.argv
D = lambda f: os.path.join(proj, "Data", f)
FILES = {"N5": "kanji.json", "N4": "kanji_n4.json", "N3": "kanji_n3.json", "N2": "kanji_n2.json", "N1": "kanji_n1.json"}
kd = {c["literal"]: c for c in json.load(open(kdp, encoding="utf8"))["characters"]}
data = {lv: json.load(open(D(f), encoding="utf8")) for lv, f in FILES.items()}
have = {k[0] for v in data.values() for k in v}

forms = collections.defaultdict(set)      # слово → чтения по JMdict
for e in json.load(open(jmp, encoding="utf8"))["words"]:
    kanas = {k["text"] for k in e["kana"]}
    for k in e["kanji"]: forms[k["text"]] |= kanas

def level(c):
    m = kd[c]["misc"]; j, g, fr = m.get("jlptLevel"), m.get("grade"), m.get("frequency") or 9999
    if j == 4: return "N5"
    if j == 3: return "N4"
    if j == 2: return "N3" if (g and g <= 4) or fr <= 700 else "N2"
    return "N1"

def readings(c, t):
    return [r["value"] for g in (kd[c].get("readingMeaning") or {}).get("groups", []) for r in g["readings"] if r["type"] == t]

errors, rows, seen = [], [], set()
for path in sorted(glob.glob(os.path.join(proj, "tools", "kanji_joyo", "*.txt"))):
    for n, line in enumerate(open(path, encoding="utf8"), 1):
        line = line.strip()
        if not line or line.startswith("#"): continue
        where = f"{os.path.basename(path)}:{n}"
        p = line.split("|")
        c, meaning, exs = p[0], p[1], []
        if c in seen: errors.append(f"{where} {c}: повтор"); continue
        seen.add(c)
        if c not in kd: errors.append(f"{where} {c}: нет в KANJIDIC2"); continue
        for x in p[2:]:
            try:
                w, rest = x.split("[", 1); kana, ru = rest.split("]=", 1)
            except ValueError:
                errors.append(f"{where} {c}: не разобрать «{x}»"); continue
            if c not in w: errors.append(f"{where} {c}: в слове {w} нет знака")
            elif kana not in forms.get(w, ()): errors.append(f"{where} {c}: {w}[{kana}] нет в JMdict (есть: {'、'.join(sorted(forms.get(w, ())))})")
            exs.append([w, kana, ru.strip()])
        if not meaning or not exs: errors.append(f"{where} {c}: нет значения или примеров")
        rows.append((c, meaning, exs))

joyo = [c for c, e in kd.items() if e["misc"].get("grade") in (1, 2, 3, 4, 5, 6, 8)]
missing = [c for c in joyo if c not in have and c not in seen]
print(f"описано {len(rows)}, ошибок {len(errors)}, не хватает описаний {len(missing)}")
for e in errors: print(" ", e)
if CHECK or errors: sys.exit(1 if errors else 0)
if missing: print("  без описания:", "".join(missing)); sys.exit(1)

added = collections.Counter()
for c, meaning, exs in rows:
    if c in have: continue
    on = "、".join(readings(c, "ja_on")[:3])
    kun = "、".join(r for r in readings(c, "ja_kun") if not r.startswith("-"))
    kun = "、".join(kun.split("、")[:3]) if kun else ""
    lv = level(c)
    data[lv].append([c, on, kun, meaning, kd[c]["misc"]["strokeCounts"][0], exs[:2]])
    added[lv] += 1
for lv, f in FILES.items():
    with open(D(f), "w", encoding="utf8") as out:
        out.write("[\n" + ",\n".join("  " + json.dumps(k, ensure_ascii=False) for k in data[lv]) + "\n]\n")   # как в исходных файлах: запись на строку
print("добавлено:", dict(added), "всего:", {lv: len(v) for lv, v in data.items()})
