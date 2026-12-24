"""Builds the two static font files the installer embeds.

Noto Sans JP is a variable font whose default instance is Thin, so a Regular and a Bold instance
are cut from it. Their vertical metrics are then forced to match the Source Han Sans
CN that the game embeds, because Unity derives line height from those numbers and any difference
would move every block of text.

The result is renamed, as the OFL asks of modified fonts.

The source font is downloaded from a fixed Google Fonts commit and checked against its SHA-256, so
every machine builds the same files.

    pip install -r requirements.txt
    python build_fonts.py [output directory]
"""

import hashlib
import io
import os
import sys
import urllib.request

SOURCE_URL = (
    "https://raw.githubusercontent.com/google/fonts/"
    "295d98a7a0c17c68f1341eaeea354e7960ea70d3/ofl/notosansjp/NotoSansJP%5Bwght%5D.ttf"
)
SOURCE_SHA256 = "c2f3b4d463500a2ddcd3849cded1fceeb9fd6d1c32e6cbecd568453ba50fc68f"
CACHE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "NotoSansJP-source.ttf")

# Read from the SourceHanSansCN faces the game ships with.
METRICS = {
    "hhea_ascent": 1160,
    "hhea_descent": -320,
    "hhea_line_gap": 0,
    "typo_ascender": 880,
    "typo_descender": -120,
    "typo_line_gap": 0,
    "win_ascent": 1160,
    "win_descent": 320,
}

FAMILY = "Noto Sans JP GA"
OUTPUTS = {"Regular": 400, "Bold": 700}


def source_font():
    """Returns the variable font's bytes, downloading it on the first run."""
    if os.path.exists(CACHE):
        with open(CACHE, "rb") as f:
            data = f.read()
        if hashlib.sha256(data).hexdigest() == SOURCE_SHA256:
            return data
    with urllib.request.urlopen(SOURCE_URL, timeout=60) as response:
        data = response.read()
    digest = hashlib.sha256(data).hexdigest()
    if digest != SOURCE_SHA256:
        sys.exit(f"ダウンロードしたフォントのハッシュが違います: {digest}")
    with open(CACHE, "wb") as f:
        f.write(data)
    return data


def build(source, weight, style):
    from fontTools import ttLib
    from fontTools.varLib import instancer

    font = ttLib.TTFont(io.BytesIO(source), recalcTimestamp=False)
    instancer.instantiateVariableFont(font, {"wght": weight}, inplace=True, updateFontNames=False)

    hhea = font["hhea"]
    hhea.ascent = METRICS["hhea_ascent"]
    hhea.descent = METRICS["hhea_descent"]
    hhea.lineGap = METRICS["hhea_line_gap"]

    os2 = font["OS/2"]
    os2.sTypoAscender = METRICS["typo_ascender"]
    os2.sTypoDescender = METRICS["typo_descender"]
    os2.sTypoLineGap = METRICS["typo_line_gap"]
    os2.usWinAscent = METRICS["win_ascent"]
    os2.usWinDescent = METRICS["win_descent"]
    os2.usWeightClass = weight

    full = FAMILY if style == "Regular" else FAMILY + " " + style
    postscript = full.replace(" ", "")
    name = font["name"]
    for platform, encoding, language in ((3, 1, 0x409), (1, 0, 0)):
        name.setName(FAMILY, 1, platform, encoding, language)
        name.setName(style, 2, platform, encoding, language)
        name.setName(full, 4, platform, encoding, language)
        name.setName(postscript, 6, platform, encoding, language)
    # Typographic family/subfamily would otherwise still advertise the original names.
    for record in [r for r in name.names if r.nameID in (16, 17)]:
        name.names.remove(record)

    buffer = io.BytesIO()
    font.save(buffer)
    font.close()
    return buffer.getvalue()


if __name__ == "__main__":
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
    os.makedirs(out_dir, exist_ok=True)
    source = source_font()
    for style, weight in OUTPUTS.items():
        data = build(source, weight, style)
        path = os.path.join(out_dir, f"NotoSansJP-GA-{style}.ttf")
        with open(path, "wb") as f:
            f.write(data)
        print(f"{path}: {len(data):,} bytes")
