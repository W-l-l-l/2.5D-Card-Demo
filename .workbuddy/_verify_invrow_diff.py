# -*- coding: utf-8 -*-
"""备份 vs 现盘逐行 diff —— 确认只动了该动的行。"""
import difflib
import os

ROOT = r"D:\UNproject\2.5D Card Demo"
FILES = [
    ("Inventory.cs", r"Assets\Scripts\Inventory\Inventory.cs",
     r"D:\UNproject\_wb_backup_20261015\fix_invrow\Inventory.cs"),
]


def load(p):
    raw = open(p, "rb").read()
    enc = "utf-8-sig" if raw[:3] == b"\xef\xbb\xbf" else "utf-8"
    return raw, enc, raw.decode(enc).splitlines()


for name, rel, bk in FILES:
    cur = os.path.join(ROOT, rel)
    if not os.path.exists(bk):
        print("### %s: NO BACKUP" % name)
        continue

    rb, eb, lb = load(bk)
    rc, ec, lc = load(cur)
    print("### %s" % name)
    print("  backup: bytes=%d enc=%s lines=%d" % (len(rb), eb, len(lb)))
    print("  now   : bytes=%d enc=%s lines=%d" % (len(rc), ec, len(lc)))

    diff = [d for d in difflib.unified_diff(lb, lc, "backup", "now", lineterm="", n=1)]
    adds = [d for d in diff if d.startswith("+") and not d.startswith("+++")]
    dels = [d for d in diff if d.startswith("-") and not d.startswith("---")]
    print("  added=%d  removed=%d" % (len(adds), len(dels)))
    print("  --- removed lines ---")
    for d in dels:
        print("   " + d)
    print("  --- diff (head 120) ---")
    for d in diff[:120]:
        print("   " + d)
    if len(diff) > 120:
        print("   ... (%d more diff lines)" % (len(diff) - 120))
    print()
