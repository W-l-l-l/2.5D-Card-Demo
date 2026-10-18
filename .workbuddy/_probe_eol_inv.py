# -*- coding: utf-8 -*-
"""探测 Inventory.cs（以及可选其它文件）的逐行 EOL / 编码构成。"""
import sys

P = r"D:\UNproject\2.5D Card Demo\Assets\Scripts\Inventory\Inventory.cs"

raw = open(P, "rb").read()
print("bytes=%d  bom=%s" % (len(raw), raw[:3] == b"\xef\xbb\xbf"))
print("crlf=%d  bare_lf=%d" % (raw.count(b"\r\n"), raw.replace(b"\r\n", b"").count(b"\n")))

# 逐行判定：用 \n 切分，回看前一个字符是不是 \r
lines = raw.split(b"\n")
crlf = []
lf = []
for i, ln in enumerate(lines[:-1]):          # 最后一段是收尾
    if ln.endswith(b"\r"):
        crlf.append(i + 1)
    else:
        lf.append(i + 1)
print("CRLF lines: %d %s" % (len(crlf), crlf if len(crlf) < 40 else str(crlf[:40]) + " ..."))
print("LF   lines: %d %s" % (len(lf), lf))
print("tail ends with newline: %s" % raw.endswith(b"\n"))

for i in sorted(set(lf))[:15]:
    print("  L%-4d %r" % (i, lines[i - 1][:70]))
