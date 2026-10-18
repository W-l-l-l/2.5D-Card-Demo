# -*- coding: utf-8 -*-
"""MEMORY.md 第二轮瘦身（压到 16 KB 以下）＋ 把 GBK 清单挪到 `踩坑手册.md` 附录。可重入。"""
import os
import shutil

M = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\MEMORY.md"
H = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\踩坑手册.md"
BK_DIR = r"D:\UNproject\_wb_backup_20261015\fix_memslim"

GBK_NAMES = ("BattleManager／Character_Health／Character_Shield／CardDeckRuntime／CardDeckSO／ItemSO／Stat_Group／"
             "Stat_SetupSO／MonoSingleton／GameSession／UI_Popup／UI_Container_Bar_Element／UI_Panel_Deck／"
             "UI_Canvas_Info_All／UI_Canvas_End／UI_Panel_PlayerInfo／UI_Panel_Stat／UI_Button／Character／"
             "Character_CollisionTrigger／Character_Patrol／Character_VFX／GameSceneManager／Util_Content")

APPENDIX = """
## 附：GBK 系文件清单（24）

> 与 `MEMORY.md` 铁律 ⑨ ⑩ ⑫ ⑬ 配套 —— **改这些文件前必须探测编码、改完按原编码回写**。
> 快照日期 2026-10-14；新增文件请走「探测 → 改动 → 回读」流程，别照抄本表。

""" + GBK_NAMES + "\n"

REPL = []

REPL.append((
    "六层 `01-世界观 / 02-玩法 / 03-数值 / 04-界面 / 05-项目 / 06-技术`。**一层一文档、跨层只引用。**",
    "六层 `01-世界观/02-玩法/03-数值/04-界面/05-项目/06-技术`，**一层一文档、跨层只引用**。",
))

REPL.append((
    "| 踩坑处置流程（坑一–三十五，含速查表） | `踩坑手册.md` |",
    "| 踩坑处置流程（坑一–三十五、速查表、**GBK 系文件清单 24**） | `踩坑手册.md` |",
))

REPL.append((
    "> **GBK 系文件（24）**：" + GBK_NAMES + "。",
    "> **GBK 系文件清单（24）→ `踩坑手册.md` 附录**；改前必探编码、按原编码回写（铁律 ⑨ ⑩）。",
))

REPL.append((
    "> **旁证**：`Read` 工具按 UTF-8 解 GBK 文件时中文显示为乱码方块，只是**显示假象**，文件完好 —— 先按 GBK 解码验证真伪。",
    "> **旁证**：`Read` 把 GBK 文件显示成乱码方块只是**显示假象**，文件完好 —— 先按 GBK 解码验证真伪。",
))

REPL.append((
    "**实况混杂：GBK 系 24 个（见上）＋ 一批 UTF-8 无 BOM 的 `.cs`（`DeckContent`／`UI_Bar_Element`／`UI_Button_Avatar` 等）** ⇒ **动手前探测（`utf-8-sig`→`utf-8`→`gb18030`），改完按原编码回写**，别按「规范」想当然。**Python 读写带 `newline=\"\"`**。**注释一律半角＋一句话**（只述功能与参数；缘由／事故进本文件，代码最多留一句指针）。",
    "**实况混杂**（GBK 系 24＋一批 UTF-8 无 BOM 的 `.cs`）⇒ **动手前探测（`utf-8-sig`→`utf-8`→`gb18030`），改完按原编码回写**，别按「规范」想当然。**Python 读写带 `newline=\"\"`**。**注释一律半角＋一句话**（只述功能与参数；缘由／事故进本文件）。",
))

REPL.append((
    "- **工具**：补丁写 `.workbuddy/_patch_*.py` **自包含**（自带 `read_any`／`write_back`；锚点从盘上原文取＋`count==1` 断言＋反向替换校验；**可重入**）。**`_patchlib.py` 不存在，勿引用**。",
    "- **工具**：补丁写 `.workbuddy/_patch_*.py` **自包含**（`read_any`／`write_back`＋`count==1` 断言＋反向替换校验＋**可重入**）；**`_patchlib.py` 不存在，勿引用**。",
))

REPL.append((
    "**订阅方禁止再广播**）。**暂停＝软取消**（`autoCancelRequested`），不用 `StopCoroutine`。⚠️ 组件尚未挂场景。",
    "**订阅方禁再广播**）。**暂停＝软取消**（`autoCancelRequested`），不用 `StopCoroutine`。⚠️ 组件未挂场景。",
))

REPL.append((
    "⚠️ `AddLog` 仍零业务调用。",
    "⚠️ `AddLog` 零业务调用。",
))

REPL.append((
    "⚠️ 「**`Awake` 只扫一次子物体**」⇒ 运行时新建格子**必须自己 `slots.Add`**，否则**静默白加**（用户原来那句 `Instantiate(SlotPrefab,transform)` 正是）。",
    "⚠️ **`Awake` 只扫一次子物体** ⇒ 运行时新建格子**必须自己 `slots.Add`**，否则**静默白加**（`Instantiate(SlotPrefab,transform)` 正是）。",
))


def load_utf8(p):
    raw = open(p, "rb").read()
    assert raw[:3] != b"\xef\xbb\xbf", "unexpected BOM: " + p
    return raw, raw.decode("utf-8")


def main():
    os.makedirs(BK_DIR, exist_ok=True)

    # ---- 踩坑手册：追加附录 ----
    hr, htext = load_utf8(H)
    if "GBK 系文件清单（24）" in htext:
        print("skip appendix: already present")
    else:
        if not os.path.exists(os.path.join(BK_DIR, "踩坑手册.md")):
            shutil.copy2(H, os.path.join(BK_DIR, "踩坑手册.md"))
            print("backup -> " + os.path.join(BK_DIR, "踩坑手册.md"))
        sep = "" if htext.endswith("\n\n") else ("\n" if htext.endswith("\n") else "\n\n")
        open(H, "wb").write((htext + sep + APPENDIX.lstrip("\n")).encode("utf-8"))
        print("appendix appended: %d -> %d B" % (len(hr), os.path.getsize(H)))

    # ---- MEMORY.md：第二轮压缩 ----
    mr, text = load_utf8(M)
    before = len(mr)
    print("MEMORY before bytes=%d" % before)

    if not os.path.exists(os.path.join(BK_DIR, "MEMORY.md.round2")):
        shutil.copy2(M, os.path.join(BK_DIR, "MEMORY.md.round2"))

    total = 0
    for i, (old, new) in enumerate(REPL, 1):
        c = text.count(old)
        if c != 1:
            raise RuntimeError("REPL[%d] count=%d (expect 1)" % (i, c))
        text = text.replace(old, new)
        s = len(old.encode("utf-8")) - len(new.encode("utf-8"))
        total += s
        print("  R%-2d saved=%+d B" % (i, -s))
    print("total saved = %d B" % total)

    open(M, "wb").write(text.encode("utf-8"))
    print("MEMORY after  bytes=%d  (-%d)" % (os.path.getsize(M), before - os.path.getsize(M)))
    assert "\ufffd" not in text
    print("u+fffd=0 ok")


if __name__ == "__main__":
    main()
