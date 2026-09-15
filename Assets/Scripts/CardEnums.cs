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

#region 效果与状态枚举（口径对齐《卡牌属性文档》§3.1 / §3.2）

/// <summary>
/// **动作**类型 —— 「这一条效果要做什么」。
///
/// 与 <see cref="StatusId"/> 的分工（这是整个效果体系最重要的一条分界）：
///   EffectType —— 动作：造成伤害、抽取卡牌、施加状态、清除护盾…… 一次性发生
///   StatusId   —— 状态：灼烧、破防、护盾…… 挂在单位身上持续若干个行动
///
/// 二者的接口只有一个：EffectType.ApplyStatus（把某个 StatusId 挂上去）。
/// 这样「动作清单」和「状态清单」各自封闭，加一种状态不必改动作清单。
/// </summary>
public enum EffectType
{
    None,

    //==== 输出类 ====
    Damage,             //造成伤害（倍率见 CardItemSO.baseMultiplier，段数见 hitCount）
    Thorns,             //反震：挂自身，受击时按**实际扣除生命值**反弹
    Pollution,          //污染施加：向对方手牌/牌库放入负面牌（双向，不可净化）

    //==== 状态施加类 ====
    ApplyStatus,        //施加一个 StatusId（附负 / 属性增减 / 增减伤池），层数与时长见 StatusDef
    StatBuff,           //属性增幅（自身，简化写法，等价于 ApplyStatus + AttackUp/DefenseUp/...）
    SelfDebuff,         //自身减益（自身，简化写法，等价于 ApplyStatus + AttackDown/...）

    //==== 自保与资源类 ====
    Shield,             //生成护盾（有余量的状态，扣光即消失）
    Heal,               //生命自愈
    Draw,               //卡组调控：抽牌
    Discard,            //强制弃牌
    Cleanse,            //状态净化：只清「状态」，不清手牌/牌库里的负面牌
    ShieldBreak,        //护盾清除

    //==== 自损与惩罚类 ====
    SelfDamage,         //自身扣血（最低保留 1 点，不致死）
    ActionValuePenalty, //行动值后退：折算为「下一次行动间隔的延长比例」
    Proliferate,        //增殖：向自己牌库放入负面牌
}

/// <summary>
/// **状态**标识 —— 同时也是状态栏的**槽位标识**。
///
/// 一个 StatusId 一个槽位：同名状态叠层，不同名状态各占一格。
/// 属性增减按**属性**分成独立枚举值（而不是用「属性项 + 正负号」表达），
/// 这样「攻击 +20%」与「防御 +20%」天然是两个槽位，不会互相覆盖 ——
/// 38 燃血诀（攻击 +20%）与 42 厚土诀（防御 +20%）可以同时挂在同一单位上。
///
/// 数值、时长、层数上限一律取自 StatusDef 的文档常量表，不在这里写。
/// </summary>
public enum StatusId
{
    None,

    //==== 8 种附负（《卡牌属性文档》§3.1，100% 命中，无抵抗判定）====
    Burn,               //灼烧：施加者攻击力 × 0.15 / 次，2 次行动，最多 3 层
    Poison,             //中毒：目标最大生命 × 1% / 层 / 次，3 次行动，最多 5 层
    Bleed,              //流血：施加者攻击力 × 0.20 / 次，2 次行动，最多 3 层
    ArmorBreak,         //破防：防御 -25%，2 次行动，最多 2 层
    Slow,               //迟缓：速度 -20%，2 次行动，最多 2 层
    Weaken,             //虚弱：攻击 -20%，2 次行动，最多 2 层
    GuCorrosion,        //蛊蚀：受到的所有伤害 +15%，2 次行动，最多 3 层
    ColdStagnation,     //寒滞：速度 -10%，2 次行动，最多 2 层

    //==== 增减伤池（效果类型中的「增减伤」由此承载）====
    IncreaseDamage,     //增伤
    DecreaseDamage,     //减伤：36 柔水卸力 -30%，2 次自身行动

    //==== 自保类状态 ====
    Shield,             //护盾：有余量、可被打破，持续 2 次自身行动
    Thorns,             //反震：30%，持续 2 次自身行动

    //==== 属性增减（每项属性各自成槽）====
    AttackUp,           //属性增幅 · 攻击 +20%（《卡牌属性文档》§3.2）
    AttackDown,         //自身减益 · 攻击 -15%（§3.2 风险代价）
    DefenseUp,
    DefenseDown,
    SpeedUp,
    SpeedDown,
    CritRateUp,         //属性增幅 · 暴击率 +20%
    CritRateDown,
    CritDamageUp,       //暴伤：40 燃魂爆血 +25%
    CritDamageDown,
}

/// <summary>效果施加给谁。缺省由卡类推导，也可显式指定（见 EffectDef.Validate 的提示）。</summary>
public enum BuffTarget
{
    Self,
    Opponent,
}

/// <summary>污染施加的落点。对方手牌满 10 张时，规则上强制改落牌库。见《卡牌属性文档》§3.1。</summary>
public enum PollutionSlot
{
    Hand,
    Deck,
}

/// <summary>
/// magnitude 的基数来源。这一列决定了「攻击力 × 1.2」「防御 × 6」这类效果
/// 不必为每张卡单独写代码 —— 配表即可覆盖。
/// </summary>
public enum ScalingSource
{
    /// <summary>固定值 / 百分比。属性增减类走这里（0.2 = +20%）。</summary>
    Fixed,

    /// <summary>自身攻击力。26 金刚护体：护盾 = 攻击 × 1.2。</summary>
    SelfAttack,

    /// <summary>自身防御力。44 磐基永固：护盾 = 防御 × 6。</summary>
    SelfDefense,

    /// <summary>自身最大生命。30 回春咒：回复 最大生命 × 15%。</summary>
    SelfMaxHp,

    /// <summary>目标最大生命。中毒：每层每次 目标最大生命 × 1%。</summary>
    TargetMaxHp,

    /// <summary>【施加者】攻击力。灼烧 攻击者攻击力 × 0.15、流血 × 0.20。
    /// 基数取**施加者**而不是目标 —— 所以运行时实例必须记录施加者。</summary>
    CasterAttack,

    /// <summary>本次实际造成的伤害。14 镜花水月：护盾 = 实际伤害 × 30%。</summary>
    ActualDamage,
}

#endregion
