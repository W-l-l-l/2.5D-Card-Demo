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
    public void UpdateTooltipPosition(Vector2 screenPos)
    {
        RectTransform parentRt = rect.parent as RectTransform;
        Vector2 localPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRt,
            screenPos,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            out localPos);

        localPos += new Vector2(300, -60);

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
            adjustOffset.x = -(tooltipSize.x + 240);
        }
        // 左边超出画布
        if (tipCenterX - halfTipW < -halfCanvasW)
        {
            adjustOffset.x = tooltipSize.x + 240;
        }

        // 上边超出画布
        if (tipCenterY + halfTipH > halfCanvasH)
        {
            adjustOffset.y = -(tooltipSize.y + 240);
        }
        // 下边超出画布
        if (tipCenterY - halfTipH < -halfCanvasH)
        {
            adjustOffset.y = tooltipSize.y + 240;
        }

        rect.anchoredPosition += adjustOffset;
    }
}
