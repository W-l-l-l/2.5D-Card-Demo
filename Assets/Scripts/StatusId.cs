#region 效果与状态枚举（口径对齐《卡牌属性文档》§3.1 / §3.2）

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

#endregion
