using System;
using UnityEngine;

/// <summary>
/// **单条效果** —— 可序列化结构体，内联在卡的 <c>effects</c> 列表里，**不为它单独建资产**。
///
/// 为什么是结构体而不是 SO：一张卡的效果列表只有 1–2 条，全项目加起来不过几十条；
/// 每条都建资产会让 Project 窗口里堆出上百个只有三个字段的小文件，而它们从不被复用。
/// 真正需要「共享 + 图标 + 文案」的是**状态**，那部分由 BuffSO 承担（见 BuffSO 注释）。
///
/// 一张卡 = 一串效果，按列表顺序结算（《卡牌对战玩法设计》Step3 的出牌结算顺序）：
///   41 焚身引劫 → [ SelfDamage(最大生命×15%) , Damage(×3.0, 不可暴击) ]
///   32 枯荣逆生 → [ ApplyStatus(Poison, 自身, 1层) , Heal(最大生命×20%) ]
///   51 灵脉逆流 → [ SelfDamage(最大生命×10%) , ActionValuePenalty(0.5) ]
///
/// **状态类效果直接引用 BuffSO 资产，不填 StatusId 枚举**（2026-09-14 定）：
///   配表时从 Project 窗口把 `Buff_Burn` 拖进来即可，看得见图标与名字，Unity 还会
///   随资产维护引用完整性（资产被删会显式报 Missing，而不是枚举静默指错）。
///   为避免「两份真相」，本结构**不序列化 StatusId** —— 需要枚举值时读 <see cref="Status"/>。
/// </summary>
[Serializable]
public struct EffectDef
{
    [Tooltip("这一条效果要做什么。见 EffectType")]
    public EffectType effectType;

    [Tooltip("作用对象。留 Auto 之外的默认值不会出错——OnValidate 会按卡类推导并提示")]
    public BuffTarget target;

    [Tooltip("数值。含义由 scaling 决定：属性增减填百分比（0.2 = +20%），数量类填个数")]
    public float magnitude;

    [Tooltip("magnitude 的基数来源。固定值/百分比选 Fixed")]
    public ScalingSource scaling;

    [Header("仅 effectType = ApplyStatus / StatBuff / SelfDebuff 需要")]
    [Tooltip("要施加的状态资产（拖 Assets/Data/Buff/Buff_*）。同时决定状态栏槽位、图标与文案")]
    public BuffSO buff;

    [Tooltip("施加层数")]
    [Min(1)] public int stackCount;

    [Tooltip("覆盖状态的文档时长；0 = 用 StatusDef 的文档值（推荐留 0）")]
    public int durationOverride;

    [Header("仅 effectType = Pollution 需要")]
    [Tooltip("污染落在对方手牌还是牌库。手牌满 10 张时规则上强制改落牌库")]
    public PollutionSlot pollutionSlot;

    [Tooltip("污染放入的负面牌卡号（《卡池表》46–53）")]
    public int pollutionCardId;

    [Header("仅 effectType = Proliferate 需要")]
    [Tooltip("增殖放入【自己】牌库的负面牌卡号（52 劫影增殖 → 46 心魔杂念 ×2）")]
    public int proliferateCardId;

    [Header("条件（可选）")]
    [Tooltip("附加条件说明，如「目标带灼烧时 ×1.5」；无条件留空。仅作注释，判定逻辑在代码")]
    public string condition;

    [Tooltip("条件满足时的额外倍率；无条件填 1")]
    public float conditionalMultiplier;

    //==================== 只读派生 ====================

    /// <summary>
    /// 施加的状态标识。**不序列化**，一律从 <see cref="buff"/> 取 ——
    /// 这样「拖了哪个 BuffSO」与「施加哪个状态」不可能对不上。
    ///
    /// 这是 Data → Core 的唯一边界值：战斗内核（LanJie.Core，禁引擎引用）
    /// 只认这个枚举，永远不碰 <see cref="BuffSO"/> 资产本身。
    /// </summary>
    public StatusId Status => buff != null ? buff.statusId : StatusId.None;

    /// <summary>状态类效果（需要 BuffSO）才为 true，供校验与配表工具判断。</summary>
    public bool NeedsBuff => effectType == EffectType.ApplyStatus
                          || effectType == EffectType.StatBuff
                          || effectType == EffectType.SelfDebuff;

    //==================== 校验 =====================

    /// <summary>
    /// 配表期校验。由 CardItemSO.OnValidate 逐条调用。
    /// 宁可在这里拦住，也不要等战斗跑起来才发现某一格没填。
    /// </summary>
    public void Validate(string cardName, int index)
    {
        string ctx = $"[卡牌 {cardName} · 效果 {index}] {effectType}";

        if (effectType == EffectType.None)
            Debug.LogWarning($"{ctx}：未选择 effectType，该条不会生效。");

        // 状态类必须拖入 BuffSO 资产
        if (NeedsBuff && buff == null)
            Debug.LogWarning($"{ctx}：需要状态资产（buff），当前为空，该条不会生效。");

        // 反向：非状态类不该拖 BuffSO（拖了也不读，属配表噪音）
        if (!NeedsBuff && buff != null)
            Debug.LogWarning($"{ctx}：非状态类效果拖了 buff = {buff.name}，不会被读取。");

        // BuffSO 自身没选状态（BuffSO.OnValidate 也会报，此处是绑定后的连带拦截）
        if (NeedsBuff && buff != null && buff.statusId == StatusId.None)
            Debug.LogWarning($"{ctx}：{buff.name} 的 statusId 未选，施加后无状态可挂。");

        // 污染必须指定牌号与落点
        if (effectType == EffectType.Pollution && pollutionCardId <= 0)
            Debug.LogWarning($"{ctx}：污染施加未填 pollutionCardId。");

        if (effectType == EffectType.Proliferate && proliferateCardId <= 0)
            Debug.LogWarning($"{ctx}：增殖未填 proliferateCardId。");

        // 百分比类不宜写成绝对值。
        // 判据是 magnitude 而不是 scaling：状态的基数来源由 StatusDef.Scaling(Status) 决定
        // （灼烧/流血→CasterAttack、中毒→TargetMaxHp、护盾→SelfAttack、其余→Fixed），
        // 所以 ApplyStatus 把 scaling 留成默认的 Fixed 是正确的，不该告警；
        // 真正要拦的是「把数值填进 magnitude」——那会与 StatusDef 的文档常量变成两份真相。
        if (effectType == EffectType.ApplyStatus && magnitude != 0f)
            Debug.LogWarning($"{ctx}：ApplyStatus 不读 magnitude —— 数值以 StatusDef 的文档常量为准，请留 0。");

        // 文档定死的 8 种附负不接受覆盖
        if (NeedsBuff && StatusDef.IsDocumentFixed(Status) && magnitude != 0f)
            Debug.LogWarning($"{ctx}：【{Status}】的数值由《卡牌属性文档》§3.1 定死，magnitude 应留 0。");

        if (conditionalMultiplier != 0f && conditionalMultiplier != 1f && string.IsNullOrWhiteSpace(condition))
            Debug.LogWarning($"{ctx}：填了 conditionalMultiplier 却没写 condition，后续无从判定。");
    }
}
