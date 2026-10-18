# -*- coding: utf-8 -*-
"""Append the item-persistence log entry before the trailing AI note. Reentrant."""
import sys

P = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\2026-10-14.md"
MARK = "## 物品存储：统一读写档入口（SaveAll / LoadAll）"

raw = open(P, "rb").read()
if raw.startswith(b"\xef\xbb\xbf"):
    enc, bom = "utf-8-sig", True
else:
    enc, bom = "utf-8", False
try:
    txt = raw.decode(enc)
except UnicodeDecodeError:
    enc = "gb18030"
    txt = raw.decode(enc)

eol = "\r\n" if "\r\n" in txt else "\n"
print("[probe] enc=%s bom=%s eol=%r bytes=%d" % (enc, bom, eol, len(raw)))

if MARK in txt:
    print("[skip] already appended")
    sys.exit(0)

NOTE = "（注：部分内容可能由 AI 生成）"
idx = txt.rfind(NOTE)
if idx < 0:
    print("[FAIL] trailing note not found")
    sys.exit(2)

add = """## 物品存储：统一读写档入口（SaveAll / LoadAll）

用户要求「给所有的存储建一个统一的接口」→ 再压到「**一个函数统一存储**」→ 再压到「**先实现 Item 的存储**」，播种源选 **A（独立 `ItemSeedSO`）**，敌人空背包**不跳过**。

### 1. 统一入口（本轮的架构决定）

落盘/读档各自收成**唯一入口**，放 `GameSaveManager` 里；配套纪律：

```
GameSaveManager.SaveAll()          // 唯一落盘入口：new CardSaveData -> 各节 FillSave -> Save(data)
 ├ DeckRepository.FillSave(data)   // 卡组 -> data.characters
 └ BagRepository.FillSave(data)    // 背包 -> data.itemBags
GameSaveManager.LoadAll()          // 唯一读档入口：Load() -> 各节 ReadSave(data)
```

四条纪律：① 一个存储 ＝ 一对 `FillSave`/`ReadSave`，**`ReadSave` 必须能吃 `null`**（＝无档/档损坏，清空交给懒播种）；② **字段名冻结**（JsonUtility 按字段名映射，类名随便改，`characters` 一改老档卡组静默丢失）；③ **版本只加不清**（`Migrate` 里 `if (version<2) characters=new()` 是 v1 结构差异留下的，v2→v3 只能补空 `itemBags`，照抄那个清空动作＝玩家卡组全没）；④ **`Save`/`Load` 已改 `private static`** ⇒「唯一入口」由编译器保证，不靠自觉。

**这一步真正消灭的 bug**：`DeckRepository.SaveToDisk()` 原本是 `new CardSaveData()` **整文件覆盖写**；只要有人再加一个 `BagRepository.SaveToDisk()`，两边必然互相清空。收口后结构上不可能再发生。

### 2. 文件清单

**新增 3 .cs + 2 .asset（＋5 个 .meta）**：`Inventory/ItemLibrarySO.cs`（Id↔SO 唯一索引，照 `CardLibrarySO`）、`Inventory/ItemSeedSO.cs`（照 `DeckSeedSO`）、`Inventory/BagRepository.cs`；`Assets/Data/ItemLibrary.asset`（挂现存 5 个 ItemSO）、`ItemSeed.asset`。

**改 6 处**：`GameSaveManager`（v2→v3 ＋ `ItemEntrySave`/`CharacterItemSave` ＋ `itemBags` ＋ `SaveAll/LoadAll` ＋ `Save/Load` 收私有）、`DeckRepository`（`SaveToDisk`→`FillSave`、`LoadFromSave`→`ReadSave`、`Initialize` 里删掉 `LoadFromSave()`）、`Character_Bag`（＋`Setup(characterId)`）、`Character_Battle:66`（`bag.Setup(characterId)`）、`GameManager`（＋两个 `[SerializeField]` ＋ `BagRepository.Initialize` ＋ `LoadAll`）、`UI_Panel_Deck:188`（`SaveToDisk()`→`SaveAll()`）。

### 3. 关键设计点

- **`CharacterBagData` 直接用 `List<ItemRuntime>`** ⇒ `Inventory` / `Item` 三层 UI **零改动**。`Character_Bag.Setup` 里 `items = BagRepository.GetOrCreate(id)` 是**引用赋值不是拷贝** ⇒ 改 `items` 就是对存档数据本身改，**不需要"写回"**。
- **`.asset` 是手写生成的（路线 b 两趟合并成一趟）**：先读出 `DeckSeedSO.cs.meta` / `DeckSeed.asset.meta` / `CardLibrary.asset` 的真实格式，再**先用 `uuid4().hex` 生成 5 个 GUID 写 `.cs.meta`，然后才写 `.cs`**（顺序反了会被 Unity 抢先生成 meta），最后写 `.asset` 并在脚本里断言「`.cs.meta` 的 guid ＝ `.asset` 的 `m_Script` guid」。**实测可行，不需要等 Unity 编译**。
- **`characterId` 分配（手填，全项目唯一）**：`PlayerPrefab`=**1**、`PlayerPrefab 1`=**2**、`enemyPrefab_Demo`=**3**、`EnemyPrefab`=**4**。
- **⚠️ `PlayerPrefab` / `PlayerPrefab 1` / `EnemyPrefab` 里 `Character_Bag.items` 的 3 条引用全是悬空的** —— 指向的 GUID（`84a054a1…`/`d7ffe0dc…`/`703f8ad9…`）属于用户已删除的 10 个 `Item_*.asset`；现存 5 个是 `89d761bd(白芷1)/9da0587d(绿萼2)/ce79f467(寒藻3)/c6a42b13(赤叶4)/23073c08(黄精5)`，**全对不上** ⇒ 现在跑起来背包是空格。`Setup` 会整个覆盖 `items`，建议把 prefab 里那 3 条清掉。
- **不要碰场景**：`SampleScene.unity:3031-3032` 是 GameManager 的 `cardLibrary`/`deckLibrary` 引用位，新字段 `itemLibrary`/`itemSeed` 的键还不存在。**场景此刻是 ` M`（有未提交手改）＋ Unity 开着**，改文件有被覆盖/覆盖别人未保存内容的风险 ⇒ 交给用户在 Inspector 里拖两个引用（拖 `ItemLibrary.asset` 与 `ItemSeed.asset`）。

### 4. 踩到的坑（新铁律 → 已写入 `MEMORY.md` ⑫）

**`utf-8-sig` 解码后再手动剥 BOM ⇒ 吃掉首字符。** 我的 `read_any` 写成 `text = raw.decode(enc)` 后又 `if bom: text = text[1:]`；`utf-8-sig` 解码**已经**剥过 BOM，于是把 `Character_Battle.cs` 的 `using UnityEngine;` 变成 `sing UnityEngine;`（**编译失败**）。全工程只有这一个 `.cs` 带 BOM，所以只炸了一个文件。

**它躲过了所有原有验证**：编码探针正常（仍是 `utf-8-sig`、U+FFFD=0）、括号配平 24/24、BOM 仍在、幂等复跑全 skip。**只有「备份 vs 现盘逐行 diff」抓到**（`-using` / `+sing`）⇒ **这条 diff 步骤必须固化为落盘流程的最后一关**。

修法：改 `text = raw.decode(enc)`（`utf-8-sig` 自带剥 BOM）→ 从备份还原该文件 → 重跑补丁。

### 5. 验证

编码零漂移（`GameSaveManager`/`DeckRepository`/`Character_Bag`/`GameManager`/新 3 文件 ＝ UTF-8 无 BOM；
`Character_Battle` ＝ `utf-8-sig` **BOM 仍在**；`UI_Panel_Deck` ＝ **gb18030**；`.asset`/`.meta` ＝ UTF-8 无 BOM ＋ **LF**）；
全部 CRLF 无裸 LF；剥离 `//` 后括号全配平；**备份 vs 现盘逐行 diff 确认只动了该动的行**；GUID 一致性断言通过；
复跑 **25 项全 skip（幂等）**。备份：`D:\\UNproject\\_wb_backup_20261014\\fix_itemsave\\`（6 个文件）。

### 6. 待用户做 / 未做

1. **Inspector 里给 GameManager 拖 `ItemLibrary.asset` 与 `ItemSeed.asset`** —— 不做则 `BagRepository.Initialize(null, null)` 报错、物品数据不可用。
2. **删除旧存档**（菜单 `Tools/存档/删除存档`）：v2→v3 会保留卡组、只补空 `itemBags`，但不删档就看不到种子播种的背包。
3. **物品目前没有任何修改入口**：`Character_Bag.AddItems/RemoveItems` 至今零调用，5 个道具全是 `itemType: 1` Material（无 Consumable）⇒ 想验证「存上了」得先手加物品（`[ContextMenu]` 钩子本次**没加**）。
4. `Inventory.Init` 是**浅拷贝**（`new List<ItemRuntime>(owner.bag.items)`）：元素共享，但**列表长度是快照** ⇒ 读档后再新增物品 UI 不会自动出现，需重新 `Init`。
5. `Item` 的 `Update()` 里 `itemTooltip.UpdateTooltipPosition(...)` **没判空**（`isInEnter` 为 true 时），tooltip 为 null 会报错。

"""

new = txt[:idx] + add.replace("\n", eol) + txt[idx:]
data = new.encode("utf-8" if enc == "utf-8-sig" else enc)
if bom:
    data = b"\xef\xbb\xbf" + data
open(P, "wb").write(data)

chk = open(P, "rb").read().decode(enc)
print("[verify] bytes=%d u+fffd=%d has_mark=%s tail_ok=%s" % (
    len(open(P, "rb").read()), chk.count("\ufffd"), MARK in chk, chk.rstrip().endswith(NOTE)))
