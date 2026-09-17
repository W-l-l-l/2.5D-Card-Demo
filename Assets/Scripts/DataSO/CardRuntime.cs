using System.Collections.Generic;

public class CardRuntime
{
    public CardItemSO cardItemSO;

    // 卡牌动态状态
    public bool IsSealed { get; set; }   //封印：无法打出
    public bool IsLocked { get; set; }  //锁定：不能弃牌、不能被移除
    public bool IsPlayable { get; private set; } //综合判定：当前能不能打出

    // 运行时临时修改的费用（临时增减费，不修改原始CardItemSO.baseCost）
    public int RuntimeCost { get; private set; }

    public CardRuntime(CardItemSO cardDef)
    {
        cardItemSO = cardDef;
        IsSealed = false;
        IsLocked = false;
        RuntimeCost = cardDef.baseCost;
        //RefreshPlayable();
    }

    /// <summary>
    /// 刷新是否可打出的判定
    /// 判定条件：未封印 + 费用满足（外部传入当前角色拥有的费用）
    /// </summary>
    public void RefreshPlayable(int currentEnergy)
    {
        if (IsSealed)
        {
            IsPlayable = false;
            return;
        }
        IsPlayable = currentEnergy >= RuntimeCost;
    }

    /// <summary>
    /// 修改临时费用（ModifyCost效果用）
    /// </summary>
    public void SetRuntimeCost(int newCost)
    {
        RuntimeCost = newCost;
        //费用改动后立刻重新判定能否打出
        RefreshPlayable(0);
    }

    /// <summary>
    /// 重置临时费用，恢复为卡牌基础费用
    /// </summary>
    public void ResetRuntimeCost()
    {
        RuntimeCost = cardItemSO.baseCost;
    }
}
public enum CardZone
{
    Deck,       //牌库
    Hand,       //手牌
    Discard,    //弃牌区
    Exile       //放逐区
}