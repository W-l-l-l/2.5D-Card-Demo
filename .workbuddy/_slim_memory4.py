# -*- coding: utf-8 -*-
"""
Slim MEMORY.md: merge the two overlapping backpack bullets into one compact index line,
moving the detail into the companion long-form doc (工程实况与P0.md).
"""
import os

MEM = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory"
P_MEM = os.path.join(MEM, "MEMORY.md")
P_P0 = os.path.join(MEM, "工程实况与P0.md")


def read(p):
    return open(p, "rb").read().decode("utf-8")


def write(p, t):
    open(p, "wb").write(t.encode("utf-8"))


# ------------------------------------------------------------------ long doc
P0_ADD = """
## 背包格子与筛选（10-15）

**格子装配**（`Assets/Scripts/Inventory/Inventory.cs`）

- ⚠️ **`Awake` 只扫一次子物体** ⇒ 运行时新建格子**必须自己 `slots.Add`**，否则**静默白加**（拿不到物品、也永不刷新）。
- 字段：`slotsPerRow`(7)／`maxRows`(0＝不限)／`minRows`(1)；方法：`EnsureEnoughSlots`／`AddRow`／`AddSlot`／`ApplySlotCount`／`SyncLayout`／`FitContentHeight`／`RowCount`／`PhysicalRowCount`。
- ⚠️ 场景层级已是 **`Scroll View → Viewport(Mask) → Inventory`**，`Inventory` ＝ **`ScrollRect.content`** ⇒ **必须自己撑高度**，否则新行被 `Mask` 裁掉**且滚不到**。
- `FitContentHeight` ＝ 先把锚点改**顶对齐**（`anchorMin=(0,1)`／`anchorMax=(1,1)`／`pivot=(0.5,1)`）再写 `sizeDelta.y`。**别用 stretch 锚点＋`SetSizeWithCurrentAnchors`** —— 父级首帧 0×0 会把高度算成 `父级＋内容`、**翻倍**。**别再加 `ContentSizeFitter`**（与该方法写同一个 rect，打架）。
- **一行 7 格**须与 `GridLayoutGroup` 同步（cell 100×100、spacing 10×10、`ChildAlignment: UpperCenter`）。
- 缩行用 **`SetActive(false)` 而不是 `Destroy`** —— 场景里那批格子是烘焙资产，销毁后只能靠 `SlotPrefab` 重建、外观不再一致；`SetActive` 可逆，`GridLayoutGroup` 会自动跳过 inactive 子物体重排。
- ⚠️ **行数有两套口径别混**：`RowCount()` 按 `visibleCount`（**布局高度**用），`PhysicalRowCount()` 按 `slots.Count`（**`maxRows` 补行上限**用）。

**筛选**（按 `Container_Button` 下 5 个按钮筛物品类型）

- 按钮映射（子物体顺序）：`Button`＝所有物品、`Button (1)`＝消耗品、`Button (2)`＝材料、`Button (3)`＝任务道具、`Button (4)`＝装备。⚠️ **全库 `m_MethodName` 零命中** ⇒ 这个工程从不靠 Inspector 拖事件，`onClick` 一律脚本 `AddListener`。
- `Inventory`：`ItemType? filter`（null＝全部，**运行时态不序列化**）＋ `List<ItemRuntime> shown` ＋ `int visibleCount`；唯一入口 `SetFilter(ItemType?)`／`ShowAll()`；`Init` → `Rebuild()`，**筛选态在多次 `Init` 之间保留**（切角色不重置）。
- `UI_Container_Button`（用户自建，挂 `Container_Button`）：`List<FilterEntry>{label, showAll, type}` 按子物体顺序对齐；高亮**只改 `Image.color`** —— `Button` 的 ColorTint 走 `CanvasRenderer`，与 `Image.color` 是**相乘**关系，不冲突。
- ⚠️ `Container_Button` 与 `Inventory` 是**叔侄**（同在 `Panel_Detail` 下）⇒ **`GetComponentInParent<Inventory>()` 找不到**；用 `transform.parent.GetComponentInChildren<Inventory>(true)`，Inspector 显式引用优先。
- 验收前提：现存 5 个道具**全是 `Material`**、`icon` 全 `{fileID: 0}`、`Item.cs:46` 对 `Count==1` 不写数字 ⇒ 点「消耗品／任务道具／装备」**必空屏**，且「空结果」与「有结果但没图标」**在屏幕上长得一样**，验收时要靠 `Debug.Log` 区分。

**踩坑（10-15 晚）**

① 补丁脚本 `backup()` 无条件拷贝 ⇒ 第三次复跑把备份覆写成改后内容，**备份失去回滚价值**；改成**不覆盖**（首次才拷），并用「**反向替换 + 已知 pre-image md5 断言**」重建基线（`Inventory.cs` 5059 B／`dd9a159f438aea90c0b5c04328588d60` 逐字节吻合）。
② `read_any` 返回原文 CRLF 而锚点按 LF 写 ⇒ 锚点全不匹配；必须**归一化成 LF 再匹配**，回写时再转回。
③ ⚠️ **Python 三引号里的 `\\"` 落到 C# 会变成裸 `"`** ⇒ `Debug.LogWarning($"...子物体 "{child.name}" ...")` 把字符串截断、**编译报错**；改用中文引号「」。**靠新加的「逐行双引号奇偶」体检才抓到**（括号配平和编码探测都测不出）。
④ 末步改的文本落进前步的 `new` 里 ⇒ 幂等判定失效；`apply()` 加独立 `marker` 参数。
"""

t = read(P_P0)
if "## 背包格子与筛选（10-15）" not in t:
    if not t.endswith("\n"):
        t += "\n"
    write(P_P0, t + P0_ADD)
    print("工程实况与P0.md appended -> %d B" % len(read(P_P0).encode("utf-8")))
else:
    print("工程实况与P0.md already has the section, skip")

# ------------------------------------------------------------------ MEMORY.md
mem = read(P_MEM)
before = len(mem.encode("utf-8"))
lines = mem.split("\n")

i_grid = next((i for i, l in enumerate(lines) if l.startswith("- **背包格子 · 溢出补行（10-15）**")), -1)
i_filt = next((i for i, l in enumerate(lines) if l.startswith("- **背包筛选（10-15）**")), -1)
assert i_grid >= 0 and i_filt == i_grid + 1, "backpack bullets not adjacent: %d / %d" % (i_grid, i_filt)

MERGED = ("- **背包格子／筛选（10-15）**：⚠️ **`Awake` 只扫一次子物体** ⇒ 新建格子**必须自己 `slots.Add`**。"
          "`slotsPerRow`(7)／`maxRows`(0)／`minRows`(1)；`Inventory` ＝ **`ScrollRect.content`** ⇒ **必须自己撑高度**"
          "（顶对齐＋写 `sizeDelta.y`，**别用 stretch＋`SetSizeWithCurrentAnchors`**、**别加 `ContentSizeFitter`**）。"
          "筛选：`ItemType? filter`（null＝全部）＋ `visibleCount`，入口 `SetFilter/ShowAll`，`Init`→`Rebuild()` 且**保留筛选态**；"
          "**缩行用 `SetActive` 不用 `Destroy`**（格子是烘焙资产）。`UI_Container_Button` 按子物体顺序映射 `FilterEntry{showAll,type}`，"
          "⚠️ 与 `Inventory` 是**叔侄** ⇒ `GetComponentInParent` 找不到。→ `工程实况与P0.md` §背包格子与筛选、日志 10-15。")

lines[i_grid:i_filt + 1] = [MERGED]
write(P_MEM, "\n".join(lines))
after = len(read(P_MEM).encode("utf-8"))
print("MEMORY.md bytes: %d -> %d (saved %d)" % (before, after, before - after))

# integrity
d = open(P_MEM, "rb").read()
tt = d.decode("utf-8")
print("crlf=%d bareLF=%d bom=%s u+fffd=%d" % (d.count(b"\r\n"), d.replace(b"\r\n", b"").count(b"\n"),
                                              d[:3] == b"\xef\xbb\xbf", tt.count("\ufffd")))
