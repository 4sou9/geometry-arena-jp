"""Builds the two static font files the installer embeds.

Windows ships Noto Sans JP as a variable font whose default instance is Thin, so a Regular and a
Bold instance are cut from it. Their vertical metrics are then forced to match the Source Han Sans
CN that the game embeds, because Unity derives line height from those numbers and any difference
would move every block of text.

The result is renamed, as the OFL asks of modified fonts.

    python build_fonts.py [output directory]
"""

import io
import os
import sys

VARIABLE_FONT = r"C:\Windows\Fonts\NotoSansJP-VF.ttf"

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


def build(weight, style):
    from fontTools import ttLib
    from fontTools.varLib import instancer

    font = ttLib.TTFont(VARIABLE_FONT)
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
    if not os.path.exists(VARIABLE_FONT):
        sys.exit(
            f"{VARIABLE_FONT} が見つかりません。\n"
            "Windowsの「設定 → 時刻と言語 → 言語と地域 → 日本語 → 言語のオプション」から\n"
            "「追加のフォント」を入れるか、Google Fonts の Noto Sans JP を同じ名前で置いてください。"
        )

    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
    os.makedirs(out_dir, exist_ok=True)
    for style, weight in OUTPUTS.items():
        data = build(weight, style)
        path = os.path.join(out_dir, f"NotoSansJP-GA-{style}.ttf")
        with open(path, "wb") as f:
            f.write(data)
        print(f"{path}: {len(data):,} bytes")
