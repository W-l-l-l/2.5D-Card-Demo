# -*- coding: utf-8 -*-
"""Append today's work log (LF / UTF-8 no BOM) and one index bullet into MEMORY.md."""
import os

MEM = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory"
LOG = os.path.join(MEM, "2026-10-15.md")
IDX = os.path.join(MEM, "MEMORY.md")

ENTRY = """
## Tooltip 跟随鼠标 — 锚点改左上角后重写定位（19:40）

用户把 `Canvas_Info_All` 下 `Tooltip` 的锚点/pivot 改成**左上角**（`SampleScene.unity:12359-12363`：`anchorMin=anchorMax=(0,1)`、`pivot=(0,1)`；`sizeDelta=(0,0)` 由同物体 `ContentSizeFitter` 驱动；父级**就是** `Canvas_Info_All` 自己的 Canvas RectTransform，Overlay + ConstantPixelSize）。原 `Tooltip.UpdateTooltipPosition` 把 `ScreenPointToLocalPointInRectangle` 返回的**父级本地坐标**直接当 `anchoredPosition` 用 —— 只在「中心锚点 + 父级 pivot 中心」时才成立；改锚点后整体错位（1080p 下偏 `(-W/2, +H/2)`），夹取逻辑（拿 `canvasRt.sizeDelta/2` 当半屏）也一并失效。

**改法**（`Tooltip.cs:58-112` 整段重写，锚点/pivot 无关）：
1. `LayoutRebuilder.ForceRebuildLayoutImmediate(rect)` 后取 **`rect.rect.size`**（不用 `sizeDelta`，锚点一拉伸它就不是尺寸了）；
2. 用 `parentRt.rect` 当可视区，目标量换成**矩形左下角**（`pivotTarget - pivot*size`）；
3. 贴边**翻转**（右→左、下→上，间隙 = `max(abs(offset), edgePadding)`）＋兜底 `Mathf.Clamp`；
4. `anchoredPosition = pivotLocal - anchorRef`，其中 `anchorRef = Lerp((anchorMin-pp)*parentSize, (anchorMax-pp)*parentSize, pivot)` —— 兼容拉伸锚点。

新增字段：`offsetX=12` / `offsetY=-12`（**两个独立可见 float**，取代原 `Vector2`；本地坐标 y 向上为正）/ `flipOnOverflow=true` / `edgePadding=8`。删掉 `Canvas.ForceUpdateCanvases()` 与硬编码 `(120,-60)`。

**顺带（`Item.cs`）**：悬停显隐改走 `SetVisible(true/false)` —— 原 `OnPointerExit` 用 `(1999,1999)` 把 tooltip「停」到屏幕外，加了夹取后会被拉回屏幕内；`Update()` 补 `itemTooltip != null` 判空；`OnPointerEnter` 在 `SetVisible(true)` 后**立刻摆一次位**，否则会先按上个格子留下的旧坐标闪一帧。

**踩坑（新）**：**类名与要用的特性同名时不能写简写特性名** —— 本类就叫 `Tooltip`，`[Tooltip(...)]` 会解析到本类而报 CS0616，故 `Tooltip.cs` 内一律写 `[UnityEngine.Tooltip("...")]`。

验证：备份 vs 现盘逐行 diff（`Tooltip.cs` 删 37 增 54、`Item.cs` 删 5 增 7，全部落在目标区间，无意外改动）；编码零漂移（`Tooltip.cs` = **UTF-8 带 BOM** 未丢、`Item.cs` = UTF-8 无 BOM；全 CRLF 无裸 LF）；U+FFFD=0；剥离 `//` 后括号 44/44 与 16/16；复跑全 skip。备份 `D:\\UNproject\\_wb_backup_20261015\\fix_tooltip\\`。
"""

IDX_OLD = "- **当前阶段**：前期 Demo。"
IDX_NEW = ("- **Tooltip 跟随鼠标（10-15）**：`Tooltip.UpdateTooltipPosition` 已**锚点/pivot 无关**"
           "（按 `anchorMin/Max`＋`pivot`＋父级 `rect` 反解），四个旋钮 `offsetX`／`offsetY`／"
           "`flipOnOverflow`／`edgePadding`；尺寸必须取 **`rect.rect.size`**。⚠️ 类名就叫 `Tooltip` ⇒ "
           "只能写 `[UnityEngine.Tooltip(...)]`（写 `[Tooltip]` 报 CS0616）。悬停显隐用 `SetVisible()`，"
           "**别再「停车到屏幕外」**（会被边界夹取拉回来）。\n"
           "- **当前阶段**：前期 Demo。")


def read(p):
    raw = open(p, "rb").read()
    assert raw[:3] != b"\xef\xbb\xbf", "unexpected BOM in " + p
    t = raw.decode("utf-8")
    assert t.replace("\r\n", "").count("\n") == t.count("\n"), "has CRLF: " + p
    return t


def write(p, t):
    open(p, "wb").write(t.encode("utf-8"))


# ---- daily log (append only) ----
t = read(LOG)
if "## Tooltip 跟随鼠标" not in t:
    if not t.endswith("\n"):
        t += "\n"
    t += ENTRY
    write(LOG, t)
    print("log     appended -> 2026-10-15.md  (%d bytes)" % len(t.encode("utf-8")))
else:
    print("log     already has the section, skipped")

# ---- index bullet ----
t = read(IDX)
if "Tooltip 跟随鼠标（10-15）" in t:
    print("index   already has the bullet, skipped")
else:
    n = t.count(IDX_OLD)
    assert n == 1, "index anchor count=%d" % n
    t = t.replace(IDX_OLD, IDX_NEW)
    write(IDX, t)
    print("index   inserted bullet -> MEMORY.md  (%d bytes)" % len(t.encode("utf-8")))

for p in (LOG, IDX):
    d = open(p, "rb").read()
    print("check   %-16s bytes=%-6d bom=%s crlf=%d u+fffd=%d" % (
        os.path.basename(p), len(d), d[:3] == b"\xef\xbb\xbf", d.count(b"\r\n"), d.decode("utf-8").count("\ufffd")))
