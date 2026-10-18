using System.Collections.Generic;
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

        Debug.LogWarning("[Button] filters 里没有 showAll 的条目，默认高亮第 0 个按钮");
        return buttons.Count > 0 ? 0 : -1;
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
                Debug.LogWarning($"[Button] 子物体「{child.name}」上没有 Button，已跳过，后面按钮的下标会与 filters 错位");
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
