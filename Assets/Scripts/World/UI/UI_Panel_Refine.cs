using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 炼卡页：点环上任意槽进入加材料模式，再从材料面板点材料落进「当前选中槽」，一槽一份。
/// 模式内第一次点别的槽只切换选中；点已选中的槽才把材料退回背包；右键退出模式。
/// 离页 ExitCanvas 时槽内材料全部退回背包。
/// </summary>
public class UI_Panel_Refine : UI_Canvas
{
    [SerializeField] private UI_Panel_RefineDetail refineDetail;
    [SerializeField] private UI_Panel_Refine_CardBag cardBag;
    [SerializeField] private UI_Container_Refine_Card cardContainer;
    [SerializeField] private UI_Panel_MaterialBag materialBag;
    [SerializeField] private UI_Container_Refine_Slot slotContainer;
    [Tooltip("槽位物品的悬浮提示，一般指向场景里那个 Tooltip")]
    [SerializeField] private Tooltip tooltip;

    [Header("卡牌槽")]
    [Tooltip("固定缩放：卡牌进槽后相对 prefab 的缩放（槽自身 0.7，卡 prefab 160x240）")]
    [SerializeField] private float slotCardScale = 1.1f;
    [Tooltip("按槽尺寸自动算缩放（等比、不溢出）；关掉则用上面的固定值")]
    [SerializeField] private bool autoFitCardSize = true;
    [Tooltip("自动适配时卡占槽的比例：1 = 恰好贴边，小于 1 留边")]
    [SerializeField, Range(0.5f, 1f)] private float slotCardFill = 1f;

    [Header("炼制")]
    [Tooltip("合成配方库（Assets/Data/Recipe/CardRecipeLibrary.asset）")]
    [SerializeField] private CardRecipeLibrarySO recipeLibrary;
    [Tooltip("炼制按钮（Panel_RefineDetail/Button_Craft）；留空时按名自动查找")]
    [SerializeField] private Button craftButton;

    /// <summary>炼制结果（成功与否 + 文案）。接提示 UI 时订阅。</summary>
    public event Action<string, bool> CraftResult;

    private Character_Battle owner;

    private readonly List<ItemRuntime> slotItems = new List<ItemRuntime>();   // 与槽位下标对齐，null = 空
    private readonly List<Item> slotViews = new List<Item>();

    private bool addMaterialMode;
    private bool addCardMode;
    private int curCardSlot = -1;                                             // 当前选中的卡牌槽，-1 = 无
    private readonly List<CardItem_Bag_World> cardSlotItems = new List<CardItem_Bag_World>();
    private int curSlot = -1;                                                 // 当前选中的槽，-1 = 无

    public bool AddMaterialMode => addMaterialMode;
    public bool AddCardMode => addCardMode;
    public int SlotCount => slotItems.Count;

    // ------------------------------------------------------------------
    // 卡组变更 -> 自动刷新卡牌列表
    // ------------------------------------------------------------------
    private bool pendingDeckReload;

    /// <summary>卡槽里是否还有卡：此时刷新列表会让同一张卡在列表里再出现一份。</summary>
    private bool HasCardInSlot
    {
        get
        {
            for (int i = 0; i < cardSlotItems.Count; i++)
                if (cardSlotItems[i] != null) return true;
            return false;
        }
    }

    private void OnEnable()
    {
        DeckRepository.Changed += OnDeckChanged;
    }

    private void OnDisable()
    {
        DeckRepository.Changed -= OnDeckChanged;   // static 事件活得比场景对象久，必须退订
    }

    /// <summary>卡组数据变了：能立刻刷就刷，否则置脏等退模式 / 进页再刷。</summary>
    private void OnDeckChanged(int characterId)
    {
        if (owner == null) return;
        if (characterId != 0 && characterId != owner.characterId) return;

        if (HasCardInSlot || addCardMode || !isActive)
        {
            pendingDeckReload = true;
            return;
        }

        FlushDeckReload();
    }

    private void FlushDeckReload()
    {
        pendingDeckReload = false;
        if (cardBag != null) cardBag.Reload();
    }

    protected override void Awake()
    {
        base.Awake();

        if (materialBag == null) Debug.LogError("[Refine] materialBag 未赋值，加材料不会生效");
        else materialBag.MaterialPicked += OnMaterialPicked;

        if (slotContainer == null) Debug.LogError("[Refine] slotContainer 未赋值，槽位点不到");

        if (cardContainer == null) Debug.LogError("[Refine] cardContainer 未赋值，卡牌槽点不到");
        else cardContainer.SlotClicked += OnCardSlotClicked;

        if (cardBag != null) cardBag.CardPicked += OnCardPicked;
        else Debug.LogError("[Refine] cardBag 未赋值，卡牌点不进槽");

        if (craftButton == null)
        {
            Transform t = transform.Find("Panel_RefineDetail/Button_Craft");
            if (t != null) craftButton = t.GetComponent<Button>();
        }
        if (craftButton != null) craftButton.onClick.AddListener(Craft);
        else Debug.LogError("[Refine] 找不到 Button_Craft，炼制点不动");

        if (recipeLibrary == null) Debug.LogError("[Refine] recipeLibrary 未赋值，炼制永远失败");
    }

    public override void EnterCanvas()
    {
        base.EnterCanvas();
        if (pendingDeckReload) FlushDeckReload();   // 进页补刷隐藏期间欠下的变更
    }

    public override void ExitCanvas()
    {
        base.ExitCanvas();
        ExitAllModes();
        ReturnAll();                    // 离页：待炼材料全部退回背包
    }

    /// <summary>绑角色：先把上一个角色的待炼材料退回，再重建槽位视图。</summary>
    public void Init(Character_Battle character)
    {
        ReturnAll();
        owner = character;
        if (materialBag != null) materialBag.Init(character);
        if (cardBag != null) cardBag.Init(character);
        BuildSlotViews();
        BuildCardSlotViews();
    }

    // ------------------------------------------------------------------
    // 槽位视图
    // ------------------------------------------------------------------
    private void BuildSlotViews()
    {
        slotItems.Clear();
        slotViews.Clear();

        int count = slotContainer != null ? slotContainer.SlotCount : 0;

        for (int i = 0; i < count; i++)
        {
            RectTransform rt = slotContainer.GetSlot(i);
            Item item = rt != null ? rt.GetComponentInChildren<Item>(true) : null;

            slotViews.Add(item);
            slotItems.Add(null);

            if (item == null)
            {
                Debug.LogError($"[Refine] 第 {i} 个槽位上没有 Item 组件，该槽不可用");
                continue;
            }

            item.SetClickableWhenEmpty(true);       // 空槽也要能点进加材料模式
            item.Init(null, tooltip);               // 清掉 prefab 里的占位数量文本
            item.Clicked -= OnSlotClicked;          // 反复 Init 时防重复订阅
            item.Clicked += OnSlotClicked;
        }

        curSlot = -1;
        ApplyTints();                               // 不在模式里：全部原色
    }

    // ------------------------------------------------------------------
    // 点击：第一次选中，第二次才执行
    // ------------------------------------------------------------------
    private void OnSlotClicked(Item item)
    {
        int index = slotViews.IndexOf(item);
        if (index < 0) return;

        if (!addMaterialMode)                       // 没进模式：这次点击既进模式又选中
        {
            SelectSlot(index);
            EnterAddMaterialMode();
            return;
        }

        if (index != curSlot)                       // 点别的槽：只切换选中，不做别的
        {
            SelectSlot(index);
            return;
        }

        if (slotItems[index] != null) ReturnSlotToBag(index);   // 点已选中的槽：有料才退回
    }

    private void SelectSlot(int index)
    {
        curSlot = index;
        ApplyTints();
    }

    /// <summary>刷新明暗：不在模式里全部原色；在模式里只有选中格保持原色。</summary>
    private void ApplyTints()
    {
        for (int i = 0; i < slotViews.Count; i++)
        {
            if (slotViews[i] == null) continue;
            slotViews[i].SetSelected(!addMaterialMode || i == curSlot);
        }
    }

    // ------------------------------------------------------------------
    // 加材料模式
    // ------------------------------------------------------------------
    public void EnterAddMaterialMode()
    {
        if (addMaterialMode) return;

        if (addCardMode)                            // 卡牌模式切过来：左界面不动
        {
            addCardMode = false;
            if (cardBag != null) cardBag.ExitMode();
        }
        else if (refineDetail != null) refineDetail.EnterMode();

        addMaterialMode = true;
        ApplyTints();
        RefreshCardSlotTints();                     // 卡牌模式已退：卡牌槽恢复原色
        if (materialBag != null) materialBag.EnterMode();
    }

    public void ExitAddMaterialMode()
    {
        if (!addMaterialMode) return;
        addMaterialMode = false;
        curSlot = -1;
        ApplyTints();                               // 退出模式：所有槽恢复原色
        if (materialBag != null) materialBag.ExitMode();
        if (!addCardMode && refineDetail != null) refineDetail.ExitMode();
    }

    /// <summary>卡牌槽点击：未进模式先选中并进入；模式内点别的槽只换选中；点已选中的槽把卡退回。</summary>
    private void OnCardSlotClicked(int index)
    {
        if (!addCardMode)                       // 空状态：选中 + 进模式
        {
            curCardSlot = index;
            EnterAddCardMode();
            return;
        }

        if (index != curCardSlot)               // 点别的槽：只换选中
        {
            curCardSlot = index;
            RefreshCardSlotTints();
            return;
        }

        ReturnCardSlotToBag(index);             // 点已选中的槽：有卡就退回
    }

    public void EnterAddCardMode()
    {
        if (pendingDeckReload && !HasCardInSlot) FlushDeckReload();
        if (addCardMode) return;

        if (addMaterialMode)                        // 材料模式切过来：左界面不动
        {
            addMaterialMode = false;
            curSlot = -1;
            ApplyTints();
            if (materialBag != null) materialBag.ExitMode();
        }
        else if (refineDetail != null) refineDetail.EnterMode();

        addCardMode = true;
        if (cardBag != null) cardBag.EnterMode();
        RefreshCardSlotTints();
    }

    /// <summary>右键 / 离页：两个模式一起退，右侧面板都滑回屏外，左面板回正中。</summary>
    public void ExitAllModes()
    {
        bool hadCards = false;
        for (int i = 0; i < cardSlotItems.Count; i++)
        {
            if (cardSlotItems[i] == null) continue;
            hadCards = true;
            break;
        }

        if (!addMaterialMode && !addCardMode && !hadCards) return;

        addMaterialMode = false;
        addCardMode = false;
        curSlot = -1;
        curCardSlot = -1;
        ApplyTints();

        if (materialBag != null) materialBag.ExitMode();
        if (cardBag != null) cardBag.ExitMode();
        if (refineDetail != null) refineDetail.ExitMode();

        ClearAllCardSlots();
        if (hadCards || pendingDeckReload) FlushDeckReload();   // 槽里的卡回卡库 + 补上欠的刷新
        RefreshCardSlotTints();
    }

    // ------------------------------------------------------------------
    // 卡牌槽
    // ------------------------------------------------------------------
    private void BuildCardSlotViews()
    {
        ClearAllCardSlots();
        cardSlotItems.Clear();

        int count = cardContainer != null ? cardContainer.SlotCount : 0;
        for (int i = 0; i < count; i++) cardSlotItems.Add(null);

        curCardSlot = -1;
        RefreshCardSlotTints();
    }

    /// <summary>卡牌界面点了一张卡：从列表摘掉，父物体改成当前选中的卡牌槽。</summary>
    private void OnCardPicked(CardItem_Bag_World item)
    {
        if (item == null || !addCardMode) return;
        if (curCardSlot < 0 || curCardSlot >= cardSlotItems.Count) return;

        RectTransform slot = cardContainer.GetSlot(curCardSlot);
        if (slot == null) return;

        if (cardBag == null || !cardBag.Detach(item)) return;   // 先摘列表，失败就不动

        ReturnCardSlotToBag(curCardSlot);                       // 槽里已有卡：退回卡库，不销毁

        RectTransform rt = item.transform as RectTransform;
        if (rt == null) return;

        rt.SetParent(slot, false);                              // 父物体改成卡槽
        rt.anchorMin = new Vector2(0.5f, 0.5f);                 // 锚点/轴心归中，卡才落在槽正中
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        float cardScale = ResolveSlotCardScale(slot, rt);

        // ResetTo 会停掉列表里残留的悬停缩放 / 补位协程并同步 tween 目标值；
        // 直接写 localScale 会被仍在跑的 ChangeToTargetScaleCo 拽回 0.75。
        if (item.tween != null) item.tween.ResetTo(Vector2.zero, 1f, cardScale);
        else
        {
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * cardScale;
        }

        rt.localRotation = Quaternion.identity;
        rt.SetAsLastSibling();

        item.SetClickHandler(null);                             // 槽内卡不再响应点击
        item.UnshowTooltip();                                   // enabled=false 后收不到 OnPointerExit，必须手动收
        item.RebindContentNow();                                // 重取父级 Util_Content
        item.enabled = false;                                   // 关掉悬停放大 / tooltip
        if (item.view != null) item.view.SetIndexVisible(false); // 槽内不显示编号

        cardSlotItems[curCardSlot] = item;
        RefreshCardSlotTints();
    }

    /// <summary>卡牌进槽后的缩放：自动模式下按槽尺寸等比适配（槽自身的 scale 会自然抵消）。</summary>
    private float ResolveSlotCardScale(RectTransform slot, RectTransform card)
    {
        if (!autoFitCardSize) return slotCardScale;
        if (slot == null || card == null) return slotCardScale;

        float cw = card.rect.width;
        float ch = card.rect.height;
        if (cw <= 0.01f || ch <= 0.01f) return slotCardScale;      // 布局还没量出尺寸

        float s = Mathf.Min(slot.rect.width / cw, slot.rect.height / ch) * slotCardFill;
        return s > 0.01f ? s : slotCardScale;
    }

    private void ClearCardSlot(int index)
    {
        if (index < 0 || index >= cardSlotItems.Count) return;
        if (cardSlotItems[index] != null) Destroy(cardSlotItems[index].gameObject);
        cardSlotItems[index] = null;
    }

    private void ClearAllCardSlots()
    {
        for (int i = 0; i < cardSlotItems.Count; i++) ClearCardSlot(i);
    }

    /// <summary>槽里的卡退回卡库（父级改回列表，恢复缩放与点击）。</summary>
    private void ReturnCardSlotToBag(int index)
    {
        if (index < 0 || index >= cardSlotItems.Count) return;

        CardItem_Bag_World old = cardSlotItems[index];
        if (old == null) return;

        cardSlotItems[index] = null;
        if (cardBag != null) cardBag.Restore(old);
        RefreshCardSlotTints();
    }

    /// <summary>卡牌槽明暗：不在卡牌模式全部原色；在模式里只有选中槽保持原色。</summary>
    private void RefreshCardSlotTints()
    {
        if (cardContainer != null) cardContainer.ApplyTints(curCardSlot, addCardMode);
    }

    /// <summary>材料面板点了材料：落到当前选中槽。同种材料直接忽略，换材料时旧料先整份退回。</summary>
    private void OnMaterialPicked(ItemRuntime picked)
    {
        if (!addMaterialMode || curSlot < 0) return;
        if (picked == null || picked.itemSO == null) return;
        if (curSlot >= slotItems.Count) return;

        if (slotItems[curSlot] != null && slotItems[curSlot].itemSO == picked.itemSO) return;   // 同种材料不重复进出

        if (owner == null || owner.bag == null)
        {
            Debug.LogError("[Refine] 没有当前角色背包，材料放不进去");
            return;
        }

        owner.bag.RemoveItems(picked.itemSO, 1);    // 一槽一份
        ReturnSlotToBag(curSlot);                   // 换材料：旧料整份退回

        slotItems[curSlot] = new ItemRuntime(picked.itemSO, 1);
        RefreshSlot(curSlot);
    }

    // ------------------------------------------------------------------
    // 槽位数据
    // ------------------------------------------------------------------
    private void ReturnSlotToBag(int index)
    {
        if (index < 0 || index >= slotItems.Count) return;

        ItemRuntime runtime = slotItems[index];
        if (runtime == null || runtime.itemSO == null) return;

        if (owner != null && owner.bag != null) owner.bag.AddItems(runtime.itemSO, runtime.Count);

        slotItems[index] = null;
        RefreshSlot(index);
    }

    private void ReturnAll()
    {
        for (int i = 0; i < slotItems.Count; i++)
        {
            if (slotItems[i] == null || slotItems[i].itemSO == null) continue;
            if (owner != null && owner.bag != null) owner.bag.AddItems(slotItems[i].itemSO, slotItems[i].Count);
            slotItems[i] = null;
        }
        RefreshAllSlots();              // 清空后视图也要跟着空
    }

    private void RefreshAllSlots()
    {
        for (int i = 0; i < slotViews.Count; i++) RefreshSlot(i);
    }

    private void RefreshSlot(int index)
    {
        if (index < 0 || index >= slotViews.Count) return;

        Item item = slotViews[index];
        if (item == null) return;

        item.Init(slotItems[index], tooltip);
        item.SetSelected(!addMaterialMode || index == curSlot);   // Init 会重刷图标，明暗补回来
    }

    // ------------------------------------------------------------------
    // 炼制
    // ------------------------------------------------------------------
    /// <summary>
    /// 点「炼制」：卡牌组合与五行区间**同时命中**才算配方命中，卡牌对上但五行不符会继续找下一条
    /// （同一卡牌组合可按材料量分流到不同产物）。成功：扣卡 + 扣材料 + 发产物；
    /// 失败：卡退回卡库，材料照常消耗。卡槽为空视作「还没开始炼」，不消耗任何东西。
    /// </summary>
    public void Craft()
    {
        if (owner == null)
        {
            Debug.LogError("[Refine] 没有当前角色，无法炼制");
            return;
        }
        if (recipeLibrary == null)
        {
            Debug.LogError("[Refine] 未绑定配方库，无法炼制");
            return;
        }

        Dictionary<int, int> cardCounts = CollectCardCounts();
        if (cardCounts.Count == 0)
        {
            Report("请先放入卡牌", false, "请先放入卡牌");
            return;
        }

        CollectElements(out float metal, out float wood, out float water, out float fire, out float earth);

        CardRecipeSO recipe = null;
        bool cardsMatched = false;
        IReadOnlyList<CardRecipeSO> all = recipeLibrary.All;
        for (int i = 0; all != null && i < all.Count; i++)
        {
            CardRecipeSO candidate = all[i];
            if (candidate == null) continue;
            if (!candidate.MatchesCards(cardCounts)) continue;

            cardsMatched = true;                    // 卡牌对上，五行未必：同一组合可挂多条配方
            if (!candidate.MatchesElements(metal, wood, water, fire, earth)) continue;

            recipe = candidate;
            break;
        }

        if (recipe != null) ApplyCraftSuccess(recipe);
        else ApplyCraftFailure(cardsMatched);

        curCardSlot = -1;
        FlushDeckReload();              // 顺带清掉 pending：炼制途中删卡 / 发卡各抛过一次事件
        RefreshAllSlots();
        RefreshCardSlotTints();
    }

    /// <summary>成功：扣卡、清槽、发产物。</summary>
    private void ApplyCraftSuccess(CardRecipeSO recipe)
    {
        CharacterDeckData deck = DeckRepository.Get(owner.characterId);
        if (deck == null)
        {
            Debug.LogError($"[Refine] 角色 {owner.characterId} 没有卡牌数据，炼制中止");
            return;
        }

        if (recipe.cardCosts != null)
        {
            for (int i = 0; i < recipe.cardCosts.Count; i++)
            {
                CardCost cost = recipe.cardCosts[i];
                if (cost == null || cost.count <= 0) continue;

                int removed = deck.RemoveCard(cost.cardId, cost.count);
                if (removed != cost.count)
                    Debug.LogError($"[Refine] 卡 {cost.cardId} 只扣掉 {removed}/{cost.count} 张");
            }
        }

        ClearAllCardSlots();            // 数据已删，槽内实例直接销毁
        ClearMaterialSlots(false);      // 材料不回背包

        CardItemSO result = DeckRepository.GetCard(recipe.resultCardId);
        if (result == null)
        {
            Debug.LogError($"[Refine] 产物卡 {recipe.resultCardId} 不在卡池里，未发卡");
            Report("炼制成功，但产物卡缺失", false);
            return;
        }

        int n = Mathf.Max(1, recipe.resultCount);
        for (int i = 0; i < n; i++) deck.AddCard(result);

        Report($"炼制成功：{result.cardName}", true);
    }

    /// <summary>失败：卡退回卡库，材料消耗掉（不回背包）。cardsMatched = 卡牌组合命中过至少一条配方。</summary>
    private void ApplyCraftFailure(bool cardsMatched)
    {
        for (int i = 0; i < cardSlotItems.Count; i++) ReturnCardSlotToBag(i);
        ClearMaterialSlots(false);

        Report(cardsMatched ? "材料五行不符，材料已消耗" : "没有匹配的配方，材料已消耗", false);
    }

    /// <summary>卡槽里的卡按卡号计数。</summary>
    private Dictionary<int, int> CollectCardCounts()
    {
        Dictionary<int, int> counts = new Dictionary<int, int>();
        for (int i = 0; i < cardSlotItems.Count; i++)
        {
            CardItem_Bag_World card = cardSlotItems[i];
            if (card == null || card.entry == null || card.entry.so == null) continue;

            int id = card.entry.so.id;
            counts.TryGetValue(id, out int n);
            counts[id] = n + 1;
        }
        return counts;
    }

    /// <summary>材料槽五行求和（一槽一份，乘 Count 兜底）。</summary>
    private void CollectElements(out float metal, out float wood, out float water, out float fire, out float earth)
    {
        metal = 0f;
        wood = 0f;
        water = 0f;
        fire = 0f;
        earth = 0f;

        for (int i = 0; i < slotItems.Count; i++)
        {
            ItemRuntime runtime = slotItems[i];
            if (runtime == null || runtime.itemSO == null) continue;

            int count = Mathf.Max(1, runtime.Count);
            metal += runtime.itemSO.element_Metal * count;
            wood += runtime.itemSO.element_Wood * count;
            water += runtime.itemSO.element_Water * count;
            fire += runtime.itemSO.element_Fire * count;
            earth += runtime.itemSO.element_Earth * count;
        }
    }

    /// <summary>清空材料槽。returnToBag = true 退回背包，false 直接丢弃。</summary>
    private void ClearMaterialSlots(bool returnToBag)
    {
        for (int i = 0; i < slotItems.Count; i++)
        {
            ItemRuntime runtime = slotItems[i];
            if (runtime == null) continue;

            if (returnToBag && runtime.itemSO != null && owner != null && owner.bag != null)
                owner.bag.AddItems(runtime.itemSO, runtime.Count);

            slotItems[i] = null;
            RefreshSlot(i);
        }
    }

    private void Report(string message, bool success, string toast = null)
    {
        if (toast == null) toast = success ? message : "炼制失败";
        LogPool.Show(toast);
        CraftResult?.Invoke(message, success);
    }
}
