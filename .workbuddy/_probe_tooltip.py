# -*- coding: utf-8 -*-
"""Probe encoding / EOL / BOM of files about to be patched."""
import os

ROOT = r"D:\UNproject\2.5D Card Demo"
FILES = [
    r"Assets\Scripts\Battle\Tooltip\Tooltip.cs",
    r"Assets\Scripts\Inventory\Item.cs",
]


def probe(raw):
    if raw[:3] == b"\xef\xbb\xbf":
        return "utf-8-sig"
    try:
        raw.decode("utf-8")
        return "utf-8"
    except UnicodeDecodeError:
        return "gb18030"


for rel in FILES:
    p = os.path.join(ROOT, rel)
    raw = open(p, "rb").read()
    enc = probe(raw)
    crlf = raw.count(b"\r\n")
    bare = raw.replace(b"\r\n", b"").count(b"\n")
    text = raw.decode(enc)
    print("%-46s enc=%-10s bom=%-5s crlf=%-4d bareLF=%-3d bytes=%-6d u+fffd=%d" % (
        os.path.basename(rel), enc, raw[:3] == b"\xef\xbb\xbf", crlf, bare, len(raw), text.count("\ufffd")))
    print("    line1 = %r" % text.splitlines()[0])
    print("    tail  = %r" % text[-20:])
