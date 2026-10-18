# -*- coding: utf-8 -*-
"""校验记忆文件：编码 / BOM / EOL / U+FFFD / 体积。"""
import os

FILES = [
    r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\MEMORY.md",
    r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\2026-10-15.md",
    r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\2026-10-14.md",
    r"C:\Users\LEGION\.workbuddy\user-a6e2d28e-cf03-4d41-918d-f909b1ac865d-personal\MEMORY.md",
]

for p in FILES:
    if not os.path.exists(p):
        print("%-24s MISSING" % os.path.basename(p))
        continue
    raw = open(p, "rb").read()
    bom = raw[:3] == b"\xef\xbb\xbf"
    try:
        text = raw.decode("utf-8")
        enc = "utf-8"
    except UnicodeDecodeError:
        text = raw.decode("gb18030")
        enc = "gb18030"
    crlf = raw.count(b"\r\n")
    bare = raw.replace(b"\r\n", b"").count(b"\n")
    print("%-24s bytes=%-6d enc=%-7s bom=%-5s crlf=%-4d bare_lf=%-4d u+fffd=%d tail_nl=%s"
          % (os.path.basename(p), len(raw), enc, bom, crlf, bare,
             text.count("\ufffd"), raw.endswith(b"\n")))
