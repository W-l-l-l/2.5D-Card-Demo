# -*- coding: utf-8 -*-
"""UI_Panel_CultivateDetail: implement MoveToLeft / MoveToOrigin with elastic tween.

Self contained: probe -> backup -> patch -> verify. Reentrant (skips if applied).
"""
import os
import shutil
import sys

SRC = r"D:\UNproject\2.5D Card Demo\Assets\Scripts\World\UI\UI_Panel_CultivateDetail.cs"
BAK_DIR = r"D:\UNproject\_wb_backup_20261014\fix_cultivatedetail"

SUFFIX = "\r\n"

EXPECTED_OLD = (
    "using UnityEngine;" + SUFFIX +
    "" + SUFFIX +
    "public class UI_Panel_CultivateDetail : MonoBehaviour" + SUFFIX +
    "{" + SUFFIX +
    "    private RectTweenBase tween;" + SUFFIX +
    "" + SUFFIX +
    "    [SerializeField] private float offset_x;" + SUFFIX +
    "" + SUFFIX +
    "    private void Awake()" + SUFFIX +
    "    {" + SUFFIX +
    "        tween = GetComponent<RectTweenBase>();" + SUFFIX +
    "    }" + SUFFIX +
    "    public void MoveToLeft()" + SUFFIX +
    "    {" + SUFFIX +
    "        " + SUFFIX +
    "    }" + SUFFIX +
    "    public void MoveToOrigin()" + SUFFIX +
    "    {" + SUFFIX +
    "" + SUFFIX +
    "    }" + SUFFIX +
    "}" + SUFFIX
)

NEW_LINES = [
    "using UnityEngine;",
    "",
    "public class UI_Panel_CultivateDetail : MonoBehaviour",
    "{",
    "    private RectTweenBase tween;",
    "    private RectTransform rect;",
    "",
    "    [Header(\"位置\")]",
    "    [SerializeField] private Vector2 originalPos;",
    "    [SerializeField] private Vector2 targetPos;",
    "",
    "    [Header(\"位置调整\")]",
    "    [SerializeField] private float offset_x;",
    "",
    "    private void Awake()",
    "    {",
    "        tween = GetComponent<RectTweenBase>();",
    "        rect = GetComponent<RectTransform>();",
    "",
    "        // 与 RectTweenBase 全程读写的属性保持一致",
    "        originalPos = rect.anchoredPosition;",
    "    }",
    "    /// <summary>向左弹性平移 offset_x。</summary>",
    "    public void MoveToLeft()",
    "    {",
    "        targetPos = originalPos + new Vector2(-Mathf.Abs(offset_x), 0f);",
    "        tween.SetTargetPositionElastic(targetPos);",
    "    }",
    "    /// <summary>弹性回到原位。</summary>",
    "    public void MoveToOrigin()",
    "    {",
    "        tween.SetTargetPositionElastic(originalPos);",
    "    }",
    "}",
    "",
]
NEW = SUFFIX.join(NEW_LINES)

MARK = "SetTargetPositionElastic(targetPos)"


def probe(raw):
    if raw.startswith(b"\xef\xbb\xbf"):
        return "utf-8-sig"
    for enc in ("utf-8", "gb18030"):
        try:
            raw.decode(enc)
            return enc
        except UnicodeDecodeError:
            continue
    return None


def read_any(path):
    with open(path, "rb") as f:
        raw = f.read()
    enc = probe(raw)
    if enc is None:
        raise RuntimeError("cannot decode " + path)
    return raw, enc, raw.decode(enc)


def write_back(path, text, enc, bom):
    data = text.encode("utf-8" if enc == "utf-8-sig" else enc)
    if bom:
        data = b"\xef\xbb\xbf" + data
    with open(path, "wb") as f:
        f.write(data)


def main():
    raw, enc, cur = read_any(SRC)
    has_bom = raw.startswith(b"\xef\xbb\xbf")
    print("[probe] enc=%s bom=%s bytes=%d u+fffd=%d" % (enc, has_bom, len(raw), cur.count("\ufffd")))

    if MARK in cur:
        print("[skip] already patched")
        return 0

    # normalize CRLF check on the original
    body = cur[len("\ufeff"):] if cur.startswith("\ufeff") else cur
    if body != body.replace("\r\n", "\n").replace("\n", "\r\n"):
        print("[warn] original line endings are not pure CRLF")

    if cur.lstrip("\ufeff") != EXPECTED_OLD:
        print("[FAIL] on-disk content does not match expected original")
        print("---- disk ----")
        sys.stdout.write(repr(cur[:400]) + "\n")
        print("---- expect ----")
        sys.stdout.write(repr(EXPECTED_OLD[:400]) + "\n")
        return 2

    os.makedirs(BAK_DIR, exist_ok=True)
    bak = os.path.join(BAK_DIR, os.path.basename(SRC))
    if not os.path.exists(bak):
        shutil.copy2(SRC, bak)
    print("[backup] " + bak)

    # out encoding: keep utf-8 no BOM (source is ascii only, project convention for this file)
    out_enc = "utf-8" if enc in ("utf-8", "utf-8-sig") else enc
    write_back(SRC, NEW, out_enc, False)

    raw2, enc2, cur2 = read_any(SRC)
    ok = True
    print("[verify] enc=%s bom=%s bytes=%d u+fffd=%d" % (
        enc2, raw2.startswith(b"\xef\xbb\xbf"), len(raw2), cur2.count("\ufffd")))
    if cur2.count("\ufffd") != 0:
        ok = False
        print("[FAIL] replacement char found")
    if raw2.startswith(b"\xef\xbb\xbf"):
        ok = False
        print("[FAIL] unexpected BOM")
    if b"\r\n" not in raw2:
        ok = False
        print("[FAIL] no CRLF")
    bare = raw2.replace(b"\r\n", b"")
    if b"\n" in bare:
        ok = False
        print("[FAIL] bare LF present")
    if not raw2.endswith(b"\r\n"):
        ok = False
        print("[FAIL] no trailing newline")
    if cur2 != NEW:
        ok = False
        print("[FAIL] round-trip mismatch")

    # brace balance on code only (strip // comments)
    code = "\n".join(l.split("//")[0] for l in cur2.splitlines())
    print("[balance] open=%d close=%d" % (code.count("{"), code.count("}")))
    if code.count("{") != code.count("}"):
        ok = False
        print("[FAIL] brace imbalance")

    print("[done] ok=%s" % ok)
    return 0 if ok else 3


if __name__ == "__main__":
    sys.exit(main())
