# -*- coding: utf-8 -*-
"""
Rebuild the pre-patch baseline by REVERSE-applying the patch, assert it against the
recorded pre-image md5, then store it as the real backup and run a line diff.

Inventory.cs pre-image md5 dd9a159f438aea90c0b5c04328588d60 / 5059 bytes
(recorded after the previous "grow a row on overflow" patch, before this one).
"""
import os
import hashlib
import difflib

import importlib.util

ROOT = r"D:\UNproject\2.5D Card Demo"
BACKUP = r"D:\UNproject\_wb_backup_20261015\fix_bagfilter"

# import the patch module to reuse its anchors
spec = importlib.util.spec_from_file_location("patch", os.path.join(ROOT, r".workbuddy\_patch_bagfilter.py"))
P = importlib.util.module_from_spec(spec)
spec.loader.exec_module(P)

INV_PRE_MD5 = "dd9a159f438aea90c0b5c04328588d60"
INV_PRE_BYTES = 5059
UCB_PRE_BYTES = 80


def probe(raw):
    if raw.startswith(b"\xef\xbb\xbf"):
        return "utf-8-sig"
    try:
        raw.decode("utf-8")
        return "utf-8"
    except UnicodeDecodeError:
        return "gb18030"


def reverse(text, pairs):
    # undo in reverse application order: later steps may live inside earlier steps' output
    for name, old, new in reversed(pairs):
        if new not in text:
            raise RuntimeError("reverse: NEW missing for " + name)
        if text.count(new) != 1:
            raise RuntimeError("reverse: NEW not unique for " + name)
        text = text.replace(new, old)
    return text


INV_PAIRS = [
    ("Inventory.fields", P.INV_FIELDS_OLD, P.INV_FIELDS_NEW),
    ("Inventory.Init+Rebuild", P.INV_INIT_OLD, P.INV_INIT_NEW),
    ("Inventory.RowCount", P.INV_ROWCOUNT_OLD, P.INV_ROWCOUNT_NEW),
    ("Inventory.EnsureEnoughSlots cap", P.INV_MAXROW_OLD, P.INV_MAXROW_NEW),
]
UCB_PAIRS = [("UI_Container_Button.body", P.UCB_OLD, P.UCB_NEW),
             ("UI_Container_Button.initial index", P.UCB_INIT_OLD, P.UCB_INIT_NEW),
             ("UI_Container_Button.quote escape", P.UCB_QUOTE_OLD, P.UCB_QUOTE_NEW)]


def crlf(text):
    return text.replace("\n", "\r\n")


# ---- Inventory.cs
p = os.path.join(ROOT, r"Assets\Scripts\Inventory\Inventory.cs")
cur = open(p, "rb").read().decode("utf-8").replace("\r\n", "\n")
base = crlf(reverse(cur, INV_PAIRS)).encode("utf-8")
print("Inventory.cs baseline: bytes=%d md5=%s" % (len(base), hashlib.md5(base).hexdigest()))
print("  expected           : bytes=%d md5=%s" % (INV_PRE_BYTES, INV_PRE_MD5))
assert len(base) == INV_PRE_BYTES, "baseline byte count mismatch"
assert hashlib.md5(base).hexdigest() == INV_PRE_MD5, "baseline md5 mismatch -> patch changed more than intended"
print("  OK -> baseline is byte-identical to the pre-patch file")

# ---- UI_Container_Button.cs
p2 = os.path.join(ROOT, r"Assets\Scripts\World\UI\UI_Container_Button.cs")
cur2 = open(p2, "rb").read().decode("utf-8").replace("\r\n", "\n")
base2 = crlf(reverse(cur2, UCB_PAIRS)).encode("utf-8")
print("UI_Container_Button.cs baseline: bytes=%d" % len(base2))
assert len(base2) == UCB_PRE_BYTES, "baseline byte count mismatch"
print("  OK -> baseline is the 80-byte empty shell")

# ---- store REAL backups (overwrite the clobbered ones)
open(os.path.join(BACKUP, "Inventory.cs"), "wb").write(base)
open(os.path.join(BACKUP, "UI_Container_Button.cs"), "wb").write(base2)
print("real backups written to " + BACKUP)

# ---- diff
for rel, b in [(r"Assets\Scripts\Inventory\Inventory.cs", base),
               (r"Assets\Scripts\World\UI\UI_Container_Button.cs", base2)]:
    c = open(os.path.join(ROOT, rel), "rb").read()
    a_lines = b.decode("utf-8").split("\r\n")
    c_lines = c.decode(probe(c)).split("\r\n")
    d = list(difflib.unified_diff(a_lines, c_lines, lineterm="", n=0))
    adds = [l for l in d if l.startswith("+") and not l.startswith("+++")]
    dels = [l for l in d if l.startswith("-") and not l.startswith("---")]
    print("==== %s removed=%d added=%d" % (os.path.basename(rel), len(dels), len(adds)))
    for l in dels:
        print("   " + l)
