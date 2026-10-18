# -*- coding: utf-8 -*-
"""Line diff: backup vs current, for the bag-filter patch."""
import os
import difflib

ROOT = r"D:\UNproject\2.5D Card Demo"
BACKUP = r"D:\UNproject\_wb_backup_20261015\fix_bagfilter"
FILES = [
    r"Assets\Scripts\Inventory\Inventory.cs",
    r"Assets\Scripts\World\UI\UI_Container_Button.cs",
]


def probe(raw):
    if raw.startswith(b"\xef\xbb\xbf"):
        return "utf-8-sig"
    try:
        raw.decode("utf-8")
        return "utf-8"
    except UnicodeDecodeError:
        return "gb18030"


for rel in FILES:
    cur = os.path.join(ROOT, rel)
    bak = os.path.join(BACKUP, os.path.basename(rel))
    a = open(bak, "rb").read().decode(probe(open(bak, "rb").read())).split("\n")
    b = open(cur, "rb").read().decode(probe(open(cur, "rb").read())).split("\n")
    d = list(difflib.unified_diff(a, b, lineterm="", n=1))
    adds = [l for l in d if l.startswith("+") and not l.startswith("+++")]
    dels = [l for l in d if l.startswith("-") and not l.startswith("---")]
    print("==== %s  removed=%d added=%d" % (os.path.basename(rel), len(dels), len(adds)))
    for l in dels:
        print("   " + l)
    if not dels:
        print("   (no lines removed)")
