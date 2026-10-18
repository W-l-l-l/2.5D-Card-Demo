using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Item : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    [SerializeField] private Image itemBackground;
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI itemNum;

    [SerializeField] private Sprite defaultIcon;

    [UnityEngine.Tooltip("空格子也保持可点。只有需要被点击的空槽（如培养槽）才勾上")]
    [SerializeField] private bool clickableWhenEmpty = false;

    [UnityEngine.Tooltip("未选中时的亮度系数。1 = 不变暗")]
    [SerializeField] private float dimmedBrightness = 0.45f;

    public ItemRuntime item;

    /// <summary>本格被点击。Item 只上报，不关心点完做什么。</summary>
    public event Action<Item> Clicked;

    private Tooltip itemTooltip;

    private bool isEnter = false;

    private Color baseBgColor = Color.white;        // 原始颜色，明暗高亮在它基础上乘系数
    private Color baseIconColor = Color.white;

    private void Awake()
    {
        Button button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(HandleClicked);

        if (itemBackground != null) baseBgColor = itemBackground.color;
        if (itemIcon != null) baseIconColor = itemIcon.color;
    }
    private void Update()
    {
        if (isEnter && itemTooltip != null)
        {
            itemTooltip.UpdateTooltipPosition(GameManager.Input.MouseScreenPos);

        }
    }
    public void Init(ItemRuntime item, Tooltip itemTooltip)
    {
        this.item = item;
        this.itemTooltip = itemTooltip;
        Refresh();
    }
    public void Refresh()
    {
        if(item == null || item.itemSO == null)
        {
            itemBackground.raycastTarget = clickableWhenEmpty;
            itemIcon.sprite = defaultIcon;
            itemIcon.raycastTarget = clickableWhenEmpty;
            itemNum.text = string.Empty;
            return;
        }
        itemBackground.raycastTarget = true;
        itemIcon.sprite = item.itemSO.icon;
        itemIcon.raycastTarget = true;
        itemNum.text = item.Count > 1 ? item.Count.ToString() : "";
    }



    /// <summary>格子上的 Button 回调：空格子不上报。</summary>
    private void HandleClicked()
    {
        // 空槽默认不上报；勾了 clickableWhenEmpty 的空槽也要上报（否则点不进加材料模式）
        if ((item == null || item.itemSO == null) && !clickableWhenEmpty) return;
        Clicked?.Invoke(this);
    }

    /// <summary>强制「空格子也可点」。常驻可点的槽（如培养槽）用。</summary>
    public void SetClickableWhenEmpty(bool value)
    {
        if (clickableWhenEmpty == value) return;
        clickableWhenEmpty = value;
        Refresh();
    }

    /// <summary>明暗高亮：选中保持原色，未选中按 dimmedBrightness 压暗。</summary>
    public void SetSelected(bool selected)
    {
        float k = selected ? 1f : Mathf.Clamp01(dimmedBrightness);
        Color tint = new Color(k, k, k, 1f);

        if (itemBackground != null) itemBackground.color = baseBgColor * tint;
        if (itemIcon != null) itemIcon.color = baseIconColor * tint;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (item == null || item.itemSO == null || itemTooltip == null)
            return;
        itemTooltip.SetVisible(true);
        itemTooltip.UpdateTooltip(item.itemSO.itemName, item.itemSO.description);
        // 立刻摆一次, 否则会先按上一个格子留下的旧坐标显示一帧
        itemTooltip.UpdateTooltipPosition(GameManager.Input.MouseScreenPos);
        isEnter = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isEnter = false;
        if (itemTooltip != null)
            itemTooltip.SetVisible(false);
    }
}
