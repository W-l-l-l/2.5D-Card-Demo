# -*- coding: utf-8 -*-
"""Show the exact changed lines between the backups and the patched files."""
import difflib
import os

ROOT = r"D:\UNproject\2.5D Card Demo"
BAK = r"D:\UNproject\_wb_backup_20261014\fix_itemsave"

FILES = [
    r"Assets\Scripts\Manager\GameSaveManager.cs",
    r"Assets\Scripts\Deck\DeckRepository.cs",
    r"Assets\Scripts\Battle\Character_Battle\Character_Bag.cs",
    r"Assets\Scripts\Battle\Character_Battle\Character_Battle.cs",
    r"Assets\Scripts\Manager\GameManager.cs",
    r"Assets\Scripts\World\UI\UI_Panel_Deck.cs",
]


def dec(p):
    raw = open(p, "rb").read()
    if raw.startswith(b"\xef\xbb\xbf"):
        return raw[3:].decode("utf-8"), "utf-8-sig", True
    for enc in ("utf-8", "gb18030"):
        try:
            return raw.decode(enc), enc, False
        except UnicodeDecodeError:
            continue
    raise RuntimeError(p)


for rel in FILES:
    cur = os.path.join(ROOT, rel)
    old = os.path.join(BAK, os.path.basename(rel))
    if not os.path.exists(old):
        print("!! no backup for " + rel)
        continue
    tc, ec, bc = dec(cur)
    to, eo, bo = dec(old)
    print("=" * 78)
    print("%s\n  cur: %s bom=%s | bak: %s bom=%s" % (rel, ec, bc, eo, bo))
    if ec != eo or bc != bo:
        print("  !! ENCODING/BOM DRIFT")
    a = to.splitlines()
    b = tc.splitlines()
    diff = list(difflib.unified_diff(a, b, lineterm="", n=1))
    changed = [l for l in diff if l.startswith(("+", "-")) and not l.startswith(("+++", "---"))]
    print("  changed lines: %d  (added %d / removed %d)" % (
        len(changed),
        len([l for l in changed if l.startswith("+")]),
        len([l for l in changed if l.startswith("-")])))
    for l in diff[2:]:
        # decode-unfriendly text is fine here; print as-is
        print("  " + l[:150])
