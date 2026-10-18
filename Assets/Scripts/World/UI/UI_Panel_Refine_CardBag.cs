using System;
using UnityEngine;

/// <summary>炼卡页的卡牌界面：滑入后显示该角色的全部卡牌，并把点卡事件转给炼卡页。</summary>
public class UI_Panel_Refine_CardBag : UI_Panel_Move
{
    [SerializeField] private DeckContent content;

    /// <summary>用户点了列表里的一张卡（参数就是被点的卡）。</summary>
    public event Action<CardItem_Bag_World> CardPicked;

    /// <summary>绑定角色并重建卡牌列表；content 未赋值时只滑入空面板。</summary>
    public void Init(Character_Battle character)
    {
        if (content == null)
        {
            Debug.LogError("[RefineCardBag] content 未赋值，卡牌列表不会显示");
            return;
        }

        content.SetHoverTooltip(false);   // 炼卡页不弹卡牌 tooltip；必须在 Init 之前，AddCard 才读得到
        content.Init(character);
        content.OnCardInspect = OnCardInspect;
    }

    /// <summary>把一张卡从列表摘掉（不销毁 GameObject），失败返回 false。</summary>
    public bool Detach(CardItem_Bag_World item)
    {
        return content != null && content.DetachCard(item);
    }

    /// <summary>把一张卡放回列表（槽里被替换 / 退回时用）。</summary>
    public void Restore(CardItem_Bag_World item)
    {
        if (content != null) content.RestoreCard(item);
    }

    /// <summary>重建列表（退出卡牌模式时把槽里的卡放回卡库）。</summary>
    public void Reload()
    {
        if (content != null) content.RefreshDeck();
    }

    private void OnCardInspect(CardItem_Bag_World item)
    {
        CardPicked?.Invoke(item);
    }
}
