# -*- coding: utf-8 -*-
"""写入 2026-10-14 工作日志 + MEMORY.md 一句索引。"""
import os

MEMDIR = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory"
LOG = os.path.join(MEMDIR, "2026-10-14.md")
IDX = os.path.join(MEMDIR, "MEMORY.md")


def read_any(p):
    raw = open(p, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    if bom:
        text = raw.decode("utf-8-sig")
        enc = "utf-8-sig"
    else:
        text = raw.decode("utf-8")
        enc = "utf-8"
    n_crlf = text.count("\r\n")
    n_lf = text.count("\n")
    eol = "\r\n" if (n_crlf > 0 and n_crlf == n_lf) else "\n"
    return raw, enc, bom, eol, text.replace(eol, "\n")


def write_back(p, enc, bom, eol, text_lf):
    data = text_lf.replace("\n", eol).encode("utf-8" if enc == "utf-8-sig" else enc)
    if bom:
        data = b"\xef\xbb\xbf" + data
    open(p, "wb").write(data)


LOG_BLOCK = """
---

## 背包为空 · 根因与修复（10-14 晚）

**症状**：先报 `[BagRepository] ItemLibrarySO 为 null`（场景没接 `itemLibrary`／`itemSeed`），
接完线后卡组面板正常、背包全空。

**根因**：`UI_Canvas_Info_All.owner` 指向场景里的 `Player` 对象，而它的
`team.members` 挂的是**工程里的预制体资产**（`PlayerPrefab.prefab` / `PlayerPrefab 1.prefab`
的 GUID，`SampleScene.unity:18335-18336`，`type: 3`），不是 `CharacterContainer`
里 `Instantiate` 出来的场上实例。

`UI_Canvas_Info_All.Init(owner)` → `OnCharacterChanged(owner.team.members[0].GetComponent<Character_Battle>())`
拿到的是预制体资产上的 `Character_Battle`，而它的 `Character_Bag.Setup()` 从未被调用
—— `Setup` 只在 `Character_Battle.Init` 里调，那只有 `CharacterContainer.AddCharacter` 对**实例**调（`CharacterContainer.cs:50`）。
于是 `Inventory.Init` 读到的是 `PlayerPrefab.prefab:264-266` 里序列化的 3 条**悬空** items
（GUID `84a054a1`／`d7ffe0dc`／`703f8ad9` 指向已删的 10 个旧道具），
`Item.Refresh` 走 `itemSO == null` 分支 → 画面就是"空"。

**为什么卡组没事（关键不对称）**：`DeckContent.Init` **自己**调
`DeckRepository.GetOrCreate(character.characterId)`（`DeckContent.cs:82`）—— 按 id 自播种；
`Inventory.Init` 只读 `owner.bag.items`，完全被动。

**为什么没被救回来**：`BattleManager.Start` → `StartTurnOfOwner` → `CallChangeCharacterEvent(活实例)`
本可以把绑定换成真角色，但 Unity 的 `Start` 顺序不保证；若 `UI_Canvas_Info_All.Start` 后跑，
又会用预制体资产覆盖一次，背包就永远停在空快照上。

**修复**（备份 `D:\\UNproject\\_wb_backup_20261014\\fix_baginit\\`，2 个文件）：
1. `Inventory.cs:26` 加 `if (owner != null && owner.bag != null) owner.bag.Setup(owner.characterId);`
   —— 与 `DeckContent.Init` 对称，**按 characterId 自播种**，与传进来的对象是谁无关。
2. `UI_Canvas_Info_All.Init`：加 `if (owner_Battle != null) return;` 早退（不再用预制体资产覆盖活实例），
   并把 `owner.team` / `members` / `cb` 拆成判空链，`cb.gameObject.scene.IsValid()` 为假时打一条告警。

**验证**：`Inventory.cs` = UTF-8 无 BOM；`UI_Canvas_Info_All.cs` = **gb18030 无 BOM 未漂**
（utf-8 解码按预期失败）；两文件 U+FFFD=0、CRLF 无裸 LF、剥离 `//` 后括号 7/7 与 25/25、
备份 vs 现盘逐行 diff 只有预期新增、复跑全 skip（幂等）。

**顺带发现（本次未改）**：
- 5 个 `ItemSO` 的 `icon` 全是 `{fileID: 0}` ⇒ 就算数据正确，图标也不渲染、只剩数量文字；
  且 `Item.cs:46` 对 `Count == 1` 不写数字 ⇒ **单件格子完全空白**，极易被误判成"空背包"。
- `PlayerPrefab.prefab` / `PlayerPrefab 1.prefab` / `EnemyPrefab.prefab` 各 3 条悬空 `items` 未清
  （Unity 正在运行，未动 prefab；`Setup` 会整个覆盖，现已无害）。
- 当时 `C:\\Users\\LEGION\\Desktop\\GameData\\2.5D Demo\\carddeck.json` **不存在** ⇒ 走的是种子播种路径。

（注：部分内容可能由 AI 生成）
"""

IDX_OLD = "仍缺：品级字段、`ItemLibrary`、非类别 `Id` 段位。"  # 不会被用到，见下面断言
IDX_ANCHOR = "仍缺：品级字段、`ItemLibrary`、非材料类别 `Id` 段位。"
IDX_NEW = ("仍缺：品级字段、非材料类别 `Id` 段位。"
           "**[10-14 持久化已落]** `ItemLibrarySO`／`ItemSeedSO`／`BagRepository` ＋ `GameSaveManager` v3 "
           "＋ `SaveAll/LoadAll` 唯一入口（`Save`/`Load` 收 private）。"
           "⚠️ **`UI_Canvas_Info_All.owner.team.members` 挂的是工程预制体资产而非场上实例** —— "
           "`Inventory.Init` 已加自播种（与 `DeckContent.Init` 对称，按 `characterId`），"
           "否则背包永远读预制体里那 3 条悬空 items ⇒ 看着全空。"
           "⚠️ 5 个 `ItemSO.icon` 全为空 ⇒ 单件格子无图无数字。→ 日志 10-14。")


def main():
    # 1) 日志
    raw, enc, bom, eol, text = read_any(LOG)
    assert "\ufffd" not in text, "log has replacement chars"
    if "## 背包为空 · 根因与修复" in text:
        print("[log] already appended -> skip")
    else:
        text = text.rstrip("\n") + "\n" + LOG_BLOCK
        write_back(LOG, enc, bom, eol, text)
        print("[log] appended  (enc=%s bom=%s eol=%r)" % (enc, bom, repr(eol)))

    # 2) 索引
    raw, enc, bom, eol, text = read_any(IDX)
    if "[10-14 持久化已落]" in text:
        print("[idx] already patched -> skip")
    else:
        n = text.count(IDX_ANCHOR)
        assert n == 1, "index anchor count=%d" % n
        text = text.replace(IDX_ANCHOR, IDX_NEW, 1)
        write_back(IDX, enc, bom, eol, text)
        print("[idx] patched   (enc=%s bom=%s eol=%r)" % (enc, bom, repr(eol)))

    # 3) 复核
    for p in (LOG, IDX):
        raw, enc, bom, eol, text = read_any(p)
        print("  %-16s bytes=%d u+fffd=%d bom=%s crlf=%d" %
              (os.path.basename(p), len(raw), text.count("\ufffd"), bom, raw.count(b"\r\n")))


if __name__ == "__main__":
    main()
