# -*- coding: utf-8 -*-
"""Inventory.cs: 物品溢出时按整行补格子 + 适配 ScrollRect content 高度。

自包含、可重入：已打过补丁直接 skip。
断言原始内容（唯一性），失败中止；写完回读校验编码 / U+FFFD / 括号 / EOL。
"""
import hashlib
import os
import shutil

ROOT = r"D:\UNproject\2.5D Card Demo"
P = os.path.join(ROOT, r"Assets\Scripts\Inventory\Inventory.cs")
BK_DIR = r"D:\UNproject\_wb_backup_20261015\fix_invrow"
BK = os.path.join(BK_DIR, "Inventory.cs")

NEW = """using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public Character_Battle owner;

    public List<ItemRuntime> items = new List<ItemRuntime>();
    public List<Item> slots = new List<Item>();

    [SerializeField] private Tooltip tooltip;

    [Header("格子")]
    [Tooltip("空格子的模板，一般指向 Item.prefab")]
    [SerializeField] private GameObject SlotPrefab;

    [Tooltip("一行几格，要与 GridLayoutGroup 的列数一致")]
    [SerializeField] private int slotsPerRow = 7;

    [Tooltip("最多铺几行，0 表示不限制")]
    [SerializeField] private int maxRows = 0;

    private GridLayoutGroup grid;

    private void Awake()
    {
        grid = GetComponent<GridLayoutGroup>();

        slots.Clear();
        for(int i = 0; i < transform.childCount; i++)
        {
            Item slot = transform.GetChild(i).GetComponent<Item>();
            if (slot != null) slots.Add(slot);
        }
    }
    public void Init(Character_Battle character)
    {
        owner = character;

        // 与 DeckContent.Init 对称：面板入口不止一个，传进来的 owner 先补齐背包数据
        if (owner != null && owner.bag != null) owner.bag.Setup(owner.characterId);

        items = new List<ItemRuntime>(owner.bag.items);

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
    public void RefreshAllItems()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            Item slot = slots[i];
            slot.Refresh();
        }
    }

    /// <summary>物品种类多于格子数时按整行补，幂等：够用就不动。</summary>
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

    /// <summary>补一整行格子。</summary>
    public void AddRow()
    {
        if (slotsPerRow <= 0)
        {
            Debug.LogError("[Inventory] slotsPerRow 必须大于 0，无法补行");
            return;
        }

        int before = slots.Count;
        for (int i = 0; i < slotsPerRow; i++) AddSlot();
        if (slots.Count == before) return;      // 一格都没建出来就收手，避免死循环

        SyncLayout();
    }

    /// <summary>在末尾加一个空格子并登记进 slots。</summary>
    public void AddSlot()
    {
        if (SlotPrefab == null)
        {
            Debug.LogError("[Inventory] SlotPrefab 未赋值，无法补格子");
            return;
        }

        GameObject go = Instantiate(SlotPrefab, transform, false);
        Item slot = go.GetComponent<Item>();
        if (slot == null)
        {
            Debug.LogError("[Inventory] SlotPrefab 上没有 Item 组件，已丢弃新建物体");
            Destroy(go);
            return;
        }

        go.transform.SetAsLastSibling();
        slot.Init(null, tooltip);
        slots.Add(slot);
    }

    /// <summary>content 高度与布局一起同步。</summary>
    private void SyncLayout()
    {
        FitContentHeight();

        if (grid != null) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
    }

    /// <summary>把 content 顶对齐，高度设成格子实际占用的高度。</summary>
    private void FitContentHeight()
    {
        if (grid == null)
        {
            Debug.LogWarning("[Inventory] 没有 GridLayoutGroup，跳过高度适配");
            return;
        }

        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        int rows = Mathf.Max(1, RowCount());
        float height = rows * grid.cellSize.y
                     + (rows - 1) * grid.spacing.y
                     + grid.padding.vertical;
        rect.sizeDelta = new Vector2(0f, height);
    }

    /// <summary>当前 slots 占几行。</summary>
    private int RowCount()
    {
        if (slotsPerRow <= 0) return 0;
        return Mathf.CeilToInt(slots.Count / (float)slotsPerRow);
    }
}
"""

# 原始文件必须命中的锚点（唯一性断言）
ANCHORS = [
    "public class Inventory : MonoBehaviour",
    "    private void Awake()",
    "    public void AddSlot()",
    "        Instantiate(SlotPrefab,transform);",
]


def probe(raw):
    if raw.startswith(b"\xef\xbb\xbf"):
        return "utf-8-sig", True
    try:
        raw.decode("utf-8")
        return "utf-8", False
    except UnicodeDecodeError:
        return "gb18030", False


def read_any(p):
    raw = open(p, "rb").read()
    enc, bom = probe(raw)
    text = raw.decode(enc)          # utf-8-sig 解码时 BOM 已被剥掉，不要再手剥
    # 注意：不能用 `"\n" in text` 判 EOL —— CRLF 文件里恒真
    crlf = text.count("\r\n")
    bare = text.replace("\r\n", "").count("\n")
    if crlf and bare:
        raise RuntimeError("mixed EOL in %s (crlf=%d bare_lf=%d)" % (p, crlf, bare))
    if not crlf and "\r" in text:
        raise RuntimeError("stray CR in " + p)
    eol = "\r\n" if crlf else "\n"
    return raw, enc, bom, eol, text


def write_back(p, text, enc, bom, eol):
    body = text.replace("\r\n", "\n").replace("\n", eol)
    codec = "utf-8" if enc == "utf-8-sig" else enc
    data = body.encode(codec)
    if bom and not data.startswith(b"\xef\xbb\xbf"):
        data = b"\xef\xbb\xbf" + data
    if not bom and data.startswith(b"\xef\xbb\xbf"):
        raise RuntimeError("unexpected BOM")
    open(p, "wb").write(data)


def strip_comments(text):
    out = []
    for line in text.split("\n"):
        i = line.find("//")
        out.append(line if i < 0 else line[:i])
    return "\n".join(out)


def balance(text):
    t = strip_comments(text)
    return {c: t.count(c) for c in "(){}[]"}


def main():
    raw, enc, bom, eol, text = read_any(P)
    print("before: enc=%s bom=%s eol=%r bytes=%d md5=%s"
          % (enc, bom, eol.replace("\r", "\\r").replace("\n", "\\n"),
             len(raw), hashlib.md5(raw).hexdigest()))

    if "EnsureEnoughSlots" in text:
        print("skip: already patched")
    else:
        for a in ANCHORS:
            if text.count(a) != 1:
                raise RuntimeError("anchor not unique (%d): %r" % (text.count(a), a))

        os.makedirs(BK_DIR, exist_ok=True)
        if not os.path.exists(BK):
            shutil.copy2(P, BK)
            print("backup -> " + BK)

        write_back(P, NEW, enc, bom, eol)
        print("ok: patched")

    # ---- 回读校验 ----
    raw2, enc2, bom2, eol2, text2 = read_any(P)
    assert "EnsureEnoughSlots" in text2, "patch missing"
    assert (enc2, bom2) == (enc, bom), "encoding drift: %s/%s -> %s/%s" % (enc, bom, enc2, bom2)
    assert eol2 == eol, "eol drift"
    assert "\ufffd" not in text2, "U+FFFD found"
    b = balance(text2)
    print("after : enc=%s bom=%s bytes=%d md5=%s" % (enc2, bom2, len(raw2), hashlib.md5(raw2).hexdigest()))
    print("brackets: " + " ".join("%s=%d" % (k, b[k]) for k in ("(", ")", "{", "}", "[", "]")))
    print("first line: %r" % text2.split("\n")[0])
    print("lines=%d  utf8_decode_fails_as_gbk=%s"
          % (len(text2.split("\n")), enc2 != "utf-8"))

    # 幂等：再跑一次应 skip
    print("---- re-run (idempotence) ----")


if __name__ == "__main__":
    main()
