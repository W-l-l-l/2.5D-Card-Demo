# -*- coding: utf-8 -*-
"""Last gate: line-by-line diff of backup vs current, per file."""
import os

ROOT = r"D:\UNproject\2.5D Card Demo"
BACKUP = r"D:\UNproject\_wb_backup_20261015\fix_tooltip"
FILES = [
    (r"Assets\Scripts\Battle\Tooltip\Tooltip.cs", "Tooltip.cs"),
    (r"Assets\Scripts\Inventory\Item.cs", "Item.cs"),
]


def lines(p):
    raw = open(p, "rb").read()
    bom = raw[:3] == b"\xef\xbb\xbf"
    enc = "utf-8-sig" if bom else ("utf-8" if _ok(raw, "utf-8") else "gb18030")
    return raw.decode(enc).replace("\r\n", "\n").split("\n"), enc, bom, len(raw)


def _ok(raw, enc):
    try:
        raw.decode(enc)
        return True
    except UnicodeDecodeError:
        return False


for rel, name in FILES:
    a, ea, ba, la = lines(os.path.join(BACKUP, name))
    b, eb, bb, lb = lines(os.path.join(ROOT, rel))
    enc = "PASS" if ea == eb else "FAIL(%s -> %s)" % (ea, eb)
    bom = "PASS" if ba == bb else "FAIL(%s -> %s)" % (ba, bb)
    print("=" * 78)
    print("%s  enc=%s  bom=%s  bytes %d -> %d  lines %d -> %d" % (name, enc, bom, la, lb, len(a), len(b)))

    # diff by LCS-free approach: report removed lines and added lines index-wise
    import difflib
    sm = difflib.SequenceMatcher(None, a, b, autojunk=False)
    removed, added = [], []
    for tag, i1, i2, j1, j2 in sm.get_opcodes():
        if tag == "delete":
            removed += [(-(i + 1), a[i]) for i in range(i1, i2)]
        elif tag == "insert":
            added += [+(j + 1) for j in range(j1, j2)]
        elif tag == "replace":
            removed += [(-(i + 1), a[i]) for i in range(i1, i2)]
            added += [+(j + 1) for j in range(j1, j2)]
    print("  removed %d line(s):" % len(removed))
    for n, t in removed:
        print("    %5d | %s" % (n, t))
    print("  added   %d line(s)" % len(added))
    print("  inserted at lines: %s" % ", ".join(str(x) for x in added[:60]))
