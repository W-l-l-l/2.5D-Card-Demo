using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Tooltip : MonoBehaviour
{
    public RectTransform rect {  get; private set; }

    [SerializeField] private Image tooltipIcon;
    [SerializeField] private TextMeshProUGUI tooltipName;
    [SerializeField] private TextMeshProUGUI tooltipDesc;

    [SerializeField] private Sprite defaultIcon;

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
    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
    }

    public void UpdateTooltip(BuffSO buffSO)
    {
        UpdateTooltip(buffSO.statusName,buffSO.description,buffSO.icon);
    }
    public void UpdateTooltip(string name,string desc)
    {
        if (tooltipName == null || tooltipDesc == null)
            return;

        tooltipName.text = name;
        tooltipDesc.text = desc;
        tooltipIcon.sprite = defaultIcon;
    }
    public void UpdateTooltip(string name,string desc, Sprite Icon)
    {
        UpdateTooltip(name, desc);

        tooltipIcon.sprite = Icon;
    }

    public void SetVisible(bool visible)
    {
        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);
    }

    /// <summary>覆盖跟随偏移。给运行时实例化的 tooltip 用（背包那个场景实例是 32/-24）。</summary>
    public void SetOffset(float x, float y)
    {
        offsetX = x;
        offsetY = y;
    }
    public void UpdateTooltipPosition(Vector2 screenPos)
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
    }
}
