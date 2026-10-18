# -*- coding: utf-8 -*-
"""Probe encoding / BOM / EOL of every file involved in the item-save patch."""
import os

ROOT = r"D:\UNproject\2.5D Card Demo"
FILES = [
    r"Assets\Scripts\Manager\GameSaveManager.cs",
    r"Assets\Scripts\Deck\DeckRepository.cs",
    r"Assets\Scripts\Deck\DeckSeedSO.cs",
    r"Assets\Scripts\Deck\CardLibrarySO.cs",
    r"Assets\Scripts\Battle\Character_Battle\Character_Bag.cs",
    r"Assets\Scripts\Battle\Character_Battle\Character_Battle.cs",
    r"Assets\Scripts\Manager\GameManager.cs",
    r"Assets\Scripts\World\UI\UI_Panel_Deck.cs",
    r"Assets\Scripts\Inventory\ItemSO.cs",
    r"Assets\Data\DeckSeed.asset",
    r"Assets\Data\DeckSeed.asset.meta",
    r"Assets\Data\CardLibrary.asset",
    r"Assets\Data\CardLibrary.asset.meta",
    r"Assets\Scripts\Deck\DeckSeedSO.cs.meta",
    r"Assets\Scripts\Deck\DeckRepository.cs.meta",
]
NEW = [
    r"Assets\Scripts\Inventory\ItemLibrarySO.cs",
    r"Assets\Scripts\Inventory\ItemSeedSO.cs",
    r"Assets\Scripts\Inventory\BagRepository.cs",
    r"Assets\Data\ItemLibrary.asset",
    r"Assets\Data\ItemSeed.asset",
]


def probe(raw):
    if raw.startswith(b"\xef\xbb\xbf"):
        return "utf-8-sig"
    for enc in ("utf-8", "gb18030"):
        try:
            raw.decode(enc)
            return enc
        except UnicodeDecodeError:
            continue
    return "unknown"


for rel in FILES:
    p = os.path.join(ROOT, rel)
    if not os.path.exists(p):
        print("%-58s MISSING" % rel)
        continue
    raw = open(p, "rb").read()
    enc = probe(raw)
    txt = raw.decode(enc)
    crlf = raw.count(b"\r\n")
    bare = raw.replace(b"\r\n", b"").count(b"\n")
    tail = "CRLF" if raw.endswith(b"\r\n") else ("LF" if raw.endswith(b"\n") else "NO-EOL")
    print("%-58s %-12s bom=%-5s crlf=%-5d bareLF=%-4d end=%-6s fffd=%d" % (
        rel, enc, raw.startswith(b"\xef\xbb\xbf"), crlf, bare, tail, txt.count("\ufffd")))

print("--- new targets ---")
for rel in NEW:
    p = os.path.join(ROOT, rel)
    print("%-58s %s" % (rel, "EXISTS" if os.path.exists(p) else "not exists"))
