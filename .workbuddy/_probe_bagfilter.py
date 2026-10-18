# -*- coding: utf-8 -*-
"""Probe encoding / EOL / BOM of the two files about to be patched."""
import os

ROOT = r"D:\UNproject\2.5D Card Demo"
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
    p = os.path.join(ROOT, rel)
    raw = open(p, "rb").read()
    enc = probe(raw)
    text = raw.decode(enc)
    crlf = raw.count(b"\r\n")
    bare = raw.replace(b"\r\n", b"").count(b"\n")
    print("%-40s bytes=%-6d enc=%-10s bom=%-5s crlf=%-4d bareLF=%-4d u+fffd=%d"
          % (os.path.basename(rel), len(raw), enc, raw[:3] == b"\xef\xbb\xbf",
             crlf, bare, text.count("\ufffd")))
    print("    first line: %r" % text.splitlines()[0])
    print("    last  char: %r" % text[-20:])
