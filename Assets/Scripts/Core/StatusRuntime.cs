using System;

/// <summary>
/// 状态**运行时实例** —— 纯 C# 类，不继承 MonoBehaviour、不引用任何 UnityEngine 类型。
/// 这是刻意的：状态是战斗内核的一部分，将来整体移入「禁引擎引用」的 LanJie.Core。
///
/// 与两端的接口：
///   上游 BuffSO / StatusDef —— 静态规则（是什么状态、文档常量多少、上限几次）→ 只读
///   下游 Battle 状态容器    —— 每个单位一份列表，一个 StatusId 一个槽位
///
/// **不持有 BuffSO**：那是 Unity 资产，一旦持有，本类就再也进不了 Core。
/// 需要图标 / 名称 / 文案时，由表现层拿 Id 去 BuffLibrary 反查 —— 依赖方向单向。
/// </summary>
[Serializable]
public sealed class StatusRuntime
{
    /// <summary>状态标识，同时是状态栏槽位标识。同名状态叠层，不同名各占一格。</summary>
    public StatusId Id;

    /// <summary>当前层数。层数线性叠加（2 层破防 = 防御 -50%），不超 StatusDef.StackCap。</summary>
    public int Stacks = 1;

    /// <summary>
    /// 剩余行动次数。**按持有者（挂在这个单位身上的这一方）的行动次数计**，
    /// 不是按对手、也不是按秒。
    /// </summary>
    public int RemainingActions;

    /// <summary>
    /// 施加者单位 Id。灼烧 / 流血的伤害基数取**【施加者】**攻击力（ScalingSource.CasterAttack），
    /// 所以每个实例必须记住是谁给的 —— 这是最容易被漏掉、也最难事后补的一个字段。
    /// 无施加者概念的状态（护盾、属性增幅）填 -1。
    /// </summary>
    public int SourceUnitId = -1;

    /// <summary>
    /// 「施加当次不扣减」标记。规则口径：状态在施加的这一次行动不衰减，
    /// 从**下一次自身行动结束**时才开始倒计时。Step4 见到该标记只清除、不递减。
    /// </summary>
    public bool AppliedThisAction;

    /// <summary>
    /// 带余量的状态的当前余量。目前只有护盾用它（盾值被逐次消耗，扣光即消失）；
    /// 其余状态保持 0。
    /// </summary>
    public float PoolValue;

    /// <summary>
    /// 覆盖 StatusDef 的文档常量。0 = 用文档值。
    /// 用途：44 磐基永固「护盾 = 防御 × 6」与 26 金刚护体「护盾 = 攻击 × 1.2」共用 StatusId.Shield，
    /// 只有数值不同 —— 差别放在这里，而不是为它们各开一个 StatusId。
    /// </summary>
    public float OverrideMagnitude;

    /// <summary>覆盖文档时长。0 = 用文档值。</summary>
    public int OverrideDuration;

    public StatusRuntime() { }

    /// <param name="sourceUnitId">施加者单位 Id；无施加者的状态填 -1。</param>
    /// <param name="overrideMagnitude">0 表示采用 StatusDef 的文档常量。</param>
    /// <param name="overrideDuration">0 表示采用 StatusDef 的文档时长。</param>
    public StatusRuntime(StatusId id, int stacks, int sourceUnitId,
                         float overrideMagnitude = 0f, int overrideDuration = 0)
    {
        Id = id;
        Stacks = Math.Max(1, stacks);
        SourceUnitId = sourceUnitId;
        OverrideMagnitude = overrideMagnitude;
        OverrideDuration = overrideDuration;
        RemainingActions = Duration;
        AppliedThisAction = true;   // 施加当次不扣减
    }

    //==================== 只读派生量（一律问 StatusDef，不自己存一份）====================

    public StatusKind Kind => StatusDef.Kind(Id);
    public StatId Attribute => StatusDef.Attribute(Id);
    public int StackCap => StatusDef.StackCap(Id);

    /// <summary>单层数值。带符号，见 StatusDef.Ratio 的口径说明。</summary>
    public float Magnitude => OverrideMagnitude != 0f ? OverrideMagnitude : StatusDef.Ratio(Id);

    /// <summary>叠加后的总数值（属性修正类按层线性，DoT 也按层线性）。</summary>
    public float TotalMagnitude => Magnitude * Stacks;

    public ScalingSource Scaling => StatusDef.Scaling(Id);

    public int Duration => OverrideDuration > 0 ? OverrideDuration : StatusDef.Duration(Id);

    public bool IsDot => StatusDef.IsDot(Id);

    /// <summary>该实例是否已可视为失效（护盾被打空时同样成立）。</summary>
    public bool IsExpired => RemainingActions <= 0 || (Kind == StatusKind.Shield && PoolValue <= 0f);

    //==================== 状态变更 =====================

    /// <summary>重复施加同种状态：叠层（不超上限）并刷新持续次数。</summary>
    public void Reapply(int addStacks, int sourceUnitId, float overrideMagnitude = 0f)
    {
        Stacks = Math.Min(StackCap, Stacks + addStacks);
        RemainingActions = Duration;
        AppliedThisAction = true;
        if (sourceUnitId >= 0) SourceUnitId = sourceUnitId;   // 后来者接管施加者
        if (overrideMagnitude != 0f) OverrideMagnitude = overrideMagnitude;
    }

    /// <summary>
    /// 持有者一次行动结束时的倒计时。返回 true 表示该实例应当被移除。
    /// 施加当次调用只清标记、不递减（「施加当次不扣减」）。
    /// </summary>
    public bool TickOnHolderActionEnd()
    {
        if (AppliedThisAction)
        {
            AppliedThisAction = false;
            return false;
        }

        RemainingActions--;
        return RemainingActions <= 0;
    }

    public override string ToString() => $"{Id}×{Stacks}({RemainingActions})";
}
