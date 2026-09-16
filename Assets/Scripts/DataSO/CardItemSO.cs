using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 一张卡的**全部卡面数据**。字段与《卡池表》《卡牌属性文档》逐一对齐。
///
/// 一条纪律：**代码里不得出现任何游戏数值**。
/// 卡号、倍率、段数、效果、词条——全在这里配，战斗内核只读不写。
/// </summary>
[CreateAssetMenu(fileName = "Card_", menuName = "沧澜界/卡牌", order = 0)]
public class CardItemSO : ScriptableObject
{
    [Header("身份")]
    [Tooltip("卡号 1–53，全项目唯一，与《卡池表》一致（污染/增殖按卡号引用，不能空）")]
    public int id;

    [Tooltip("卡名")]
    public string cardName;

    [Tooltip("描述")]
    [TextArea]
    public string description;

    [Header("美术")]
    public Sprite cardArt;
    public Sprite frameSprite;

    [Header("分类")]
    [Tooltip("攻击 / 技能 / 负面")]
    public CardMainType cardMainType;

    [Tooltip("技能牌子类：增益辅助 / 风险代价。攻击牌与负面牌留 None")]
    public SkillSubType skillSubType;

    [Tooltip("五行；负面牌留 Empty")]
    public ElementType elementType;

    [Tooltip("品质；负面牌留 Common 即可（负面牌无色无品质，界面上不显示品质框）")]
    public CardQuality cardQuality;

    [Header("数值（《卡牌属性文档》§2）")]
    [Tooltip("基础倍率 = 最终倍率，直接代入伤害公式；品质倍率只是设计标尺，不二次相乘")]
    public float baseMultiplier = 1f;

    [Tooltip("段数。多段卡逐段独立结算（12 叠浪三连 0.7×3、18 火雨流星 1.1×2）")]
    [Min(1)] public int hitCount = 1;

    [Tooltip("离场词条。负面牌禁止选 Void（虚无）")]
    public CardExitTag exitTag;

    [Header("效果（按列表顺序结算）")]
    [Tooltip("一张卡 = 一串效果。攻击牌的附负、技能牌的增益/代价、负面牌的惩罚都填这里")]
    public List<EffectDef> effects = new List<EffectDef>();
}
