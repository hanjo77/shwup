#!/usr/bin/env python3
"""Build the small fallback fonts of the game: Noto Sans JP / SC / KR for CJK and Oswald for Cyrillic.

Why: the game font (Anton) has no Cyrillic, Japanese, Chinese or Korean glyphs. On Quest, Android, iOS and
desktop Unity borrows them from the operating system, but a WebGL build cannot see the OS fonts, so these
texts show up as boxes or blanks. These fonts ship with the game instead. A full Noto CJK font is 10-17 MB,
so each one is cut down (subset) to the characters our texts actually use; Cyrillic keeps its whole basic block.

Run it again whenever StringTable.cs gets new Japanese, Chinese, Korean or Russian text:

    pip install fonttools
    python3 Tools/Fonts/build_fallback_fonts.py --source <folder with NotoSansJP[wght].ttf, NotoSansSC[wght].ttf,
                                                          NotoSansKR[wght].ttf, Oswald[wght].ttf>

The source fonts come from https://github.com/google/fonts/tree/main/ofl (notosansjp, notosanssc, notosanskr,
oswald), licensed under the SIL Open Font License 1.1. The EditMode test
LocalizationTests.ScriptCharacters_AreInTheFallbackFonts fails when a text uses a character that is missing here.

Output (Assets/HoverRacer/Resources/Fonts):
    HoverRacerCJK-JP.ttf, HoverRacerCJK-SC.ttf, HoverRacerCJK-KR.ttf  (static, weight 900 like Anton)
    HoverRacerCyrillic.ttf                                            (static, Oswald's heaviest weight 700)
and Tools/Fonts/fallback_characters.txt (one line per font, "<language code> <characters>", which the test checks).
"""
import argparse
import os
import re
import sys

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
STRING_TABLE = os.path.join(ROOT, "Assets/HoverRacer/Scripts/Localization/StringTable.cs")
OUT_DIR = os.path.join(ROOT, "Assets/HoverRacer/Resources/Fonts")
CHAR_LIST = os.path.join(ROOT, "Tools/Fonts/fallback_characters.txt")

# Column of each language in StringTable (enum order) -> font
FONTS = [
    # (language column, language code, native name, source file, output name, family name, weight)
    # Anton is a very heavy face: Noto Black (900) and Oswald Bold (700, its heaviest) match it best
    (5, "ja", "日本語", "NotoSansJP[wght].ttf", "HoverRacerCJK-JP", "HoverRacer CJK JP", 900),
    (6, "zh", "简体中文", "NotoSansSC[wght].ttf", "HoverRacerCJK-SC", "HoverRacer CJK SC", 900),
    (7, "ko", "한국어", "NotoSansKR[wght].ttf", "HoverRacerCJK-KR", "HoverRacer CJK KR", 900),
    (8, "ru", "Русский", "Oswald[wght].ttf", "HoverRacerCyrillic", "HoverRacer Cyrillic", 700),
]
# Cyrillic is small, so its font keeps the whole basic block (Ё..ё, U+0400-U+045F) plus what the texts use
CYRILLIC_BLOCK = {chr(c) for c in range(0x0400, 0x0460)}

ROW = re.compile(r'\["[^"]+"\]\s*=\s*new\[\]\s*\{(.*?)\}\s*,', re.S)
LITERAL = re.compile(r'"((?:[^"\\]|\\.)*)"')


def needs_fallback(ch):
    """Same rule as the EditMode test: Cyrillic (U+0400-U+052F) and everything from CJK Radicals (U+2E80) upwards,
    i.e. kana, hanzi/kanji, hangul, CJK punctuation and full-width forms. Latin comes from Anton."""
    return 0x0400 <= ord(ch) <= 0x052F or ord(ch) >= 0x2E80


def columns():
    """Text of every StringTable row, split by language column."""
    with open(STRING_TABLE, encoding="utf-8") as f:
        source = f.read()
    for row in ROW.finditer(source):
        yield [m.group(1) for m in LITERAL.finditer(row.group(1))]


def rename(font, family):
    """Give the subset its own name: it is a modified font, and a unique name never collides with an OS font."""
    postscript = family.replace(" ", "")
    for record in font["name"].names:
        if record.nameID in (1, 16, 21):
            record.string = family
        elif record.nameID in (2, 17, 22):
            record.string = "Regular"
        elif record.nameID in (4,):
            record.string = family
        elif record.nameID in (3, 6, 20):
            record.string = postscript
    font["OS/2"].usWeightClass = 400  # it is the only weight of this family


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--source", required=True, help="folder with the Noto Sans JP/SC/KR variable fonts")
    args = parser.parse_args()

    rows = list(columns())
    if not rows:
        sys.exit("No rows found in StringTable.cs - did its format change?")

    lines = []
    for column, code, native, source_name, out_name, family, weight in FONTS:
        chars = {c for row in rows if len(row) > column for c in row[column] if needs_fallback(c)}
        chars |= {c for c in native if needs_fallback(c)}
        if code == "ru":
            chars |= CYRILLIC_BLOCK
        lines.append(f"{code} {''.join(sorted(chars))}")

        font = TTFont(os.path.join(args.source, source_name))
        if "fvar" in font:
            font = instancer.instantiateVariableFont(font, {"wght": weight})
        missing = sorted(c for c in chars if ord(c) not in font.getBestCmap())
        if missing:
            print(f"warning: {source_name} lacks {''.join(missing)}")

        options = subset.Options()
        options.layout_features = ["*"]
        options.name_IDs = ["*"]
        options.notdef_outline = True
        options.hinting = False
        subsetter = subset.Subsetter(options)
        subsetter.populate(unicodes=[ord(c) for c in sorted(chars)])
        subsetter.subset(font)
        rename(font, family)

        path = os.path.join(OUT_DIR, out_name + ".ttf")
        font.save(path)
        print(f"{path}: {len(chars)} characters, {os.path.getsize(path) // 1024} KB")

    with open(CHAR_LIST, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print(f"{CHAR_LIST}: written")


if __name__ == "__main__":
    main()
