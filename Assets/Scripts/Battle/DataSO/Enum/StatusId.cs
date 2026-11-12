public enum StatusId
{
    None,
    //附负
    Burn,
    Poison,
    Bleed,
    ArmorBreak,
    Slow,
    Weaken,
    GuCorrosion,
    ColdStagnation,
    //增减伤池
    IncreaseDamage,
    DecreaseDamage,
    //自保
    Shield,
    Thorns,
    //属性增减
    AttackUp,
    AttackDown,
    DefenseUp,
    DefenseDown,
    SpeedUp,
    SpeedDown,
    CritRateUp,
    CritRateDown,
    CritDamageUp,
    CritDamageDown,

    // 五行元素状态（23-28）：编号即 StatusId，只能尾部追加
    ShieldBreak,   // 23 破盾
    Toxin,         // 24 中毒（新，不复用 Poison=2）
    Ignite,        // 25 着火（新，不复用 Burn=1）
    Drowning,      // 26 溺水
    Buried,        // 27 掩埋
    Stun,          // 28 眩晕
}