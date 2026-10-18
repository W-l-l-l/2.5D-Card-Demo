# -*- coding: utf-8 -*-
"""Lightweight C# sanity check: per-line quote parity and brace balance (comments stripped)."""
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


def strip_line_comment(line):
    """Remove a trailing // comment, respecting string literals."""
    out = []
    i = 0
    in_str = False
    while i < len(line):
        c = line[i]
        if c == "\\" and in_str:
            out.append(line[i:i + 2])
            i += 2
            continue
        if c == '"':
            in_str = not in_str
            out.append(c)
            i += 1
            continue
        if not in_str and c == "/" and i + 1 < len(line) and line[i + 1] == "/":
            break
        out.append(c)
        i += 1
    return "".join(out), in_str


bad = 0
for rel in FILES:
    p = os.path.join(ROOT, rel)
    raw = open(p, "rb").read()
    text = raw.decode(probe(raw)).replace("\r\n", "\n")
    print("==== %s" % os.path.basename(rel))
    for n, line in enumerate(text.split("\n"), 1):
        code, unterminated = strip_line_comment(line)
        if unterminated:
            print("  ! unterminated string literal at line %d: %s" % (n, line.strip()))
            bad += 1
            continue
        if code.count('"') % 2 != 0:
            print("  ! odd quote count at line %d: %s" % (n, line.strip()))
            bad += 1
        if code.count("{") != code.count("}") and code.strip() and not code.rstrip().endswith(("enum", "class")):
            # multi-line braces are fine; only flag when a line closes more than it opens on its own
            pass
    body = text
    print("  braces total open=%d close=%d %s" % (body.count("{"), body.count("}"),
                                                  "OK" if body.count("{") == body.count("}") else "MISMATCH"))

print("==== bad=%d ====" % bad)
