#region 卡牌相关枚举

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
    None,        //无词条：打出进弃牌；不打出留在手牌
    Consume,     //消耗：打出本局永久移除
    Void,        //虚无：行动结束未打出，自动消耗离场（负面牌禁用）
    Flow         //流动：行动结束未打出，进入弃牌区循环
}

public enum SkillSubType
{
    None,        //非技能牌（攻击牌 / 负面牌）
    BuffAssist,  //增益辅助（无代价）
    RiskCost     //风险代价（双刃剑，自损换收益）
}

#endregion


