using UnityEngine;

[CreateAssetMenu(fileName = "Buff_", menuName = "沧澜界/Buff", order = 10)]
public class BuffSO : ScriptableObject
{
    [Header("身份 —— 决定它占哪个状态槽位")]
    [Tooltip("状态标识。全项目一个 StatusId 只应有一个 BuffSO 资产，由 BuffLibrary 索引")]
    public StatusId statusId = StatusId.None;

    public string buffName;

    [TextArea(2, 4)]
    [Tooltip("状态栏悬浮与卡面提示文案")]
    public string description;

    [Tooltip("状态栏图标")]
    public Sprite icon;

    public int StackChangeperTurn;

    public string DisplayText => string.IsNullOrWhiteSpace(description) ? buffName : description;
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
}
