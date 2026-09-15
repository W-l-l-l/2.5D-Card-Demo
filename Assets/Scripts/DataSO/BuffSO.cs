using UnityEngine;

/// <summary>
/// 状态资产 —— **它不是效果，是「状态槽位的名片」**。
///
/// 三层各管一段，不要互相串（这是整套状态体系的设计主线）：
///
/// | 层 | 类型 | 管什么 | 例子 |
/// |---|---|---|---|
/// | 规则 | <see cref="StatusDef"/> | 文档定死的常量、时长、层数上限 | 灼烧 0.15 / 2 次 / 3 层 |
/// | 名片 | <c>BuffSO</c>（本类） | 占哪个槽位、叫什么、什么图标、什么文案 | 灼烧 = StatusId.Burn + 火图标 |
/// | 数值 | <see cref="EffectDef"/> | 哪张卡施加、几层、什么基数 | 6 缠藤击 → Burn ×1 层 |
///
/// **本类不含任何数值字段**，这是刻意的：
///   数值要么由《卡牌属性文档》定死（8 种附负、属性增减、减伤），
///   要么是「卡」的属性（26 护盾 = 攻击×1.2 vs 44 护盾 = 防御×6 是两张卡的差别）。
///   两种情况下，把数值放进状态资产都只会制造「改了没生效」的困惑。
///
/// 运行时**不持有**本对象 —— <see cref="StatusRuntime"/> 只存 StatusId，
/// 表现层拿 Id 去 <see cref="BuffLibrary"/> 反查名称与图标。依赖方向单向：View → Data。
///
/// **谁持有本对象**：只有配表期与表现层。卡（<see cref="EffectDef"/>）把状态类效果
/// **直接绑定到本资产**（拖拽引用，看得见图标与名字）；而运行时一律降级为 StatusId ——
/// 这条分界就是「Data 可抱资产、Core 只认枚举」。
/// </summary>
[CreateAssetMenu(fileName = "Buff_", menuName = "沧澜界/Buff", order = 10)]
public class BuffSO : ScriptableObject
{
    [Header("身份 —— 决定它占哪个状态槽位")]
    [Tooltip("状态标识。全项目一个 StatusId 只应有一个 BuffSO 资产，由 BuffLibrary 索引")]
    public StatusId statusId = StatusId.None;

    [Header("展示（状态栏 + 悬浮提示）")]
    [Tooltip("显示名：灼烧 / 破防 / 护盾 …")]
    public string buffName;

    [TextArea(2, 4)]
    [Tooltip("状态栏悬浮与卡面提示文案")]
    public string description;

    [Tooltip("状态栏图标")]
    public Sprite icon;

    //==================== 只读派生（一律问 StatusDef，这里不存第二份）====================

    /// <summary>该状态的结算形态。</summary>
    public StatusKind Kind => StatusDef.Kind(statusId);

    /// <summary>是否周期伤害（灼烧 / 中毒 / 流血）。UI 用它决定图标是否显示层数。</summary>
    public bool IsDot => StatusDef.IsDot(statusId);

    /// <summary>是否占用状态栏。护盾 / 反震 / 增减伤池 / 属性增减 / 附负都占用。</summary>
    public bool ShowsInStatusBar => StatusDef.ShowsInStatusBar(statusId);

    /// <summary>状态栏排序权重，小者靠前。附负按《卡牌属性文档》§3.1 顺序 1–8。</summary>
    public int SortOrder => StatusDef.SortOrder(statusId);

    /// <summary>该状态是否需要显示层数（层数上限 > 1 才显示「×N」）。</summary>
    public bool ShowsStacks => StatusDef.StackCap(statusId) > 1;

    /// <summary>文案兜底：没填 description 时用名称，避免状态栏出现空白 tooltip。</summary>
    public string DisplayText => string.IsNullOrWhiteSpace(description) ? buffName : description;

#if UNITY_EDITOR
    void OnValidate()
    {
        if (statusId == StatusId.None)
            Debug.LogWarning($"[BuffSO] {name}：statusId 未选。该资产不会被任何效果引用。", this);

        if (string.IsNullOrWhiteSpace(buffName))
            Debug.LogWarning($"[BuffSO] {name}：buffName 未填，状态栏会显示为空。", this);

        if (icon == null)
            Debug.LogWarning($"[BuffSO] {name}：icon 未填，演示时状态栏会缺图标。", this);

        // 文档定死的状态，名称应当与文档一致，避免同一状态出现两种叫法
        string official = OfficialName(statusId);
        if (official != null && buffName != official && !string.IsNullOrWhiteSpace(buffName))
            Debug.LogWarning($"[BuffSO] {name}：buffName 建议与《卡牌属性文档》一致，应为「{official}」。", this);

        // 文件名与状态不符时提示（资产按 Buff_状态 命名，便于在 Project 窗口里找）
        if (statusId != StatusId.None && name != "Buff_" + statusId)
            Debug.LogWarning($"[BuffSO] {name}：建议改名为「Buff_{statusId}」。", this);
    }

    static string OfficialName(StatusId id) => id switch
    {
        StatusId.Burn => "灼烧",
        StatusId.Poison => "中毒",
        StatusId.Bleed => "流血",
        StatusId.ArmorBreak => "破防",
        StatusId.Slow => "迟缓",
        StatusId.Weaken => "虚弱",
        StatusId.GuCorrosion => "蛊蚀",
        StatusId.ColdStagnation => "寒滞",
        StatusId.IncreaseDamage => "增伤",
        StatusId.DecreaseDamage => "减伤",
        StatusId.Shield => "护盾",
        StatusId.Thorns => "反震",
        StatusId.AttackUp => "攻击增幅",
        StatusId.AttackDown => "攻击衰竭",
        StatusId.DefenseUp => "防御增幅",
        StatusId.DefenseDown => "防御衰竭",
        StatusId.SpeedUp => "速度增幅",
        StatusId.SpeedDown => "速度衰竭",
        StatusId.CritRateUp => "暴击增幅",
        StatusId.CritRateDown => "暴击衰竭",
        StatusId.CritDamageUp => "暴伤增幅",
        StatusId.CritDamageDown => "暴伤衰竭",
        _ => null,
    };
#endif
}
