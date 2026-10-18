# -*- coding: utf-8 -*-
"""Patch: Tooltip 跟随鼠标的定位逻辑 (锚点改左上角后重写) + Item 悬停显示/隐藏.

Rules honoured:
  * probe first 3 bytes for BOM; utf-8-sig decode already strips it, never strip again
  * keep original encoding + CRLF, GB18030 files must stay GB18030
  * every anchor asserted count == 1, re-entrant (already applied -> skip)
"""
import os
import shutil

ROOT = r"D:\UNproject\2.5D Card Demo"
BACKUP = r"D:\UNproject\_wb_backup_20261015\fix_tooltip"

P_TOOLTIP = os.path.join(ROOT, r"Assets\Scripts\Battle\Tooltip\Tooltip.cs")
P_ITEM = os.path.join(ROOT, r"Assets\Scripts\Inventory\Item.cs")

report = []


def log(msg):
    print(msg)
    report.append(msg)


def read_any(p):
    raw = open(p, "rb").read()
    bom = raw[:3] == b"\xef\xbb\xbf"
    if bom:
        enc = "utf-8-sig"
    else:
        try:
            raw.decode("utf-8")
            enc = "utf-8"
        except UnicodeDecodeError:
            enc = "gb18030"
    text = raw.decode(enc)
    crlf = text.count("\r\n")
    bare = text.replace("\r\n", "").count("\n")
    if bare:
        raise RuntimeError("mixed EOL in " + p)
    return text.replace("\r\n", "\n"), enc, bom


def write_back(p, text, enc, bom):
    enc_out = "utf-8" if enc in ("utf-8", "utf-8-sig") else enc
    data = text.replace("\n", "\r\n").encode(enc_out)
    if bom:
        data = b"\xef\xbb\xbf" + data
    open(p, "wb").write(data)


def backup_once(p):
    if not os.path.isdir(BACKUP):
        os.makedirs(BACKUP)
    dst = os.path.join(BACKUP, os.path.basename(p))
    if not os.path.exists(dst):
        shutil.copy2(p, dst)
        log("backup  %s" % dst)
    else:
        log("backup  exists, kept  %s" % dst)


def patch(p, blocks):
    text, enc, bom = read_any(p)
    changed = False
    for name, old, new in blocks:
        if old not in text:
            log("skip    %-34s %s (已应用)" % (os.path.basename(p), name))
            continue
        n = text.count(old)
        if n != 1:
            raise RuntimeError("%s: anchor %r count=%d (expected 1)" % (p, name, n))
        text = text.replace(old, new)
        if new not in text or old in text:
            raise RuntimeError("%s: reverse check failed for %r" % (p, name))
        changed = True
        log("ok      %-34s %s" % (os.path.basename(p), name))
    if changed:
        write_back(p, text, enc, bom)
    return text, enc, bom


# ---------------------------------------------------------------- Tooltip.cs

T_FIELDS_OLD = """    [SerializeField] private Sprite defaultIcon;

    private Canvas canvas;
"""

T_FIELDS_NEW = """    [SerializeField] private Sprite defaultIcon;

    [Header("跟随鼠标")]
    // 本类名就叫 Tooltip, 直接写 [Tooltip] 会被解析成本类而报 CS0616, 故用全限定名
    [UnityEngine.Tooltip("横向偏移: 正数=工具提示出现在鼠标右侧")]
    [SerializeField] private float offsetX = 12f;
    [UnityEngine.Tooltip("纵向偏移: 正数=工具提示出现在鼠标上方(本地坐标 y 向上为正)")]
    [SerializeField] private float offsetY = -12f;
    [UnityEngine.Tooltip("装不下时自动翻到鼠标另一侧")]
    [SerializeField] private bool flipOnOverflow = true;
    [UnityEngine.Tooltip("与画布边缘, 以及翻转后与鼠标之间保留的最小空隙")]
    [SerializeField] private float edgePadding = 8f;

    private Canvas canvas;
"""

T_METHOD_OLD = """    public void UpdateTooltipPosition(Vector2 screenPos)
    {
        RectTransform parentRt = rect.parent as RectTransform;
        Vector2 localPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRt,
            screenPos,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            out localPos);

        localPos += new Vector2(120, -60);

        rect.anchoredPosition = localPos;
        Canvas.ForceUpdateCanvases();
        Vector2 tooltipSize = rect.sizeDelta;
        RectTransform canvasRt = canvas.GetComponent<RectTransform>();
        float halfCanvasW = canvasRt.sizeDelta.x / 2f;
        float halfCanvasH = canvasRt.sizeDelta.y / 2f;
        float halfTipW = tooltipSize.x / 2f;
        float halfTipH = tooltipSize.y / 2f;

        Vector2 adjustOffset = Vector2.zero;
        float tipCenterX = rect.anchoredPosition.x;
        float tipCenterY = rect.anchoredPosition.y;

        // 右边超出画布：tooltip右边界 > 画布右边界
        if (tipCenterX + halfTipW > halfCanvasW)
        {
            adjustOffset.x = -(tooltipSize.x + 60);
        }
        // 左边超出画布
        if (tipCenterX - halfTipW < -halfCanvasW)
        {
            adjustOffset.x = tooltipSize.x + 60;
        }

        // 上边超出画布
        if (tipCenterY + halfTipH > halfCanvasH)
        {
            adjustOffset.y = -(tooltipSize.y + 60);
        }
        // 下边超出画布
        if (tipCenterY - halfTipH < -halfCanvasH)
        {
            adjustOffset.y = tooltipSize.y + 60;
        }

        rect.anchoredPosition += adjustOffset;
    }"""

T_METHOD_NEW = """    public void UpdateTooltipPosition(Vector2 screenPos)
    {
        if (rect == null || canvas == null) return;

        RectTransform parentRt = rect.parent as RectTransform;
        if (parentRt == null) return;

        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 cursorLocal;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, screenPos, cam, out cursorLocal))
            return;

        // 尺寸由 ContentSizeFitter 驱动, 取之前先强制重算本帧布局
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        Vector2 size = rect.rect.size;
        Rect box = parentRt.rect;

        // 1) 名义位置: pivot 落在鼠标+偏移处, 用 rect 左下角表达便于夹取
        Vector2 pivotTarget = cursorLocal + new Vector2(offsetX, offsetY);
        float left = pivotTarget.x - rect.pivot.x * size.x;
        float bottom = pivotTarget.y - rect.pivot.y * size.y;

        // 2) 贴边翻转: 右边装不下贴到鼠标左侧, 下面装不下贴到鼠标上方
        if (flipOnOverflow)
        {
            float gapX = Mathf.Max(Mathf.Abs(offsetX), edgePadding);
            float gapY = Mathf.Max(Mathf.Abs(offsetY), edgePadding);

            if (left + size.x > box.xMax - edgePadding && cursorLocal.x - gapX - size.x >= box.xMin + edgePadding)
                left = cursorLocal.x - gapX - size.x;

            if (bottom < box.yMin + edgePadding && cursorLocal.y + gapY + size.y <= box.yMax - edgePadding)
                bottom = cursorLocal.y + gapY;
        }

        // 3) 兜底夹取: 整块留在画布内, 比画布还大时钉在左下
        left = box.width > size.x + edgePadding * 2f
            ? Mathf.Clamp(left, box.xMin + edgePadding, box.xMax - edgePadding - size.x)
            : box.xMin + edgePadding;
        bottom = box.height > size.y + edgePadding * 2f
            ? Mathf.Clamp(bottom, box.yMin + edgePadding, box.yMax - edgePadding - size.y)
            : box.yMin + edgePadding;

        // 4) anchoredPosition = pivot 本地位置 - 锚点参考点, 支持拉伸锚点
        Vector2 parentSize = box.size;
        Vector2 anchorMin = new Vector2((rect.anchorMin.x - parentRt.pivot.x) * parentSize.x,
                                        (rect.anchorMin.y - parentRt.pivot.y) * parentSize.y);
        Vector2 anchorMax = new Vector2((rect.anchorMax.x - parentRt.pivot.x) * parentSize.x,
                                        (rect.anchorMax.y - parentRt.pivot.y) * parentSize.y);
        Vector2 anchorRef = new Vector2(Mathf.Lerp(anchorMin.x, anchorMax.x, rect.pivot.x),
                                        Mathf.Lerp(anchorMin.y, anchorMax.y, rect.pivot.y));

        Vector2 pivotLocal = new Vector2(left + rect.pivot.x * size.x, bottom + rect.pivot.y * size.y);
        rect.anchoredPosition = pivotLocal - anchorRef;
    }"""

# ------------------------------------------------------------------- Item.cs

I_UPDATE_OLD = """        if (isEnter)
        {
            itemTooltip.UpdateTooltipPosition(GameManager.Input.MouseScreenPos);"""

I_UPDATE_NEW = """        if (isEnter && itemTooltip != null)
        {
            itemTooltip.UpdateTooltipPosition(GameManager.Input.MouseScreenPos);"""

I_HOVER_OLD = """    public void OnPointerEnter(PointerEventData eventData)
    {
        if (item == null || item.itemSO == null)
            return;
        itemTooltip.UpdateTooltip(item.itemSO.itemName, item.itemSO.description);
        isEnter = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (item == null || item.itemSO == null)
            return;
        itemTooltip.UpdateTooltipPosition(new Vector2(1999, 1999));
        isEnter = false;
    }"""

I_HOVER_NEW = """    public void OnPointerEnter(PointerEventData eventData)
    {
        if (item == null || item.itemSO == null || itemTooltip == null)
            return;
        itemTooltip.SetVisible(true);
        itemTooltip.UpdateTooltip(item.itemSO.itemName, item.itemSO.description);
        isEnter = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isEnter = false;
        if (itemTooltip != null)
            itemTooltip.SetVisible(false);
    }"""


I_FOLLOW_OLD = """        itemTooltip.SetVisible(true);
        itemTooltip.UpdateTooltip(item.itemSO.itemName, item.itemSO.description);
        isEnter = true;"""

I_FOLLOW_NEW = """        itemTooltip.SetVisible(true);
        itemTooltip.UpdateTooltip(item.itemSO.itemName, item.itemSO.description);
        // 立刻摆一次, 否则会先按上一个格子留下的旧坐标显示一帧
        itemTooltip.UpdateTooltipPosition(GameManager.Input.MouseScreenPos);
        isEnter = true;"""


def main():
    log("==== PATCH start ====")
    backup_once(P_TOOLTIP)
    backup_once(P_ITEM)

    patch(P_TOOLTIP, [
        ("fields offsetX/offsetY/flip", T_FIELDS_OLD, T_FIELDS_NEW),
        ("UpdateTooltipPosition", T_METHOD_OLD, T_METHOD_NEW),
    ])
    patch(P_ITEM, [
        ("Update null guard", I_UPDATE_OLD, I_UPDATE_NEW),
        ("enter/exit visible", I_HOVER_OLD, I_HOVER_NEW),
        ("enter follow immediately", I_FOLLOW_OLD, I_FOLLOW_NEW),
    ])

    log("---- post checks ----")
    for p, braces in ((P_TOOLTIP, None), (P_ITEM, None)):
        raw = open(p, "rb").read()
        text = raw.decode("utf-8-sig" if raw[:3] == b"\xef\xbb\xbf" else "utf-8")
        stripped = "\n".join(l.split("//")[0].rstrip() if "//" in l else l for l in text.split("\n"))
        log("  %-12s bytes=%-6d bom=%-5s crlf=%-4d bareLF=%-3d u+fffd=%-2d  ()balance=%d/%d  {}=%d/%d" % (
            os.path.basename(p), len(raw), raw[:3] == b"\xef\xbb\xbf",
            raw.count(b"\r\n"), raw.replace(b"\r\n", b"").count(b"\n"),
            text.count("\ufffd"),
            stripped.count("("), stripped.count(")"),
            stripped.count("{"), stripped.count("}")))
    log("==== PATCH done ====")


if __name__ == "__main__":
    main()
