# -*- coding: utf-8 -*-
"""背包面板空数据修复补丁。

1) Inventory.Init 补一行 owner.bag.Setup(characterId)，与 DeckContent.Init 对称。
2) UI_Canvas_Info_All.Init 不再用预制体资产覆盖已绑定的活实例。

可重入：命中 marker 即跳过。写回保持原编码 / 原 BOM / 原 EOL。
"""
import os
import shutil

ROOT = r"D:\UNproject\2.5D Card Demo"
BK = r"D:\UNproject\_wb_backup_20261014\fix_baginit"

F_INV = os.path.join(ROOT, r"Assets\Scripts\Inventory\Inventory.cs")
F_INFO = os.path.join(ROOT, r"Assets\Scripts\World\UI\UI_Canvas_Info_All.cs")

FILES = [F_INV, F_INFO]


# ----------------------------------------------------------------------
# 读写：编码探测 -> utf-8(BOM) / utf-8 / gb18030，EOL 探测，mixed 直接拒绝
# ----------------------------------------------------------------------
def read_any(p):
    raw = open(p, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")

    if bom:
        text = raw.decode("utf-8-sig")   # 解码已剥 BOM，绝不再手动剥
        enc = "utf-8-sig"
    else:
        enc = None
        text = None
        for e in ("utf-8", "gb18030"):
            try:
                text = raw.decode(e)
                enc = e
                break
            except UnicodeDecodeError:
                continue
        if enc is None:
            raise RuntimeError("cannot decode " + p)

    n_crlf = text.count("\r\n")
    n_lf = text.count("\n")
    if n_crlf > 0 and n_crlf == n_lf:
        eol = "\r\n"
    elif n_crlf == 0:
        eol = "\n"
    else:
        raise RuntimeError("mixed EOL in %s (crlf=%d lf=%d)" % (p, n_crlf, n_lf))

    return raw, enc, bom, eol, text.replace(eol, "\n")


def write_back(p, orig, enc, bom, eol, text_lf):
    text = text_lf.replace("\n", eol)
    data = text.encode("utf-8" if enc == "utf-8-sig" else enc)
    if bom:
        data = b"\xef\xbb\xbf" + data
    if data == orig:
        return False
    open(p, "wb").write(data)
    return True


# ----------------------------------------------------------------------
def brace_balance(text_lf):
    """剥离 // 注释后统计花括号，返回 (open, close)。"""
    body = []
    for line in text_lf.split("\n"):
        i = line.find("//")
        if i >= 0:
            line = line[:i]
        body.append(line)
    s = "\n".join(body)
    return s.count("{"), s.count("}")


def apply_patch(path, anchor, repl, marker, label):
    raw, enc, bom, eol, text = read_any(path)
    print("  %-24s enc=%-9s bom=%-5s eol=%s" %
          (os.path.basename(path), enc, bom, repr(eol)))

    if marker in text:
        print("    [%s] already applied -> skip" % label)
        return

    n = text.count(anchor)
    if n != 1:
        raise RuntimeError("anchor count=%d (expect 1) for %s in %s" % (n, label, path))

    b0 = brace_balance(text)
    out = text.replace(anchor, repl, 1)

    if out.count(repl) != 1:
        raise RuntimeError("repl not unique for " + label)
    if out.replace(repl, anchor, 1) != text:
        raise RuntimeError("reverse check failed for " + label)

    b1 = brace_balance(out)
    if b0 != b1:
        raise RuntimeError("brace balance drifted for %s: %s -> %s" % (label, b0, b1))

    if write_back(path, raw, enc, bom, eol, out):
        print("    [%s] patched  (%d -> %d lines)" % (label, text.count("\n") + 1, out.count("\n") + 1))
    else:
        print("    [%s] bytes identical (no write)" % label)


# ----------------------------------------------------------------------
ANCHOR_INV = "        items = new List<ItemRuntime>(owner.bag.items);"

REPL_INV = "\n".join([
    "        // 与 DeckContent.Init 对称：面板入口不止一个，传进来的 owner 先补齐背包数据",
    "        if (owner != null && owner.bag != null) owner.bag.Setup(owner.characterId);",
    "",
    "        items = new List<ItemRuntime>(owner.bag.items);",
])

MARKER_INV = "if (owner != null && owner.bag != null) owner.bag.Setup(owner.characterId);"


ANCHOR_INFO = "\n".join([
    "    public void Init(Character owner)",
    "    {",
    "        this.owner = owner;",
    "        avaters.Init(owner);",
    "        OnCharacterChanged(owner.team.members[0].GetComponent<Character_Battle>());",
    "    }",
])

REPL_INFO = "\n".join([
    "    public void Init(Character owner)",
    "    {",
    "        this.owner = owner;",
    "        avaters.Init(owner);",
    "",
    "        // 已由 ChangeCharacterEvent 绑过活实例就不覆盖（Start 可能晚于战斗开场）",
    "        if (owner_Battle != null) return;",
    "",
    "        if (owner.team == null || owner.team.members.Count == 0) return;",
    "        GameObject member = owner.team.members[0];",
    "        if (member == null) return;",
    "",
    "        Character_Battle cb = member.GetComponent<Character_Battle>();",
    "        if (cb == null) return;",
    "",
    "        // team.members 上挂的可能是工程里的预制体资产而非场上实例：先按它绑，",
    "        // 战斗开场后 ChangeCharacterEvent 会换成活实例",
    "        if (!cb.gameObject.scene.IsValid())",
    "            Debug.LogWarning(\"[Info] owner.team.members[0] 是预制体资产而非场上实例，暂按它绑定\");",
    "",
    "        OnCharacterChanged(cb);",
    "    }",
])

MARKER_INFO = "if (owner_Battle != null) return;"


# ----------------------------------------------------------------------
def main():
    print("=== backup -> %s ===" % BK)
    os.makedirs(BK, exist_ok=True)
    for p in FILES:
        shutil.copy2(p, os.path.join(BK, os.path.basename(p)))
    print("  copied %d files" % len(FILES))

    print("=== patch ===")
    apply_patch(F_INV, ANCHOR_INV, REPL_INV, MARKER_INV, "Inventory.Init")
    apply_patch(F_INFO, ANCHOR_INFO, REPL_INFO, MARKER_INFO, "UI_Canvas_Info_All.Init")

    print("=== verify ===")
    for p in FILES:
        raw, enc, bom, eol, text = read_any(p)
        o, c = brace_balance(text)
        ufffd = text.count("\ufffd")
        first = text.split("\n")[0]
        print("  %-24s u+fffd=%d braces=%d/%d first=%r" %
              (os.path.basename(p), ufffd, o, c, first))

    print("=== diff vs backup ===")
    for p in FILES:
        name = os.path.basename(p)
        a = read_any(os.path.join(BK, name))[4].split("\n")
        b = read_any(p)[4].split("\n")
        import difflib
        d = list(difflib.unified_diff(a, b, "backup/" + name, "current/" + name, lineterm="", n=1))
        print("  --- %s (%d diff lines) ---" % (name, len(d)))
        for line in d:
            print("    " + line)


if __name__ == "__main__":
    main()
