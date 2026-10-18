using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public Character_Battle owner;

    public List<ItemRuntime> items = new List<ItemRuntime>();
    public List<Item> slots = new List<Item>();

    /// <summary>点子物品时的回调。Inventory 只转发，不关心点完做什么。</summary>
    public Action<ItemRuntime> OnItemClicked;

    [SerializeField] private Tooltip tooltip;

    [Header("格子")]
    [Tooltip("空格子的模板，一般指向 Item.prefab")]
    [SerializeField] private GameObject SlotPrefab;

    [Tooltip("一行几格，要与 GridLayoutGroup 的列数一致")]
    [SerializeField] private int slotsPerRow = 7;

    [Tooltip("最多铺几行，0 表示不限制")]
    [SerializeField] private int maxRows = 0;

    [Tooltip("筛选后至少保留几行，0 表示允许整块清空")]
    [SerializeField] private int minRows = 1;

    private GridLayoutGroup grid;

    private ItemType? filter;                                        // null = 全部，运行时态不序列化
    private readonly List<ItemRuntime> shown = new List<ItemRuntime>();
    private int visibleCount;                                        // 当前实际显示的格子数

    private Character_Bag boundBag;                                  // 当前订阅的背包，换角色时先退订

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

        BindBag();                                                   // 背包一变就自动重取，不必各处手动 Refresh

        // 筛选状态在多次 Init 之间保留，切角色回来还停在同一个页签
        Rebuild();
    }

    /// <summary>订阅背包变更。先退订再订，重复调用安全。</summary>
    private void BindBag()
    {
        Character_Bag bag = owner != null ? owner.bag : null;
        if (boundBag == bag) return;

        if (boundBag != null) boundBag.Changed -= Reload;
        boundBag = bag;
        if (boundBag != null) boundBag.Changed += Reload;
    }

    private void OnEnable()
    {
        BindBag();
    }

    private void OnDisable()
    {
        if (boundBag == null) return;

        boundBag.Changed -= Reload;
        boundBag = null;                                             // 必须置空：不置的话重新启用时 BindBag 会短路、再也不订阅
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

    /// <summary>背包数据变了（移动/消耗）后重取一次并重排。保留筛选。</summary>
    public void Reload()
    {
        if (owner != null && owner.bag != null) items = new List<ItemRuntime>(owner.bag.items);
        Rebuild();
    }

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
            BindSlot(slots[i]);
        }
    }

    /// <summary>把格子的点击接进来。先退订再订，重复调用安全。</summary>
    private void BindSlot(Item slot)
    {
        slot.Clicked -= HandleSlotClicked;
        slot.Clicked += HandleSlotClicked;
    }

    /// <summary>格子被点：把格子里的物品交给上层。</summary>
    private void HandleSlotClicked(Item slot)
    {
        if (slot == null || slot.item == null) return;
        OnItemClicked?.Invoke(slot.item);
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
        BindSlot(slot);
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

    /// <summary>当前显示占几行（按可见格子数，不是 slots 总数）。</summary>
    private int RowCount()
    {
        if (slotsPerRow <= 0) return 0;
        return Mathf.CeilToInt(visibleCount / (float)slotsPerRow);
    }
}
