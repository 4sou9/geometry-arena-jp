"""Helpers for building and checking the Japanese translation file.

The game substitutes placeholder tokens into upgrade and skill descriptions at runtime
(fac0pa, upType3Name, sLaserWidth, fkb, ...). Those are plain substring replacements, so a
translation that drops or alters a token silently loses the number it was meant to show.
Chinese text contains no Latin letters of its own, so any Latin run that appears in both the
English and the Chinese version of a slot is a token, and must survive into the Japanese.
"""

import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.abspath(__file__))
WORK = os.path.join(ROOT, "work.json")
PARTS = os.path.join(ROOT, "parts")
ASSETS = os.path.join(os.path.dirname(ROOT), "Installer", "assets")
MOD_DIR = os.environ.get("GEOMETRY_ARENA_DIR", "")

LATIN = re.compile(r"[A-Za-z][A-Za-z0-9]*")


def load_work():
    """The dump of the game's own strings. Not in the repository; produce it with dump.enabled."""
    if not os.path.exists(WORK):
        return []
    with open(WORK, encoding="utf-8") as f:
        return json.load(f)


def tokens(entry):
    """Latin runs shared by the English and Chinese text of one slot."""
    en = set(LATIN.findall(entry.get("en") or ""))
    cn = set(LATIN.findall(entry.get("cn") or ""))
    return en & cn


def load_parts():
    merged = {}
    for name in sorted(os.listdir(PARTS)):
        if not name.endswith(".json"):
            continue
        with open(os.path.join(PARTS, name), encoding="utf-8") as f:
            for key, value in json.load(f).items():
                merged[key] = value
    return merged


def check(verbose=True):
    work = {e["key"]: e for e in load_work()}
    parts = load_parts()
    if not work:
        if verbose:
            print(f"{len(parts)} translations loaded")
            print("work.json is absent, so placeholders were not checked. See README.")
        return parts, [], []
    unknown, missing_tokens = [], []
    for key, jp in parts.items():
        entry = work.get(key)
        if entry is None:
            unknown.append(key)
            continue
        for token in tokens(entry):
            if token not in jp:
                missing_tokens.append((key, token, jp))
    if verbose:
        print(f"translated {len(parts)} of {len(work)} slots")
        print(f"unknown keys: {len(unknown)}")
        for k in unknown[:20]:
            print("   ", k)
        print(f"dropped placeholders: {len(missing_tokens)}")
        for k, t, jp in missing_tokens[:20]:
            print(f"    {k}: lost '{t}' -> {jp[:60]}")
    return parts, unknown, missing_tokens


def build():
    """Writes the translation the installer embeds, and a copy into the game if one is configured."""
    parts, unknown, missing = check()
    rows = [{"key": k, "jp": v} for k, v in sorted(parts.items())]
    targets = [os.path.join(ASSETS, "japanese.json")]
    if MOD_DIR:
        targets.append(os.path.join(MOD_DIR, "JapaneseMod", "japanese.json"))
    for out in targets:
        os.makedirs(os.path.dirname(out), exist_ok=True)
        with open(out, "w", encoding="utf-8", newline="\n") as f:
            json.dump(rows, f, ensure_ascii=False, indent=1)
        print(f"wrote {len(rows)} entries to {out}")


def show(prefix, start=0, limit=200, with_cn=False):
    """Print untranslated slots under a key prefix, ready to translate."""
    done = load_parts()
    shown = 0
    for entry in load_work():
        key = entry["key"]
        if not key.startswith(prefix) or key in done:
            continue
        shown += 1
        if shown <= start:
            continue
        if shown > start + limit:
            break
        tok = sorted(tokens(entry))
        line = f'{key}\t{entry["en"]}'
        if with_cn:
            line += f'\t{entry["cn"]}'
        if tok:
            line += f'\t[tokens: {" ".join(tok)}]'
        print(line)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    command = sys.argv[1] if len(sys.argv) > 1 else "check"
    if command == "check":
        check()
    elif command == "build":
        build()
    elif command == "show":
        show(sys.argv[2],
             int(sys.argv[3]) if len(sys.argv) > 3 else 0,
             int(sys.argv[4]) if len(sys.argv) > 4 else 200,
             "--cn" in sys.argv)
