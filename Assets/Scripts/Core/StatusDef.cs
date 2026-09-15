using System;

/// <summary>被状态修正的基础属性项。仅属性增减类状态使用。</summary>
public enum StatId
{
    None,
    Attack,
    Defense,
    Speed,
    CritRate,
    CritDamage,
}

/// <summary>状态的结算形态。决定内核用哪条支路处理它。</summary>
public enum StatusKind
{
    /// <summary>周期伤害：持有人每次行动开始前结算一次（灼烧→中毒→流血）。</summary>
    Dot,

    /// <summary>属性修正：按比例改攻/防/速/暴击（层数线性叠加）。</summary>
    AttributeModifier,

    /// <summary>受伤害放大：蛊蚀 +15%。</summary>
    DamageTakenAmplifier,

    /// <summary>减伤池：进入「增减伤池」，与增伤同池加算，下限 0。</summary>
    DamageReduce,

    /// <summary>增伤池。</summary>
    IncreaseDamage,

    /// <summary>护盾：带余量，优先抵扣伤害，扣光即消失（不参与属性修正）。</summary>
    Shield,

    /// <summary>反震：受击时按**实际扣除生命值**反弹。</summary>
    Thorns,
}

/// <summary>
/// 状态规则**常量表** —— 纯 C#，不引用任何 UnityEngine 类型
/// （将来整体移入「禁引擎引用」的 LanJie.Core 程序集）。
///
/// 唯一职责：把《卡牌属性文档》§3.1 / §3.2 已经**定死**的常数集中到唯一一处。
///
/// 为什么这些数字写代码而不进配表：
///   它们是**规则**，不是**参数**。文档已给出确定值，策划没有调整空间；
///   一旦允许在配表里各填一份，同一份文档就会被抄成 N 份，漂移只是时间问题。
///   配表负责的是「哪张卡施加哪个状态、几层」——那部分在 CardItemSO / EffectDef 里。
///
/// 数值口径（易错点，务必按此理解）：<see cref="Ratio"/> 返回**带符号**值。
///   属性修正类：负数 = 降低（破防 -0.25 表示防御 -25%）
///   数量类：正数 = 每次/每层的量（灼烧 0.15 表示 施加者攻击力 × 0.15）
/// </summary>
public static class StatusDef
{
    #region 文档常量（改这里之前先改《卡牌属性文档》）

    //---- 8 种附负 · §3.1 ----
    const float BurnRatio = 0.15f;    //灼烧：施加者攻击力 × 0.15
    const float PoisonRatio = 0.01f;  //中毒：目标最大生命 × 1%（每层每次）
    const float BleedRatio = 0.20f;   //流血：施加者攻击力 × 0.20
    const float ArmorBreakRatio = 0.25f;
    const float SlowRatio = 0.20f;
    const float WeakenRatio = 0.20f;
    const float GuCorrosionRatio = 0.15f;
    const float ColdStagnationRatio = 0.10f;

    //---- 技能牌通用 · §3.2 ----
    const float ShieldAttackRatio = 1.20f;  //护盾 = 自身攻击力 × 1.2
    const float DamageReduceRatio = 0.30f;   //伤害减免 30%
    const float StatBoostRatio = 0.20f;      //属性增幅 20%
    const float StatCutRatio = 0.15f;        //自身减益 15%
    const float ThornsRatio = 0.30f;         //反震 30%
    const float CritDamageBoostRatio = 0.25f;//暴伤 +25%（40 燃魂爆血）

    #endregion

    /// <summary>该状态的值是否由文档定死（8 种附负）。定死的状态不接受配表覆盖。</summary>
    public static bool IsDocumentFixed(StatusId id) => id switch
    {
        StatusId.Burn or StatusId.Poison or StatusId.Bleed or StatusId.ArmorBreak
            or StatusId.Slow or StatusId.Weaken or StatusId.GuCorrosion or StatusId.ColdStagnation => true,
        _ => false,
    };

    public static StatusKind Kind(StatusId id) => id switch
    {
        StatusId.Burn or StatusId.Poison or StatusId.Bleed => StatusKind.Dot,
        StatusId.GuCorrosion => StatusKind.DamageTakenAmplifier,
        StatusId.DecreaseDamage => StatusKind.DamageReduce,
        StatusId.IncreaseDamage => StatusKind.IncreaseDamage,
        StatusId.Shield => StatusKind.Shield,
        StatusId.Thorns => StatusKind.Thorns,
        StatusId.None => StatusKind.AttributeModifier,
        _ => StatusKind.AttributeModifier,
    };

    /// <summary>
    /// 数值。**带符号**：属性修正类负数表示降低；数量类正数表示每次/每层的量。
    /// 返回 0 表示「该状态的值必须由效果自带 magnitude 提供」（如增伤池，文档未定值）。
    /// </summary>
    public static float Ratio(StatusId id) => id switch
    {
        //---- 8 种附负 ----
        StatusId.Burn => BurnRatio,
        StatusId.Poison => PoisonRatio,
        StatusId.Bleed => BleedRatio,
        StatusId.ArmorBreak => -ArmorBreakRatio,
        StatusId.Slow => -SlowRatio,
        StatusId.Weaken => -WeakenRatio,
        StatusId.GuCorrosion => GuCorrosionRatio,
        StatusId.ColdStagnation => -ColdStagnationRatio,

        //---- 自保 ----
        StatusId.Shield => ShieldAttackRatio,
        StatusId.DecreaseDamage => -DamageReduceRatio,
        StatusId.Thorns => ThornsRatio,

        //---- 属性增减 ----
        StatusId.AttackUp => StatBoostRatio,
        StatusId.DefenseUp => StatBoostRatio,
        StatusId.SpeedUp => StatBoostRatio,
        StatusId.CritRateUp => StatBoostRatio,
        StatusId.CritDamageUp => CritDamageBoostRatio,
        StatusId.AttackDown => -StatCutRatio,
        StatusId.DefenseDown => -StatCutRatio,
        StatusId.SpeedDown => -StatCutRatio,
        StatusId.CritRateDown => -StatCutRatio,
        StatusId.CritDamageDown => -StatCutRatio,

        _ => 0f,
    };

    /// <summary>被修正的属性项；非属性修正类返回 None。</summary>
    public static StatId Attribute(StatusId id) => id switch
    {
        StatusId.ArmorBreak or StatusId.DefenseUp or StatusId.DefenseDown => StatId.Defense,
        StatusId.Slow or StatusId.ColdStagnation or StatusId.SpeedUp or StatusId.SpeedDown => StatId.Speed,
        StatusId.Weaken or StatusId.AttackUp or StatusId.AttackDown => StatId.Attack,
        StatusId.CritRateUp or StatusId.CritRateDown => StatId.CritRate,
        StatusId.CritDamageUp or StatusId.CritDamageDown => StatId.CritDamage,
        _ => StatId.None,
    };

    /// <summary>时长（按**持有者**的行动次数计）。施加当次不扣减，从下次自身行动结束起算。</summary>
    public static int Duration(StatusId id) => id switch
    {
        StatusId.Poison => 3,      //中毒持续 3 次行动（§3.1）
        StatusId.None => 0,
        _ => 2,                    //其余一律 2 次行动
    };

    /// <summary>层数上限。护盾 / 减伤 / 反震 / 属性增减不叠层，恒为 1。</summary>
    public static int StackCap(StatusId id) => id switch
    {
        StatusId.Poison => 5,
        StatusId.Burn or StatusId.Bleed or StatusId.GuCorrosion => 3,
        StatusId.ArmorBreak or StatusId.Slow or StatusId.Weaken or StatusId.ColdStagnation => 2,
        _ => 1,
    };

    /// <summary>数值基数来源。决定 Ratio 乘在谁身上。</summary>
    public static ScalingSource Scaling(StatusId id) => id switch
    {
        StatusId.Burn or StatusId.Bleed => ScalingSource.CasterAttack,
        StatusId.Poison => ScalingSource.TargetMaxHp,
        StatusId.Shield => ScalingSource.SelfAttack,
        _ => ScalingSource.Fixed,
    };

    public static bool IsDot(StatusId id) =>
        id is StatusId.Burn or StatusId.Poison or StatusId.Bleed;

    /// <summary>是否占用状态栏（护盾 / 反震 / 增减伤池 / 属性增减 / 附负都占用）。</summary>
    public static bool ShowsInStatusBar(StatusId id) => id != StatusId.None;

    /// <summary>状态栏排序权重（附负按《卡牌属性文档》§3.1 顺序 1–8，其余靠后）。</summary>
    public static int SortOrder(StatusId id) => id switch
    {
        StatusId.Burn => 1,
        StatusId.Poison => 2,
        StatusId.Slow => 3,
        StatusId.ArmorBreak => 4,
        StatusId.Weaken => 5,
        StatusId.Bleed => 6,
        StatusId.GuCorrosion => 7,
        StatusId.ColdStagnation => 8,
        StatusId.Shield => 20,
        StatusId.DecreaseDamage => 21,
        StatusId.IncreaseDamage => 22,
        StatusId.Thorns => 23,
        _ => 99,
    };
}
