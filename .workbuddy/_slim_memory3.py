# -*- coding: utf-8 -*-
"""Slim MEMORY.md: wording compression only, no fact removed. bakes exact anchors."""
import os

P = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\MEMORY.md"

EDITS = [
    ("版本号",
     "第三十八版（2026-10-15）",
     "第三十九版（2026-10-15）"),

    ("指针表行",
     "| 卡组面板跨面板移动 / 清空 / 编辑态退出（①~⑥ 铁律） | `卡组面板移动铁律.md` |",
     "| 卡组面板移动／清空／编辑态退出铁律 | `卡组面板移动铁律.md` |"),

    ("铁律⑫尾",
     "此类 bug 只有「备份 vs 现盘**逐行 diff**」抓得到 ⇒ **改完必跑 diff**，编码探针＋括号配平不够。",
     "此类 bug 只有「备份 vs 现盘**逐行 diff**」抓得到 ⇒ **改完必跑 diff**。"),

    ("卡组删档重复",
     "；**存档优先于播种** ⇒ 改完种子须**删存档**（`Tools/存档/删除存档`），敌人数据也会被写进玩家存档。",
     "；**存档优先于播种** ⇒ 敌人数据也会被写进玩家存档。"),

    ("背包格子数",
     "⚠️ **背包格子数 ＝ 场景 `Inventory` 的子物体数**",
     "⚠️ **格子数 ＝ 场景 `Inventory` 子物体数**"),

    ("背包 AddSlot",
     "运行时新建格子**必须自己 `slots.Add`**，否则**静默白加**（`Instantiate(SlotPrefab,transform)` 正是）。",
     "新建格子**必须自己 `slots.Add`**，否则**静默白加**。"),

    ("环状属性条 API",
     "**[10-14] 颜色/文字**：`UI_Bar_Element.SetElementColor/SetElementName` ＋ 容器 `SetBar/SetBarText/SetBarColor/SetBarColorAll/ApplyConfiguredBarStyle`；",
     "**[10-14] 颜色/文字**：bar／容器各有 `SetElementColor/SetElementName`、`SetBar/SetBarText/SetBarColor(All)/ApplyConfiguredBarStyle`；"),

    ("卡组面板长文",
     "四条链路的**完整铁律与流程已拆到配套长文** → `卡组面板移动铁律.md`（含**不可回退的 ①~⑥**、`RectTweenBase` 世界坐标通道、`RebindContent` 新规、清空卡组的**幽灵卡**成因、退出编辑的四入口闸门、出战数文本的**面板级**事件）。**本文件不再重复，勿在此加长。**",
     "四条链路**已整体拆到配套长文** → `卡组面板移动铁律.md`（含**不可回退的 ①~⑥**、`RectTweenBase` 世界坐标通道、`RebindContent` 新规、清空卡组的**幽灵卡**成因、退出编辑四入口闸门、出战数文本的**面板级**事件）。**勿在此加长。**"),

    ("Info 四败详单",
     "写进 `Exit()`／`Enter()`／弹窗回调都拦不住（10-14 四种全败：`out bool`／`canSwitch` 字段／`Exit()` 早退／`canChangeState` 闩锁）。",
     "写进 `Exit()`／`Enter()`／弹窗回调都拦不住（10-14 四种写法全败）。"),

    ("Tooltip 条",
     "- **Tooltip 跟随鼠标（10-15）**：`Tooltip.UpdateTooltipPosition` 已**锚点/pivot 无关**（按 `anchorMin/Max`＋`pivot`＋父级 `rect` 反解），四个旋钮 `offsetX`／`offsetY`／`flipOnOverflow`／`edgePadding`；尺寸必须取 **`rect.rect.size`**。⚠️ 类名就叫 `Tooltip` ⇒ 只能写 `[UnityEngine.Tooltip(...)]`（写 `[Tooltip]` 报 CS0616）。悬停显隐用 `SetVisible()`，**别再「停车到屏幕外」**（会被边界夹取拉回来）。",
     "- **Tooltip 跟随鼠标（10-15）**：`UpdateTooltipPosition` 已**锚点/pivot 无关**（按 `anchorMin/Max`＋`pivot`＋父级 `rect` 反解），旋钮 `offsetX/offsetY/flipOnOverflow/edgePadding`；尺寸取 **`rect.rect.size`**。⚠️ 本类名就叫 `Tooltip` ⇒ 只能写 **`[UnityEngine.Tooltip(...)]`**（写 `[Tooltip]` 报 CS0616）。悬停显隐用 `SetVisible()`，**别再「停车到屏幕外」**。"),
]


def main():
    raw = open(P, "rb").read()
    assert raw[:3] != b"\xef\xbb\xbf", "MEMORY.md unexpectedly has BOM"
    t = raw.decode("utf-8")
    before = len(raw)
    print("before %d bytes" % before)

    for name, old, new in EDITS:
        n = t.count(old)
        if n == 0 and t.count(new) == 1:
            print("  skip  %-18s (已压缩)" % name)
            continue
        assert n == 1, "anchor %s count=%d" % (name, n)
        t = t.replace(old, new)
        print("  ok    %-18s -%d B" % (name, len(old.encode("utf-8")) - len(new.encode("utf-8"))))

    open(P, "wb").write(t.encode("utf-8"))
    data = open(P, "rb").read()
    print("after  %d bytes (saved %d)" % (len(data), before - len(data)))
    print("check  bom=%s crlf=%d u+fffd=%d" % (
        data[:3] == b"\xef\xbb\xbf", data.count(b"\r\n"), t.count("\ufffd")))
    print("check  铁律条数=%d  表格行=%d  bullet=%d" % (
        sum(t.count(c) for c in "①②③④⑤⑥⑦⑧⑨⑩⑪⑫⑬⑭⑮⑯⑰⑱"),
        sum(1 for l in t.split("\n") if l.startswith("|")),
        sum(1 for l in t.split("\n") if l.startswith("- "))))


if __name__ == "__main__":
    main()
