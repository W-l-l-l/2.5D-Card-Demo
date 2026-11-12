using UnityEngine;

[CreateAssetMenu(fileName = "Buff_", menuName = "沧澜界/Buff", order = 10)]
public class BuffSO : ScriptableObject
{
    [Header("身份 —— 决定它占哪个状态槽位")]
    [Tooltip("状态标识。全项目一个 StatusId 只应有一个 BuffSO 资产")]
    public StatusId statusId = StatusId.None;

    public string statusName;

    [TextArea(2, 4)]
    [Tooltip("状态栏悬浮与卡面提示文案")]
    public string description;

    [Tooltip("状态栏图标")]
    public Sprite icon;


    [Header("持续规则")]
    public bool isPermanent;        //是否永久存在
    public int defaultStackDecay;       //默认每回合衰减层数
    //public int durationTurn;        //持续回合数
    public int maxStack;            //层数上限

    [Header("结算时机")]
    public bool tickOnTurnStart;
    public bool tickOnTurnEnd;
    public bool tickOnBeAttack;
    public bool reduceStackAfterTick;

    public float baseEffectMultiplier;
    public float baseEffectValue;
    public EffectType effectType;

    public bool debuff;

    [Header("触发型")]
    [Tooltip("TriggerStatus 专用：层数达标时施加的状态。留空则不触发")]
    public BuffSO triggerBuff;
}


