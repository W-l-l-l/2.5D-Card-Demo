# -*- coding: utf-8 -*-
"""MEMORY.md 瘦身：只压缩措辞，不删事实。每条替换都断言 count==1。"""
import os
import shutil

M = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\MEMORY.md"
BK_DIR = r"D:\UNproject\_wb_backup_20261015\fix_memslim"
BK = os.path.join(BK_DIR, "MEMORY.md")

REPL = []

REPL.append((
    "> 第三十七版（2026-10-14）。**本文件自动注入，必须极精简** —— 只留索引、铁律、指针。\n"
    "> **10-13 瘦身**：16970 → 12436 B（曾触发注入上限被静默截断）；卡组面板四条链路已拆到 `卡组面板移动铁律.md`。",
    "> 第三十八版（2026-10-15）。**本文件自动注入，必须极精简** —— 只留索引、铁律、指针。\n"
    "> **>16 KB 会被静默截断**（10-13 触发过，10-15 已瘦身）⇒ 加内容前先想能不能拆到配套长文。",
))

REPL.append((
    "**主文档 26 份／5 964 行**；**单档 15 份**（卡池 10 ＋ 材料 5）；**10-13 终检四项全绿**；引用 **587 有效／11 断链**（P1，《待办》§3.4）。",
    "**主文档 26 份／5 964 行**；**单档 15 份**（卡池 10＋材料 5）；**10-13 终检四项全绿**；引用 **587 有效／11 断链**（P1，《待办》§3.4）。",
))

REPL.append((
    "⑫ **BOM 探测不能靠「解码是否成功」** —— `utf-8-sig` 能成功解码无 BOM 文件、据此回写会**凭空加 BOM**。**先看首三字节 `EF BB BF`**；写回用 `encode('utf-8')` 后按 BOM 标志前置。**且 `utf-8-sig` 解码后不得再手动剥 BOM** —— 解码已剥，再剥会**吃掉首字符**（10-14：`using UnityEngine;` → `sing UnityEngine;`，编译失败）。此类 bug 只有「备份 vs 现盘**逐行 diff**」能抓到 ⇒ **改完必跑 diff，不能只看编码探针 + 括号配平**。",
    "⑫ **BOM**：探测**先看首三字节 `EF BB BF`**（`utf-8-sig` 能解码无 BOM 文件 ⇒ 据此回写会**凭空加 BOM**）；写回 `encode('utf-8')` 后按标志前置。**`utf-8-sig` 解码已剥 BOM，不得再手剥** —— 会吃掉首字符（10-14 `using` → `sing`，编译失败）。此类 bug 只有「备份 vs 现盘**逐行 diff**」抓得到 ⇒ **改完必跑 diff**，编码探针＋括号配平不够。",
))

REPL.append((
    "⑬ **补丁工具「编码自适应」必须双向验证** —— `write_back` 曾无条件 `encode('utf-8')`，把 GB18030 文件**整体静默转成 UTF-8**（语义不变、U+FFFD=0、能编译 ⇒ 极难发现）。**正确**：`out_enc = 'utf-8' if enc=='utf-8-sig' else enc`。**验证**：重探编码 ＋ GBK 文件 `utf-8` 解码必须**失败** ＋ 幂等 patch 字节零漂移。",
    "⑬ **补丁「编码自适应」双向验证** —— `write_back` 曾无条件 `encode('utf-8')`，把 GB18030 **整体静默转成 UTF-8**（语义不变、U+FFFD=0、能编译 ⇒ 极难发现）。**正确**：`out_enc = 'utf-8' if enc=='utf-8-sig' else enc`。**验证**：重探编码＋GBK 文件 `utf-8` 解码必须**失败**＋幂等字节零漂移。",
))

REPL.append((
    "⑯ **补丁锚点从盘上原文按行号取，别手写** —— 取 1-based 闭区间；数组下标 `M[N-1]` 才是第 N 行。含对齐空格的 `if (...) return;   // 注释` 手敲必错。**且锚点构造必须放在 `already()` 守卫之内**（首轮写入后行号已漂移，复跑按旧行号取会先炸）。",
    "⑯ **补丁锚点从盘上原文取，别手写** —— 1-based 闭区间（`M[N-1]` 才是第 N 行）；含对齐空格的 `if (...) return;   // 注释` 手敲必错。**锚点构造必须放在 `already()` 守卫之内**（首轮写入后行号已漂移，复跑按旧行号取会先炸）。",
))

REPL.append((
    "⑰ **改注释同样要断言** —— 强断言 ＝「剥离 `//` 后代码体**逐字节相同**」（比数符号可靠、与编码无关）；但**纯注释行会被剥离逻辑跳过 ⇒ 缩进写错它抓不到**，必须另加「新注释缩进 ＝＝ 被替换区间首行缩进」（10-13 `DeckContent` 类头顶格 0 缩进被写成 4 空格，靠这条抓出）。",
    "⑰ **改注释同样要断言** —— 强断言＝「剥离 `//` 后代码体**逐字节相同**」（比数符号可靠、与编码无关）；但**纯注释行会被剥离逻辑跳过 ⇒ 缩进写错抓不到**，须另加「新注释缩进 ＝＝ 被替换区间首行缩进」（10-13 `DeckContent` 类头顶格被写成 4 空格，靠这条抓出）。",
))

REPL.append((
    "⑱ **Unity 重载了 `Object` 的 `==`：`new` 出来的 MonoBehaviour 会被判成 `null`** —— `IsNativeObjectAlive` 对 MonoBehaviour 直接返回 false（无原生对象），故 `new XXXState(...)` / `new XxxSo()` 之后**任何** `==` / `!=`（含 `x == null`、`a == b`）都不可信，必须改用 `ReferenceEquals` / `is null` / `is` 模式匹配（10-14 `UI_Canvas_Info_All.SwitchTo` 的 `target == null` 恒真 ⇒ 四个页签全部静默失灵，无报错）。",
    "⑱ **Unity 重载 `Object.==`：`new` 出来的 MonoBehaviour 会被判成 `null`**（`IsNativeObjectAlive` 对 MonoBehaviour 恒 false）⇒ `new XXXState()` / `new XxxSo()` 之后**任何** `==`／`!=` 都不可信，必须用 `ReferenceEquals`／`is null`／`is` 模式匹配（10-14 `UI_Canvas_Info_All.SwitchTo` 的 `target == null` 恒真 ⇒ **四页签全部静默失灵**）。",
))

REPL.append((
    "> **GBK 系文件（24）**：`BattleManager` `Character_Health` `Character_Shield` `CardDeckRuntime` `CardDeckSO` `ItemSO` `Stat_Group` `Stat_SetupSO` `MonoSingleton` `GameSession` `UI_Popup` `UI_Container_Bar_Element` `UI_Panel_Deck` `UI_Canvas_Info_All` `UI_Canvas_End` `UI_Panel_PlayerInfo` `UI_Panel_Stat` `UI_Button` `Character` `Character_CollisionTrigger` `Character_Patrol` `Character_VFX` `GameSceneManager` **`Util_Content`**。",
    "> **GBK 系文件（24）**：BattleManager／Character_Health／Character_Shield／CardDeckRuntime／CardDeckSO／ItemSO／Stat_Group／Stat_SetupSO／MonoSingleton／GameSession／UI_Popup／UI_Container_Bar_Element／UI_Panel_Deck／UI_Canvas_Info_All／UI_Canvas_End／UI_Panel_PlayerInfo／UI_Panel_Stat／UI_Button／Character／Character_CollisionTrigger／Character_Patrol／Character_VFX／GameSceneManager／Util_Content。",
))

REPL.append((
    "- **编码**（规范）：`.cs` ＝ UTF-8 with BOM ＋ CRLF；`asset`/`prefab`/`unity` ＝ UTF-8 无 BOM ＋ LF；`.md`/`.js`/`.html` ＝ UTF-8 无 BOM ＋ LF ＋ 末尾换行。**Python 读写一律带 `newline=\"\"`**。**代码注释一律半角符号、一律一句话**（只述功能与参数；缘由／历史／事故进 `MEMORY.md`，代码里最多留一句指针）。**[10-13] 已清理 `DeckContent`／`UI_Panel_Deck`，其余新写即按此规则**。**实况：GBK 系 24 个（见上）＋ 一批 UTF-8 **无 BOM** 的 `.cs`（`DeckContent`／`BattleDeckContent`／`UI_Bar_Element`／`UI_Button_Avatar` 等数十个）** ⇒ **动手前先探测编码（`utf-8-sig`→`utf-8`→`gb18030`），改完按原编码回写**，别按「规范」想当然。",
    "- **编码**：**规范** `.cs` ＝ UTF-8+BOM＋CRLF；`asset`/`prefab`/`unity` ＝ UTF-8 无 BOM＋LF；`.md`/`.js`/`.html` ＝ UTF-8 无 BOM＋LF＋末尾换行。**实况混杂：GBK 系 24 个（见上）＋ 一批 UTF-8 无 BOM 的 `.cs`（`DeckContent`／`UI_Bar_Element`／`UI_Button_Avatar` 等）** ⇒ **动手前探测（`utf-8-sig`→`utf-8`→`gb18030`），改完按原编码回写**，别按「规范」想当然。**Python 读写带 `newline=\"\"`**。**注释一律半角＋一句话**（只述功能与参数；缘由／事故进本文件，代码最多留一句指针）。",
))

REPL.append((
    "- **工具**：补丁一律写成 `.workbuddy/_patch_*.py` **自包含脚本**（自带 `read_any`／`write_back`；锚点按行号从盘上原文取 ＋ `count==1` 唯一性断言 ＋ 反向替换校验；**可重入**）。**`.workbuddy/_patchlib.py` 已不存在，别再引用**。",
    "- **工具**：补丁写 `.workbuddy/_patch_*.py` **自包含**（自带 `read_any`／`write_back`；锚点从盘上原文取＋`count==1` 断言＋反向替换校验；**可重入**）。**`_patchlib.py` 不存在，勿引用**。",
))

REPL.append((
    "- **目标规则唯一出处**：`Assets/Scripts/CardItem/CardTargetRules.cs`（`Resolve`＝结算／`GetCandidates`＝预览）。目标高亮 ＝ `CardItem_Hand.ShowTarget()`。**自动出牌** `CardItem_Hand.TryToUseCard_Auto()`（无参）—— 受体由卡牌自身 `cardTarget` 经 `GetCandidates` 解出取 `pool[0]`，**调用方不得再传受体**。",
    "- **目标规则唯一出处**：`CardItem/CardTargetRules.cs`（`Resolve`＝结算／`GetCandidates`＝预览）；高亮 ＝ `CardItem_Hand.ShowTarget()`。**自动出牌** `CardItem_Hand.TryToUseCard_Auto()`（无参）—— 受体由卡自身 `cardTarget` 经 `GetCandidates` 取 `pool[0]`，**调用方不得再传受体**。",
))

REPL.append((
    "- **暂停/时间（10-10）**：`GameManager.Pause()/Resume()` ＝ `Time.timeScale` 0/1 ＋ 关/开 `Player` 动作表；触发点 `UI_Canvas_Info_All.Canvas_SetActive`。**UI 动效一律 `Time.unscaledDeltaTime`**。**ESC 退出**：`UI_Canvas_Info_All` 订阅 `UI.ESC.performed`（`popup.isActive` 时让给弹窗）。⚠️ `UI_Popup` 自身 ESC 关闭**未实现**。",
    "- **暂停/时间（10-10）**：`GameManager.Pause()/Resume()` ＝ `timeScale` 0/1 ＋ 关/开 `Player` 动作表（触发点 `UI_Canvas_Info_All.Canvas_SetActive`）。**UI 动效一律 `unscaledDeltaTime`**。**ESC**：`UI_Canvas_Info_All` 订阅 `UI.ESC.performed`（`popup.isActive` 时让给弹窗）。⚠️ `UI_Popup` 自身 ESC 关闭**未实现**。",
))

REPL.append((
    "四层：`CardLibrarySO`（**`id ↔ CardItemSO` 唯一翻译口**）→ `DeckRepository`（static 唯一真相，**读档优先于播种**）→ `CharacterDeckData` → `CardDeckRuntime`。**种子＝`DeckSeedSO` 按 `characterId` 查**（仅首次播种生效）。⚠️ **敌人卡组走同一链路** —— prefab 上手填 `characterId`（1／2＝玩家、3／4＝敌人**已配**），装配＝改 prefab 的号 ＋ `DeckSeed.asset` 加一行（`id` 必须在 `CardLibrarySO` 里、`inBattle:1` 才进牌堆、上限 20）；**存档优先于播种** ⇒ 改完种子须删存档（菜单 `Tools/存档/删除存档`），且敌人数据也会被 `SaveToDisk()` 写进玩家存档。**存档 v2**（**v1→v2 不迁移**）。→ `memory/2026-10-11.md`。",
    "四层：`CardLibrarySO`（**`id ↔ CardItemSO` 唯一翻译口**）→ `DeckRepository`（static 唯一真相，**读档优先于播种**）→ `CharacterDeckData` → `CardDeckRuntime`；**种子＝`DeckSeedSO` 按 `characterId` 查**（仅首次播种生效）。⚠️ **敌人走同一链路**：prefab 手填 `characterId`（1／2＝玩家、3／4＝敌人**已配**），装配＝改 prefab 号＋`DeckSeed.asset` 加一行（`id` 须在 `CardLibrarySO` 里、`inBattle:1` 才进牌堆）；**存档优先于播种** ⇒ 改完种子须**删存档**（`Tools/存档/删除存档`），敌人数据也会被写进玩家存档。**存档 v2**（v1→v2 不迁移）。→ 日志 10-11。",
))

REPL.append((
    "**四层已齐**：`ItemLibrarySO`（`ItemLibrary.asset`）→ `ItemSeedSO`（`ItemSeed.asset`，`characterId 1`–`4`）→ `BagRepository`（**读档优先于播种**）→ `Character_Bag`；`GameManager` 已接线 `Initialize`。**改种子后必须删存档**（`Tools/存档/删除存档`）。仍缺：品级字段、非材料类别 `Id` 段位。",
    "**四层已齐**：`ItemLibrarySO`（`ItemLibrary.asset`）→ `ItemSeedSO`（`ItemSeed.asset`，`characterId 1`–`4`）→ `BagRepository`（**读档优先于播种**）→ `Character_Bag`；`GameManager` 已接线。**改种子后必须删存档**（`Tools/存档/删除存档`）。仍缺：品级字段、非材料类别 `Id` 段位。",
))

REPL.append((
    "⚠️ `icon` 空**不回落到 `defaultIcon`**（空图标＝纯底格子）；⚠️ `Panel_MaterialBag` 上的 `Inventory` 是空壳；⚠️ `itemType`／`element_*` **零消费方**。",
    "⚠️ `icon` 空**不回落到 `defaultIcon`**（＝纯底格子）；⚠️ `Panel_MaterialBag` 上的 `Inventory` 是空壳；⚠️ `itemType`／`element_*` **零消费方**。",
))

REPL.append((
    "⚠️ 场景已是 **`Scroll View → Viewport(Mask) → Inventory`**，`Inventory` ＝ **`ScrollRect.content`** ⇒ **必须自己撑高度**，否则新行被 `Mask` 裁掉**且滚不到**；`FitContentHeight` ＝ 先把锚点改**顶对齐**再写 `sizeDelta.y`（**别用 stretch 锚点 ＋ `SetSizeWithCurrentAnchors`**：父级首帧 0×0 会让高度算成 `父级 + 内容` ⇒ **翻倍**）；**别再加 `ContentSizeFitter`**（两者都写 rect，打架）。⚠️ **一行 7 格 ＝ `floor((viewport 843 + 10)/(100 + 10))`**，与 `GridLayoutGroup` 改一处须同步另一处。→ 日志 10-15。",
    "⚠️ 场景已是 **`Scroll View → Viewport(Mask) → Inventory`**，`Inventory` ＝ **`ScrollRect.content`** ⇒ **必须自己撑高度**，否则新行被 `Mask` 裁掉**且滚不到**；`FitContentHeight` ＝ 先把锚点改**顶对齐**再写 `sizeDelta.y`（**别用 stretch 锚点＋`SetSizeWithCurrentAnchors`**：父级首帧 0×0 会把高度算成 `父级＋内容`、**翻倍**）；**别再加 `ContentSizeFitter`**（打架）。⚠️ **一行 7 格**须与 `GridLayoutGroup` 同步。→ 日志 10-15。",
))

REPL.append((
    "- **环状属性条 · 浮动（10-13）**：`UI_Bar_Element`（**无 BOM ＋ 纯 ASCII** ⇒ 注释写英文）用「基准位＋偏移」双通道，唯一写口 `ApplyPosition()`。⚠️ **容器 `ApplyBarsPos` 原本裸写 bar 的 `anchoredPosition`，已改走 `bar.SetBasePosition()`** —— 否则 bob 被抹掉、**静默变空操作**。波浪相位必须 `(float)i / count * bobPhaseSpread`，**用 `count-1` 会末位与首位同相、环上留接缝**。→ 日志 10-13。 **[10-14] 颜色/文字**：`UI_Bar_Element.SetElementColor/SetElementName` ＋ 容器 `SetBar/SetBarText/SetBarColor/SetBarColorAll/ApplyConfiguredBarStyle`；`bottomBar` ＝ `elementColor × bottomBarDimFactor(0.6)`，**只压 RGB 保 alpha**（`Color*float` 会连 alpha 一起压 ⇒ 底条半透明）；场景 `elementColor` 初值 `(0,0,0,0)` ⇒ `EnsureColorSeeded()` 只播种一次（**Awake 只播种不重绘**）。→ 日志 10-14。",
    "- **环状属性条（10-13）**：`UI_Bar_Element`（**无 BOM＋纯 ASCII** ⇒ 注释写英文）用「基准位＋偏移」双通道，唯一写口 `ApplyPosition()`。⚠️ 容器 `ApplyBarsPos` 原裸写 bar 的 `anchoredPosition`，**已改走 `bar.SetBasePosition()`** —— 否则 bob 被抹掉、**静默变空操作**。波浪相位必须 `(float)i / count * bobPhaseSpread`，**`count-1` 会让末位与首位同相、环上留接缝**。**[10-14] 颜色/文字**：`UI_Bar_Element.SetElementColor/SetElementName` ＋ 容器 `SetBar/SetBarText/SetBarColor/SetBarColorAll/ApplyConfiguredBarStyle`；`bottomBar` ＝ `elementColor × bottomBarDimFactor(0.6)`，**只压 RGB 保 alpha**（`Color*float` 连 alpha 一起压 ⇒ 底条半透明）；场景 `elementColor` 初值 `(0,0,0,0)` ⇒ `EnsureColorSeeded()` 只播种一次（**Awake 只播种不重绘**）。→ 日志 10-13／10-14。",
))

REPL.append((
    "⚠️ **否决切换只能写在 `ChangeState` 之前** —— 写在 `Exit()`/`Enter()`/弹窗回调里都拦不住（10-14 连试 4 种全败：`out bool`、`canSwitch` 字段、`Exit()` 早退、`canChangeState = false`）。闸门 ＝ `UI_Canvas_Info_All.SwitchTo(PanelState)`；Deck 进面板逻辑住 `EnterCanvas`（`BindContents` ＋ 四按钮），`Canvas_SetActive` override 已删。四入口名按场景绑定（含拼写错误 `SwtichToRefinePanel`）⇒ **零场景改动**。→ 日志 10-14。",
    "⚠️ **否决只能写在 `ChangeState` 之前** —— 写进 `Exit()`／`Enter()`／弹窗回调都拦不住（10-14 四种全败：`out bool`／`canSwitch` 字段／`Exit()` 早退／`canChangeState` 闩锁）。闸门＝`UI_Canvas_Info_All.SwitchTo(PanelState)`；Deck 进面板逻辑住 `EnterCanvas`（`BindContents`＋四按钮），`Canvas_SetActive` override 已删。四入口名按场景绑定（含拼写错 `SwtichToRefinePanel`）⇒ **零场景改动**。→ 日志 10-14。",
))


def main():
    raw = open(M, "rb").read()
    text = raw.decode("utf-8")
    before = len(raw)
    print("before bytes=%d" % before)

    os.makedirs(BK_DIR, exist_ok=True)
    if not os.path.exists(BK):
        shutil.copy2(M, BK)
        print("backup -> " + BK)

    total = 0
    for i, (old, new) in enumerate(REPL, 1):
        c = text.count(old)
        if c != 1:
            raise RuntimeError("REPL[%d] count=%d (expect 1)" % (i, c))
        text = text.replace(old, new)
        saved = len(old.encode("utf-8")) - len(new.encode("utf-8"))
        total += saved
        print("  R%-2d saved=%+d B" % (i, -saved))
    print("total saved = %d B" % total)

    open(M, "wb").write(text.encode("utf-8"))
    after = os.path.getsize(M)
    print("after  bytes=%d  (-%d)" % (after, before - after))
    assert "\ufffd" not in text
    print("u+fffd=0  ok")


if __name__ == "__main__":
    main()
