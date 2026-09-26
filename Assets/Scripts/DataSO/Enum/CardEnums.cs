#region 卡牌相关枚举

using UnityEngine;

public enum CardMainType
{
    Attack,     //攻击牌
    Skill,      //技能牌
    Negative    //负面牌（污染卡）
}

public enum ElementType
{
    Empty,
    Metal,
    Wood,
    Water,
    Fire,
    Earth
}

public enum CardQuality
{
    Common,     //普通，1.0
    Fine,       //精良，1.4
    Rare,       //稀有，1.9
    Peerless    //绝世，2.5
}

public enum CardExitTag
{
    None,        //无词条：打出进弃牌
    Consume,     //消耗：打出本局永久移除
    Void,        //虚无：行动结束未打出，自动消耗离场（负面牌禁用）
    Stay         //保留
}

[System.Serializable]
public class CardEffectData
{
    public EffectType effectType;

    [Tooltip("基础数值：伤害、治疗、护盾、抽牌数量等")]
    public float value;

    [Header("ApplyStatus要施加的buff")]
    public BuffSO buffSO;
    public int AddBuffStackCount;

    [Space]
    [Tooltip("【仅 RemoveStatus】要移除的状态ID")]
    public StatusId removeStatusId;
    public int removeBuffStackCount;

    [Header("增加卡牌")]
    public CardRuntime cardRuntime;
    // 后续可以继续加：卡牌状态SO、触发的效果索引等
}


#endregion