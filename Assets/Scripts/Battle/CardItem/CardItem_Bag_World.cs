using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 背包/卡库里的世界空间卡牌。
///
/// 职责：
///  1) 出战边框染色（SetBattleFrame）；
///  2) 绑定数据条目（entry）；数据模型是 CardEntry（每张自带 inBattle）；
///  3) 编辑模式下点击切出战（IPointerClickHandler -> clickHandler）。
///
/// 纪律：本类不改 CardItem / CardItem_View，只用它们的 public 成员。
/// </summary>
public class CardItem_Bag_World : CardItem_Bag, IPointerClickHandler
{
    [System.NonSerialized]
    [Tooltip("本卡对应的运行时条目（含 inBattle）。由 DeckContent 在 Init 之后赋值，不参与序列化。")]
    public CardEntry entry;

    [Tooltip("该卡是否属于出战卡组。运行时由 DeckContent 赋值，不参与存档。")]
    public bool isBattleCard;

    [Tooltip("出战卡牌的边框颜色")]
    [SerializeField] private Color battleFrameColor = new Color(1f, 0.85f, 0.3f, 1f);

    [Tooltip("非出战卡牌的边框颜色")]
    [SerializeField] private Color normalFrameColor = Color.white;

    /// <summary>点击回调。由 DeckContent 注入；未注入时点击无效果。</summary>
    private Action<CardItem_Bag_World> clickHandler;

    /// <summary>
    /// 设置出战边框。由 DeckContent 在 item.Init 之后调用。
    /// 注意：必须在 Init 之后，因为 BindCard/RefreshAllView 会重刷 view。
    /// </summary>
    public void SetBattleFrame(bool inBattle)
    {
        isBattleCard = inBattle;

        if (view == null || view.CardFrame == null) return;
        view.CardFrame.color = inBattle ? battleFrameColor : normalFrameColor;
    }

    /// <summary>跨面板移动后由 DeckContent 调用，重取父级容器缓存。</summary>
    public void RebindContentNow()
    {
        RebindContent();
    }

    /// <summary>注入点击回调（DeckContent 在 AddCard 时调用）。</summary>
    public void SetClickHandler(Action<CardItem_Bag_World> handler)
    {
        clickHandler = handler;
    }

    /// <summary>
    /// 点击入口。只处理左键（右键不切换出战）。是否生效由 DeckContent 决定：
    /// 编辑模式切出战，非编辑模式请求查看详情。
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (clickHandler == null) return;
        clickHandler(this);
    }
}
