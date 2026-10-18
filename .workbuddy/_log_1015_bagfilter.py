# -*- coding: utf-8 -*-
"""Append today's log and add one compact index bullet to MEMORY.md."""
import os

MEM = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory"
P_MEM = os.path.join(MEM, "MEMORY.md")
P_LOG = os.path.join(MEM, "2026-10-15.md")


def read(p):
    return open(p, "rb").read().decode("utf-8")


def write(p, t):
    open(p, "wb").write(t.encode("utf-8"))


# ---------------------------------------------------------------- daily log
LOG_ADD = """
## 背包筛选（10-15 晚）

按 `Container_Button` 下的 5 个按钮筛选背包物品。

- 按钮映射（子物体顺序）：`Button`＝所有物品、`Button (1)`＝消耗品、`Button (2)`＝材料、`Button (3)`＝任务道具、`Button (4)`＝装备。**全库 `m_MethodName` 零命中** ⇒ 场景里没有任何 UnityEvent 持久化监听，`onClick` 必须脚本 `AddListener`。
- `Inventory`：加 `ItemType? filter`（null＝全部，**运行时态不序列化**）＋ `List<ItemRuntime> shown` ＋ `int visibleCount`；唯一入口 `SetFilter(ItemType?)` / `ShowAll()`；`Init` → `Rebuild()`，**筛选态在多次 Init 之间保留**（切角色不重置，用户选定）。
- 缩行用 **`SetActive(false)` 不用 `Destroy`** —— 场景里那 42 个格子是烘焙资产，销毁后只能靠 `SlotPrefab` 重建、样子不一致；`SetActive` 可逆，`GridLayoutGroup` 会自动跳过 inactive 子物体重排。新增 `minRows`(1)＝筛后至少保留几行。
- ⚠️ `RowCount()` 改成按 `visibleCount` 算（高度用），而 `EnsureEnoughSlots` 里的 `maxRows` 上限必须改看新加的 **`PhysicalRowCount()`**（已建格数）—— 否则上限判定读到的是「当前显示行数」，补行会被误拦/误放。
- 新增 `UI_Container_Button`（用户自建空壳，填充）：`List<FilterEntry>{label, showAll, type}` 按子物体顺序对齐；高亮**只改 `Image.color`**（与 `Button` 的 ColorTint 走 CanvasRenderer，**相乘不冲突**）。
- ⚠️ `Container_Button` 与 `Inventory` 是**叔侄**（同在 `Panel_Detail` 下）⇒ **`GetComponentInParent<Inventory>()` 找不到**，用 `transform.parent.GetComponentInChildren<Inventory>(true)`，并保留 Inspector 显式引用优先。
- 验收前提：现存 5 个道具**全是 `Material`**、`icon` 全 `{fileID: 0}`、`Item.cs:46` 对 `Count==1` 不写数字 ⇒ 点「消耗品/任务道具/装备」必空屏，且「空结果」与「有结果但没图标」**在屏幕上长得一样**。

**踩坑**：① 补丁脚本 `backup()` 无条件拷贝 ⇒ 第三次复跑把备份覆写成了改后内容，**备份失去回滚价值**；改成**不覆盖**（首次才拷），并用「反向替换 + 已知 pre-image md5 断言」重建基线（`Inventory.cs` 5059 B / `dd9a159f438aea90c0b5c04328588d60` 逐字节吻合）。② `read_any` 返回原文 CRLF 而锚点按 LF 写 ⇒ 锚点全不匹配；必须**归一化成 LF 再匹配**。③ ⚠️ **Python 三引号里的 `\\"` 落到 C# 会变成裸 `"`** ⇒ `Debug.LogWarning($"...子物体 "{child.name}" ...")` 把字符串截断，**编译报错**；改用中文引号「」。**加了一道「逐行双引号奇偶」体检才抓到**。④ 末步改的文本落进前步的 `new` 里 ⇒ 幂等判定失效，`apply()` 加独立 `marker` 参数。

**验证**：`Inventory.cs` 5059→7474 B、`UI_Container_Button.cs` 80→4528 B；备份 vs 现盘逐行 diff（删 10 增 71 / 删 0 增 115，全是目标区间）；UTF-8 无 BOM、纯 CRLF、U+FFFD=0；剥离 `//` 后括号 28/28 与 17/17；7 步复跑全 skip。备份 `D:\\UNproject\\_wb_backup_20261015\\fix_bagfilter\\`（已恢复为真实 pre-image）。
"""

text = read(P_LOG)
if "## 背包筛选（10-15 晚）" not in text:
    if not text.endswith("\n"):
        text += "\n"
    write(P_LOG, text + LOG_ADD)
    print("log appended, bytes ->", len(read(P_LOG).encode("utf-8")))
else:
    print("log already has this section, skip")

# ---------------------------------------------------------------- MEMORY.md
mem = read(P_MEM)
before = len(mem.encode("utf-8"))

stale = "`Init` 里先 `EnsureEnoughSlots(items.Count)`。"
if stale in mem:
    mem = mem.replace(stale, "")
    print("trimmed stale clause in MEMORY.md")

BULLET = ("\n- **背包筛选（10-15）**：`Inventory` 加 `ItemType? filter`（null＝全部，运行时态）＋ `visibleCount`；"
          "唯一入口 `SetFilter/ShowAll`，`Init`→`Rebuild()` 且**保留筛选态**；缩行用 **`SetActive` 不用 `Destroy`**"
          "（42 格是烘焙资产），`minRows`(1)；行数一律按 `visibleCount`，`maxRows` 上限看 `PhysicalRowCount()`。"
          "`UI_Container_Button`（挂 `Container_Button`）按**子物体顺序**映射 `FilterEntry{showAll,type}`，"
          "`onClick` 走脚本 `AddListener`，高亮只改 `Image.color`；"
          "⚠️ 与 `Inventory` 是**叔侄** ⇒ `GetComponentInParent` 找不到。→ 日志 10-15。")

marker = "- **背包筛选（10-15）**"
if marker not in mem:
    anchor = "- **背包格子 · 溢出补行（10-15）**"
    idx = mem.find(anchor)
    end = mem.find("\n", idx)
    mem = mem[:end] + BULLET + mem[end:]
    write(P_MEM, mem)
    print("MEMORY.md bullet inserted")
else:
    print("MEMORY.md already has this bullet, skip")

after = len(read(P_MEM).encode("utf-8"))
print("MEMORY.md bytes: %d -> %d" % (before, after))
