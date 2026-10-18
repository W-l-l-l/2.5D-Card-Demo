# -*- coding: utf-8 -*-
"""
Patch: bag item filter (ItemType) + shrink rows, and fill UI_Container_Button.

Reentrant: a step is skipped when its `new` text is already present.
"""
import os
import shutil
import hashlib

ROOT = r"D:\UNproject\2.5D Card Demo"
BACKUP = r"D:\UNproject\_wb_backup_20261015\fix_bagfilter"

P_INV = os.path.join(ROOT, r"Assets\Scripts\Inventory\Inventory.cs")
P_UCB = os.path.join(ROOT, r"Assets\Scripts\World\UI\UI_Container_Button.cs")

LOG = []


def log(msg):
    print(msg)
    LOG.append(msg)


def probe(raw):
    if raw.startswith(b"\xef\xbb\xbf"):
        return "utf-8-sig"
    try:
        raw.decode("utf-8")
        return "utf-8"
    except UnicodeDecodeError:
        return "gb18030"


def read_any(p):
    raw = open(p, "rb").read()
    enc = probe(raw)
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = raw.decode(enc)          # utf-8-sig already strips BOM: never strip again
    crlf = text.count("\r\n")
    bare = text.replace("\r\n", "").count("\n")
    if crlf and bare:
        raise RuntimeError("mixed EOL in " + p)
    eol = "\r\n" if crlf else "\n"
    return raw, enc, bom, eol, text.replace("\r\n", "\n")   # normalise to LF for matching


def write_back(p, enc, bom, eol, text):
    if eol != "\n":
        text = text.replace("\n", eol)
    out = text.encode("utf-8")
    if bom:
        out = b"\xef\xbb\xbf" + out
    open(p, "wb").write(out)


def backup(p):
    """Non-clobbering: keep the FIRST copy seen, so re-runs cannot overwrite the baseline."""
    if not os.path.isdir(BACKUP):
        os.makedirs(BACKUP)
    dst = os.path.join(BACKUP, os.path.basename(p))
    if not os.path.exists(dst):
        shutil.copy2(p, dst)
    return dst


# ---------------------------------------------------------------- Inventory.cs

INV_FIELDS_OLD = """    [Tooltip("最多铺几行，0 表示不限制")]
    [SerializeField] private int maxRows = 0;

    private GridLayoutGroup grid;
"""

INV_FIELDS_NEW = """    [Tooltip("最多铺几行，0 表示不限制")]
    [SerializeField] private int maxRows = 0;

    [Tooltip("筛选后至少保留几行，0 表示允许整块清空")]
    [SerializeField] private int minRows = 1;

    private GridLayoutGroup grid;

    private ItemType? filter;                                        // null = 全部，运行时态不序列化
    private readonly List<ItemRuntime> shown = new List<ItemRuntime>();
    private int visibleCount;                                        // 当前实际显示的格子数
"""

INV_INIT_OLD = """        items = new List<ItemRuntime>(owner.bag.items);

        EnsureEnoughSlots(items.Count);     // 物品比格子多就先补整行
        SyncLayout();                       // content 高度对齐行数，ScrollRect 才滚得到新行

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null) continue;
            if (i < items.Count) slots[i].Init(items[i], tooltip);
            else slots[i].Init(null, tooltip);
        }
        RefreshAllItems();

    }
"""

INV_INIT_NEW = """        items = new List<ItemRuntime>(owner.bag.items);

        // 筛选状态在多次 Init 之间保留，切角色回来还停在同一个页签
        Rebuild();
    }

    /// <summary>当前筛选的物品类型，null 表示显示全部。</summary>
    public ItemType? Filter => filter;

    /// <summary>筛选的唯一入口。传 null 表示显示全部。</summary>
    public void SetFilter(ItemType? type)
    {
        filter = type;
        Rebuild();
    }

    /// <summary>显示全部物品。</summary>
    public void ShowAll() => SetFilter(null);

    /// <summary>按当前筛选条件重算要显示的物品，并重排格子。</summary>
    private void Rebuild()
    {
        shown.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            ItemRuntime it = items[i];
            if (it == null || it.itemSO == null) continue;
            if (filter.HasValue && it.itemSO.itemType != filter.Value) continue;
            shown.Add(it);
        }

        ApplySlotCount();

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null) continue;
            slots[i].Init(i < shown.Count ? shown[i] : null, tooltip);
        }
    }

    /// <summary>把「要显示几格」落到 slots 上：不足就补行，多余就隐藏。幂等。</summary>
    private void ApplySlotCount()
    {
        if (slotsPerRow <= 0)
        {
            Debug.LogError("[Inventory] slotsPerRow 必须大于 0，无法重排格子");
            return;
        }

        int rows = Mathf.Max(minRows, Mathf.CeilToInt(shown.Count / (float)slotsPerRow));
        if (maxRows > 0) rows = Mathf.Min(rows, maxRows);

        EnsureEnoughSlots(rows * slotsPerRow);                      // 只增
        visibleCount = Mathf.Min(rows * slotsPerRow, slots.Count);  // 只减，AddSlot 失败也兜得住

        // 藏起来而不是销毁：场景里那批格子是烘焙资产，SetActive 可逆
        for (int i = 0; i < slots.Count; i++)
            if (slots[i] != null) slots[i].gameObject.SetActive(i < visibleCount);

        SyncLayout();
    }
"""

INV_ROWCOUNT_OLD = """    /// <summary>当前 slots 占几行。</summary>
    private int RowCount()
    {
        if (slotsPerRow <= 0) return 0;
        return Mathf.CeilToInt(slots.Count / (float)slotsPerRow);
    }
"""

INV_ROWCOUNT_NEW = """    /// <summary>当前显示占几行（按可见格子数，不是 slots 总数）。</summary>
    private int RowCount()
    {
        if (slotsPerRow <= 0) return 0;
        return Mathf.CeilToInt(visibleCount / (float)slotsPerRow);
    }
"""

# ------------------------------------------------------- EnsureEnoughSlots cap

INV_MAXROW_OLD = """    /// <summary>物品种类多于格子数时按整行补，幂等：够用就不动。</summary>
    public void EnsureEnoughSlots(int needCount)
    {
        if (slotsPerRow <= 0)
        {
            Debug.LogError("[Inventory] slotsPerRow 必须大于 0，无法补格子");
            return;
        }

        while (slots.Count < needCount)
        {
            if (maxRows > 0 && RowCount() >= maxRows)
            {
                Debug.LogWarning($"[Inventory] 已铺满 {maxRows} 行共 {maxRows * slotsPerRow} 格，多出的物品不会显示");
                break;
            }
            AddRow();
        }
    }
"""

INV_MAXROW_NEW = """    /// <summary>物品种类多于格子数时按整行补，幂等：够用就不动。</summary>
    public void EnsureEnoughSlots(int needCount)
    {
        if (slotsPerRow <= 0)
        {
            Debug.LogError("[Inventory] slotsPerRow 必须大于 0，无法补格子");
            return;
        }

        while (slots.Count < needCount)
        {
            if (maxRows > 0 && PhysicalRowCount() >= maxRows)
            {
                Debug.LogWarning($"[Inventory] 已铺满 {maxRows} 行共 {maxRows * slotsPerRow} 格，多出的物品不会显示");
                break;
            }
            AddRow();
        }
    }

    /// <summary>已建出来的格子占几行。补行上限只看这个，与当前显示的行数无关。</summary>
    private int PhysicalRowCount()
    {
        if (slotsPerRow <= 0) return 0;
        return Mathf.CeilToInt(slots.Count / (float)slotsPerRow);
    }
"""

# ------------------------------------------------------- UI_Container_Button.cs

UCB_OLD = """using UnityEngine;

public class UI_Container_Button : MonoBehaviour
{

}
"""

UCB_INIT_OLD = """        Debug.LogWarning("[Button] filters 里没有 showAll 的条目，没有按钮会默认高亮（数据仍是全部）");
        return -1;
"""

UCB_INIT_NEW = """        Debug.LogWarning("[Button] filters 里没有 showAll 的条目，默认高亮第 0 个按钮");
        return buttons.Count > 0 ? 0 : -1;
"""

# unescaped inner double quotes would terminate the C# string literal (CS1003/CS1010)
UCB_QUOTE_OLD = """                Debug.LogWarning($"[Button] 子物体 "{child.name}" 上没有 Button，已跳过，后面按钮的下标会与 filters 错位");
"""

UCB_QUOTE_NEW = """                Debug.LogWarning($"[Button] 子物体「{child.name}」上没有 Button，已跳过，后面按钮的下标会与 filters 错位");
"""

UCB_NEW = """using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Container_Button 的外壳：把子按钮按顺序映射成筛选条件，点击后驱动 Inventory。
/// 只依赖 Inventory 的公开 API（SetFilter / Filter），不碰 items / slots。
/// </summary>
public class UI_Container_Button : MonoBehaviour
{
    /// <summary>一个按钮对应的筛选条件。</summary>
    [System.Serializable]
    public class FilterEntry
    {
        [Tooltip("仅作注释，方便和 Inspector 里的按钮对照")]
        public string label;

        [Tooltip("勾选 = 显示全部，忽略 type")]
        public bool showAll;

        [Tooltip("该按钮筛选的物品类型，showAll 时忽略")]
        public ItemType type;
    }

    [Header("目标")]
    [Tooltip("留空则从父级往下找；Container_Button 与 Inventory 是叔侄关系，GetComponentInParent 找不到")]
    [SerializeField] private Inventory inventory;

    [Header("按钮 → 筛选（按子物体顺序对齐）")]
    [SerializeField] private List<FilterEntry> filters = new List<FilterEntry>();

    [Header("选中高亮")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.85f, 0.4f, 1f);

    private readonly List<Button> buttons = new List<Button>();
    private readonly List<Image> images = new List<Image>();
    private readonly List<Color> originalColors = new List<Color>();

    private void Awake()
    {
        Collect();

        if (inventory == null && transform.parent != null)
            inventory = transform.parent.GetComponentInChildren<Inventory>(true);

        if (inventory == null)
            Debug.LogError("[Button] 找不到 Inventory，筛选不会生效");
    }

    private void Start()
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            int index = i;                                  // for 的 i 不是每轮独立，必须转局部
            buttons[i].onClick.RemoveAllListeners();
            buttons[i].onClick.AddListener(() => Select(index));
        }

        Select(ResolveInitialIndex());
    }

    /// <summary>选中某个按钮：应用筛选并换高亮色。下标越界直接忽略。</summary>
    public void Select(int index)
    {
        if (index < 0 || index >= buttons.Count)
        {
            Debug.LogWarning($"[Button] 按钮下标 {index} 越界（共 {buttons.Count} 个）");
            return;
        }

        FilterEntry entry = index < filters.Count ? filters[index] : null;
        bool showAll = entry == null || entry.showAll;

        if (inventory != null)
            inventory.SetFilter(showAll ? (ItemType?)null : entry.type);

        // 高亮只改 Image.color，Button 的 ColorTint 走 CanvasRenderer，两者相乘不冲突
        for (int i = 0; i < images.Count; i++)
        {
            if (images[i] == null) continue;
            images[i].color = (i == index) ? selectedColor : originalColors[i];
        }
    }

    /// <summary>默认选中那条 showAll 的按钮；没有就返回 -1。</summary>
    private int ResolveInitialIndex()
    {
        for (int i = 0; i < filters.Count; i++)
            if (filters[i] != null && filters[i].showAll) return i;

        Debug.LogWarning("[Button] filters 里没有 showAll 的条目，没有按钮会默认高亮（数据仍是全部）");
        return -1;
    }

    /// <summary>收集直接子物体上的 Button / Image，保持与 filters 的下标对齐。</summary>
    private void Collect()
    {
        buttons.Clear();
        images.Clear();
        originalColors.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            Button b = child.GetComponent<Button>();
            if (b == null)
            {
                Debug.LogWarning($"[Button] 子物体 \"{child.name}\" 上没有 Button，已跳过，后面按钮的下标会与 filters 错位");
                continue;
            }

            Image img = child.GetComponent<Image>();
            buttons.Add(b);
            images.Add(img);
            originalColors.Add(img != null ? img.color : Color.white);
        }

        if (filters.Count != buttons.Count)
            Debug.LogWarning($"[Button] filters 有 {filters.Count} 条、按钮有 {buttons.Count} 个，未配置的按「全部」处理");
    }
}
"""


def apply(text, name, old, new, marker=None):
    """Reentrant single replace with count==1 assertion.

    marker: idempotence probe. Defaults to `new`, but a later step may rewrite part
    of `new`, so steps that get edited again must pass their own stable marker.
    """
    if old in text:
        if text.count(old) != 1:
            raise RuntimeError("anchor not unique (%d) in %s" % (text.count(old), name))
        text = text.replace(old, new)
        if old in text:
            raise RuntimeError("reverse check failed: old still present in " + name)
        if new not in text:
            raise RuntimeError("forward check failed: new missing in " + name)
        log("ok      %s" % name)
        return text, True
    if (marker if marker is not None else new) in text:
        log("skip    %s" % name)
        return text, False
    raise RuntimeError("anchor NOT found in " + name)


def strip_comments(code):
    out = []
    for line in code.split("\n"):
        i = line.find("//")
        out.append(line[:i] if i >= 0 else line)
    return "\n".join(out)


def brace_check(text, tag):
    body = strip_comments(text)
    o, c = body.count("{"), body.count("}")
    ok = o == c
    log("%s braces open=%d close=%d %s" % (tag, o, c, "OK" if ok else "MISMATCH"))
    return ok


def main():
    log("==== PATCH bagfilter ====")
    bad = 0

    # ---- Inventory.cs
    raw, enc, bom, eol, text = read_any(P_INV)
    log("Inventory.cs enc=%s bom=%s eol=%r" % (enc, bom, eol.replace("\r\n", "CRLF").replace("\n", "LF")))
    dst = backup(P_INV)
    log("backup -> " + dst)

    changed = False
    for name, old, new in [
        ("Inventory.fields", INV_FIELDS_OLD, INV_FIELDS_NEW),
        ("Inventory.Init+Rebuild", INV_INIT_OLD, INV_INIT_NEW),
        ("Inventory.RowCount", INV_ROWCOUNT_OLD, INV_ROWCOUNT_NEW),
        ("Inventory.EnsureEnoughSlots cap", INV_MAXROW_OLD, INV_MAXROW_NEW),
    ]:
        text, c = apply(text, name, old, new)
        changed = changed or c

    if changed:
        write_back(P_INV, enc, bom, eol, text)
    brace_check(text, "Inventory.cs")

    raw2 = open(P_INV, "rb").read()
    enc2 = probe(raw2)
    t2 = raw2.decode(enc2)
    log("Inventory.cs after: bytes=%d enc=%s bom=%s u+fffd=%d crlf=%d bareLF=%d"
        % (len(raw2), enc2, raw2[:3] == b"\xef\xbb\xbf", t2.count("\ufffd"),
           raw2.count(b"\r\n"), raw2.replace(b"\r\n", b"").count(b"\n")))
    if enc2 != enc or (raw2[:3] == b"\xef\xbb\xbf") != bom or t2.count("\ufffd"):
        log("!! encoding drift on Inventory.cs"); bad += 1

    # ---- UI_Container_Button.cs
    raw, enc, bom, eol, text = read_any(P_UCB)
    log("UI_Container_Button.cs enc=%s bom=%s eol=%r" % (enc, bom, eol.replace("\r\n", "CRLF").replace("\n", "LF")))
    dst = backup(P_UCB)
    log("backup -> " + dst)

    text, changed = apply(text, "UI_Container_Button.body", UCB_OLD, UCB_NEW,
                          marker="/// <summary>收集直接子物体上的 Button / Image，保持与 filters 的下标对齐。</summary>")
    text2, changed2 = apply(text, "UI_Container_Button.initial index", UCB_INIT_OLD, UCB_INIT_NEW)
    text3, changed3 = apply(text2, "UI_Container_Button.quote escape", UCB_QUOTE_OLD, UCB_QUOTE_NEW)
    changed = changed or changed2 or changed3
    text = text3
    if changed:
        write_back(P_UCB, enc, bom, eol, text)
    brace_check(text, "UI_Container_Button.cs")

    raw2 = open(P_UCB, "rb").read()
    enc2 = probe(raw2)
    t2 = raw2.decode(enc2)
    log("UI_Container_Button.cs after: bytes=%d enc=%s bom=%s u+fffd=%d crlf=%d bareLF=%d"
        % (len(raw2), enc2, raw2[:3] == b"\xef\xbb\xbf", t2.count("\ufffd"),
           raw2.count(b"\r\n"), raw2.replace(b"\r\n", b"").count(b"\n")))
    if enc2 != enc or (raw2[:3] == b"\xef\xbb\xbf") != bom or t2.count("\ufffd"):
        log("!! encoding drift on UI_Container_Button.cs"); bad += 1

    log("==== DONE bad=%d ====" % bad)
    return 1 if bad else 0


if __name__ == "__main__":
    raise SystemExit(main())
