using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 卡库 / 出战卡组面板的公共基类。
///
/// 数据源由子类决定（GetSource）：DeckContent 显示"所有卡牌"，
/// BattleDeckContent 显示"出战卡组"。两者都是同一个 characterId 的两面。
///
/// 数据模型：CharacterDeckData.cards 是一个 List&lt;CardEntry&gt;，
/// 每张卡自带 inBattle。因此：
///  - 左面板（所有卡）显示全部，按每张自己的 inBattle 染色；
///  - 右面板（出战卡组）只显示 inBattle == true 的条目。
///
/// 纪律：本类只做"取数据 + 生成卡牌 Item + 点击回调"，不直接读写存档。
/// 存档由 UI_Panel_Deck 显式触发 DeckRepository.SaveToDisk()。
/// </summary>
public class DeckContent : MonoBehaviour
{
    public Character_Battle owner;

    [SerializeField] private Util_Content Util_Content;

    [SerializeField] private Transform cardContainer;
    [SerializeField] private GameObject cardItemPrefab;

    /// <summary>编辑模式：仅在编辑模式下点击卡牌会切换出战状态。</summary>
    private bool editable;

    private readonly List<CardItem> spawned = new List<CardItem>();
    private readonly List<RectTransform> spawnedRects = new List<RectTransform>();

    /// <summary>本面板对应的角色数据。未 Init 或未播种时返回 null。</summary>
    protected CharacterDeckData Data =>
        owner == null ? null : DeckRepository.Get(owner.characterId);

    /// <summary>
    /// 本面板要显示的条目列表。基类默认给"所有卡牌"；
    /// BattleDeckContent 覆写为"出战卡组"。
    /// </summary>
    protected virtual IReadOnlyList<CardEntry> GetSource()
    {
        return Data?.cards;
    }

    /// <summary>
    /// setEditable：编辑模式下点击卡牌才生效。基类默认接受；
    /// BattleDeckContent 也可覆写做差异化（这里保持同一行为）。
    /// </summary>
    public virtual void SetEditable(bool value)
    {
        editable = value;
    }

    public bool Editable => editable;

    public void Init(Character_Battle character)
    {
        owner = character;

        // 播种：仅当该 characterId 还没有数据时才播种（种子来自 DeckSeedSO）
        if (character != null)
            DeckRepository.GetOrCreate(character.characterId);

        RefreshDeck();
    }

    public void RefreshDeck()
    {
        ClearCards();

        IReadOnlyList<CardEntry> list = GetSource();
        if (list == null) return;

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            AddCard(list[i], i);
        }

        if (Util_Content != null) Util_Content.Refresh(spawnedRects);
    }

    /// <summary>
    /// 只重刷某一张的出战边框，不做全量重建。
    /// 左右两个面板各持有一份 Item，因此切换后需要两边都刷。
    /// </summary>
    public void RefreshSingle(CardEntry entry)
    {
        if (entry == null) return;

        for (int i = 0; i < spawned.Count; i++)
        {
            CardItem item = spawned[i];
            if (item == null) continue;

            CardItem_Bag_World world = item as CardItem_Bag_World;
            if (world == null) continue;

            if (world.entry != entry) continue;
            world.SetBattleFrame(entry.inBattle);
        }
    }

    /// <summary>点击一张卡的回调（仅编辑模式下由 CardItem_Bag_World 调用）。</summary>
    public virtual void OnCardClicked(CardItem_Bag_World item)
    {
        if (!editable) return;                       // 非编辑模式：点击无效
        if (item == null || item.entry == null) return;

        // 只要点了卡（编辑模式下）就算有改动，与改前改后是否相同无关
        if (OnCardClickedNotify != null) OnCardClickedNotify();

        CharacterDeckData d = Data;
        if (d == null) return;

        bool changed = d.ToggleBattle(item.entry);
        if (!changed) return;

        // 左右两个面板各持有一份 Item，出战变动两边都要刷；
        // 由 UI_Panel_Deck 统一全量重刷（出战过滤 + 边框）。
        if (OnDeckChanged != null) OnDeckChanged();
        else RefreshSingle(item.entry);
    }

    /// <summary>出战变动回调。UI_Panel_Deck 注入，用于同时刷新左右两个面板。</summary>
    public System.Action OnDeckChanged;

    /// <summary>卡牌被点击的通知（编辑模式下，无论结果如何都会触发）。UI_Panel_Deck 用它置 dirty。</summary>
    public System.Action OnCardClickedNotify;

    private void AddCard(CardEntry entry, int index)
    {
        if (cardItemPrefab == null || cardContainer == null) return;
        if (entry == null || entry.so == null) return;

        GameObject go = Instantiate(cardItemPrefab, cardContainer);
        if (go == null) return;

        CardItem item = go.GetComponent<CardItem>();
        if (item == null)
        {
            Debug.LogError("[DeckContent] cardItemPrefab 上没有 CardItem 组件，已销毁并跳过");
            Destroy(go);
            return;
        }

        item.Init(new CardRuntime(entry.so), index);

        // 出战染色 + 绑定条目 + 点击回调（必须在 Init 之后，BindCard 会重刷 view）
        CardItem_Bag_World world = item as CardItem_Bag_World;
        if (world != null)
        {
            world.entry = entry;
            world.SetBattleFrame(entry.inBattle);
            world.SetClickHandler(this.OnCardClicked);
        }

        if (item.view != null)
        {
            item.view.SetDisable(false);
            item.view.SetHighlight(false);
        }

        spawned.Add(item);
        spawnedRects.Add(go.transform as RectTransform);
    }

    private void ClearCards()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] == null) continue;
            spawned[i].gameObject.SetActive(false);
            spawned[i].transform.SetParent(null);
            Destroy(spawned[i].gameObject);
        }
        spawned.Clear();
        spawnedRects.Clear();
    }
}
