# -*- coding: utf-8 -*-
"""Append 2026-10-14 log sections before the trailing AI note. Reentrant."""
import sys

P = r"C:\Users\LEGION\Desktop\开发文档\.workbuddy\memory\2026-10-14.md"
MARK = "## 环状属性条颜色全透明的根因（alpha = 0）"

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
print("[probe] enc=%s bom=%s eol=%s bytes=%d" % (enc, bom, repr(eol), len(raw)))

if MARK in txt:
    print("[skip] already appended")
    sys.exit(0)

NOTE = "（注：部分内容可能由 AI 生成）"
idx = txt.rfind(NOTE)
if idx < 0:
    print("[FAIL] trailing note not found")
    sys.exit(2)

add = """## 环状属性条颜色全透明的根因（alpha = 0）

用户报「bar 颜色是黑色、字也不显示」。**不是渲染问题，是数据问题：整套颜色（5 个元素的 `elementColor` ＋ 容器
`barColors[5]`）的 alpha 全是 0**，`ApplyElementColor()` 忠实地把 a=0 写进 TopBar、ButtonBar(×0.6) 和 TMP 名字 ⇒
全部 alpha 0 ⇒ 不可见；Inspector 里 A=0 的色块看上去就是黑的。

**盘上铁证**（`SampleScene.unity`，已存盘 ⇒ 原 TopBar 白/ButtonBar 金**已被覆盖，回不去了**）：

| 行 | 内容 |
|---|---|
| `:2141 / :3382 / :5099 / :7859 / :13592` | 5 个 `elementColor`，RGB 各异（火/水/金/土/木），**全 a: 0** |
| `:6206-6211` | 容器 `barColors` 5 条，**全 a: 0**；`:6212 applyOnStart: 1` |
| `:3440` | 某 Image `m_Color` ＝ 火元素 `elementColor` 原样（含 a:0）⇒ 证明 `topBarImage.color = elementColor` 已执行过 |
| `:2446` | `0.723×0.6 / 0.683×0.6 / 0.216×0.6` 每一位都对 ⇒ 就是金元素的 ButtonBar |
| `:190` | `m_fontColor` ＝ 土元素色 ＋ a:0 ⇒ **文字就是这么消失的** |

**⚠️ 排查时别误伤**：场景里另有 **15 处 `m_Color: {r:1,g:1,b:1,a:0}`**，那是**故意做的透明 raycast 挡板**，与本 bug 无关。

**代码侧的三个帮凶**（`UI_Bar_Element.cs`）：

1. `:101` `if (elementColor.a <= 0f && topBarImage != null) elementColor = topBarImage.color;` —— 把 **`a == 0` 当
   「未设置」哨兵**。用户选的色 A 恰好是 0 ⇒ 每次应用前 RGB 先被 TopBar 当前色替换；跑过一轮后 TopBar 自己也是 a=0，
   **哨兵再也修不回来**。
2. `:42/:94` `colorSeeded` 置 true 后永久 return，**没有重新播种入口**。
3. `:83` `ElementName.color = elementColor` ⇒ 文字注定跟着一起透明。
4. `UI_Container_Bar_Element.cs:48-52` `Start()` 里 `ApplyConfiguredBarStyle()` **没被 `applyOnStart` 包住**（死字段），
   a=0 的 `barColors` 会无条件再覆盖一遍。

**修法**：① 数据层 —— 5 个 `elementColor` 与 `barColors[5]` 的 **A 全改 1**，再 `ContextMenu → Apply Bar Colors And Texts`
重画（TopBar 白/ButtonBar 金已丢，靠这次重画重建）。② 代码层 —— `SetElementColor` 开头补 `if (color.a <= 0f) color.a = 1f;`
（**只补 A、保 RGB**，否则 `(0,0,0,0)` 会被补成纯黑不透明）；写 TMP 时用 `new Color(c.r,c.g,c.b,1f)`；把 `a<=0` 哨兵换成
显式序列化 bool；`Start()` 补 `if (applyOnStart)`。**尚未落盘**。

## UI_Panel_CultivateDetail：向左弹性平移

**落盘**：`Assets/Scripts/World/UI/UI_Panel_CultivateDetail.cs`（357 → 982 B，UTF-8 无 BOM ＋ CRLF）。

- 贴用户的 `UI_Button.cs` 写法：`[Header] originalPos / targetPos` ＋ `offset_x`，`Awake` 采原点，方法里
  `targetPos = originalPos + delta` → `tween.SetTargetPositionElastic(targetPos)`。
- `MoveToLeft()` ＝ `originalPos + new Vector2(-Mathf.Abs(offset_x), 0f)`（**幂等**：连点不会累加）；
  `MoveToOrigin()` ＝ `tween.SetTargetPositionElastic(originalPos)`。
- ⚠️ **不抄 `UI_Button.Awake` 的 `rect.localPosition`**：`RectTweenBase` 全程读写 **`anchoredPosition`**，两者只有
  「锚点参考点 ＝ 父级 pivot」时才相等，面板（居中/stretch 锚点）会差一段父级 pivot ⇒ 用 `anchoredPosition`。
- `RectTweenBase.rect` 是 `protected` 且本类非其子类 ⇒ **拿不到当前位置**，必须本地 `GetComponent<RectTransform>()` 自持。
- 参数在 `RectTweenBase` 组件上调：面板建议 `elasticApproachTime` 0.25~0.4、`elasticOvershoot` 40~80（默认 0.12s / 20px 是给按钮调的）。
- ⚠️ **该脚本目前未挂到任何场景/预制体**（全 `Assets` 搜 `UI_Panel_CultivateDetail` 只命中 .cs 本身）⇒ 要挂上并确保同物体有 `RectTweenBase`。
- 编码提醒：`UI_Button.cs` 是 **GB18030**（读出来中文乱码），`UI_Panel_CultivateDetail.cs` 是 **UTF-8 无 BOM**，两者不能混。

**验证**：编码回归（无 BOM、U+FFFD ＝ 0、CRLF 34 无裸 LF、末行换行）、剥离 `//` 后括号 4/4、md5
`3d54f1775f25c7685629ed86fbfbda38`、复跑幂等（skip）。**备份**：`D:\\UNproject\\_wb_backup_20261014\\fix_cultivatedetail\\`。

"""

new = txt[:idx] + add.replace("\n", eol) + txt[idx:]
data = new.encode("utf-8" if enc == "utf-8-sig" else enc)
if bom:
    data = b"\xef\xbb\xbf" + data
open(P, "wb").write(data)

chk = open(P, "rb").read().decode(enc)
print("[verify] bytes=%d u+fffd=%d has_mark=%s" % (len(chk), chk.count("\ufffd"), MARK in chk))
print("[done]")
