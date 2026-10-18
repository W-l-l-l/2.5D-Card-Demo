using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 一条炼卡配方（数据源：03-数值设定/卡池/0006~0010 §五）。
///
/// 判定口径（严格按文档）：
///  1) 卡牌原料按卡号计张数，不看品质，且**必须与配方严格相等（不多不少）**；
///  2) 五行取值 = 投入的每件材料按 element_Metal/Wood/Water/Fire/Earth 逐项求和；
///  3) 五项各自落在 [min, max] 闭区间内才算成立。
///
/// 本类只存数据与判定，不做扣料 / 发卡（由 UI_Panel_Refine.Craft 负责）。
/// </summary>
[CreateAssetMenu(fileName = "CardRecipe_", menuName = "沧澜界/合成配方", order = 6)]
public class CardRecipeSO : ScriptableObject
{
    [Header("产物")]
    [Tooltip("产物卡号（CardItemSO.id）")]
    public int resultCardId;

    [Tooltip("产物张数")]
    public int resultCount = 1;

    [Header("卡牌原料（按卡号计，不看品质；必须严格相等）")]
    public List<CardCost> cardCosts = new List<CardCost>();

    [Header("五行门槛（材料 element_* 逐项求和后判定，闭区间）")]
    public ElementRange metal;
    public ElementRange wood;
    public ElementRange water;
    public ElementRange fire;
    public ElementRange earth;

    [Header("备注")]
    [Tooltip("出处：文档路径 / 章节，便于回溯")]
    [TextArea]
    public string note;

    /// <summary>
    /// 卡牌原料严格相等：每种张数相符，且不得多出任何一种卡。
    /// 同一卡号在表里写成多行时先归并，再做整体比对。
    /// </summary>
    public bool MatchesCards(IReadOnlyDictionary<int, int> provided)
    {
        Dictionary<int, int> need = new Dictionary<int, int>();
        if (cardCosts != null)
        {
            for (int i = 0; i < cardCosts.Count; i++)
            {
                CardCost cost = cardCosts[i];
                if (cost == null || cost.count <= 0) continue;

                need.TryGetValue(cost.cardId, out int sum);
                need[cost.cardId] = sum + cost.count;
            }
        }

        int needTotal = 0;
        foreach (KeyValuePair<int, int> kv in need) needTotal += kv.Value;

        int haveTotal = 0;
        if (provided != null)
        {
            foreach (KeyValuePair<int, int> kv in provided) haveTotal += kv.Value;
        }

        // 总张数不同 = 多投或漏投（只逐项比对会漏掉「配方外的卡」）
        if (needTotal != haveTotal) return false;

        foreach (KeyValuePair<int, int> kv in need)
        {
            if (!provided.TryGetValue(kv.Key, out int have)) return false;
            if (have != kv.Value) return false;
        }
        return true;
    }

    /// <summary>五行是否全部落在门槛内（材料逐项求和后调用）。</summary>
    public bool MatchesElements(float metalValue, float woodValue, float waterValue, float fireValue, float earthValue)
    {
        return metal.Contains(metalValue)
            && wood.Contains(woodValue)
            && water.Contains(waterValue)
            && fire.Contains(fireValue)
            && earth.Contains(earthValue);
    }
}

/// <summary>一项卡牌原料：卡号 + 张数。</summary>
[System.Serializable]
public class CardCost
{
    [Tooltip("卡号（CardItemSO.id）")]
    public int cardId;

    [Tooltip("张数")]
    public int count = 1;
}

/// <summary>一个五行的上下限（闭区间）。</summary>
[System.Serializable]
public struct ElementRange
{
    /// <summary>浮点容差：0.8 + 0.2 这类累加不应因误差判失败。</summary>
    private const float Epsilon = 0.0001f;

    public float min;
    public float max;

    public ElementRange(float min, float max)
    {
        this.min = min;
        this.max = max;
    }

    /// <summary>闭区间判定。</summary>
    public bool Contains(float value)
    {
        return value >= min - Epsilon && value <= max + Epsilon;
    }
}
