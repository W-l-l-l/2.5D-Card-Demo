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

    [Header("范围")]
    [Tooltip("是否在 Demo 首发 40 张内（《卡池表》§六 已用 ★ 逐张标注）")]
    public bool isDemo;

    /// <summary>
    /// 伤害类效果是否存在。攻击牌必须有，否则这张牌打出后什么都不会发生。
    /// </summary>
    public bool HasDamage
    {
        get
        {
            for (int i = 0; i < effects.Count; i++)
                if (effects[i].effectType == EffectType.Damage) return true;
            return false;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (id <= 0)
            Debug.LogWarning($"[CardItemSO] {name}：id 未填。污染/增殖按卡号引用它，必须填。", this);
        if (string.IsNullOrWhiteSpace(cardName))
            Debug.LogWarning($"[CardItemSO] {name}：cardName 未填。", this);

        // 负面牌的三条硬规则（《卡池表》§三 / 卡牌属性文档 §3.3）
        if (cardMainType == CardMainType.Negative)
        {
            if (exitTag == CardExitTag.Void)
                Debug.LogWarning($"[CardItemSO] {name}：负面牌禁用「虚无」词条。", this);
            if (skillSubType != SkillSubType.None)
                Debug.LogWarning($"[CardItemSO] {name}：负面牌不应有技能牌子类。", this);
        }

        // 技能牌子类只有技能牌才填
        if (cardMainType != CardMainType.Skill && skillSubType != SkillSubType.None)
            Debug.LogWarning($"[CardItemSO] {name}：仅技能牌填 skillSubType。", this);

        // 攻击牌必须有伤害来源：倍率
        if (cardMainType == CardMainType.Attack)
        {
            if (baseMultiplier <= 0f)
                Debug.LogWarning($"[CardItemSO] {name}：攻击牌 baseMultiplier 应 > 0。", this);
            if (!HasDamage)
                Debug.LogWarning($"[CardItemSO] {name}：攻击牌没有 Damage 效果，打出后不会造成伤害。", this);
        }
        else if (baseMultiplier > 1f)
        {
            // 技能牌只有风险代价子类的对敌效果会用到倍率（41 焚身引劫 3.0）
            Debug.LogWarning($"[CardItemSO] {name}：非攻击牌但 baseMultiplier = {baseMultiplier}，请确认这是风险代价卡的对敌倍率。", this);
        }

        if (hitCount < 1) Debug.LogWarning($"[CardItemSO] {name}：hitCount 至少为 1。", this);

        if (effects.Count == 0)
            Debug.LogWarning($"[CardItemSO] {name}：effects 为空，这张牌打出后不产生任何效果。", this);

        for (int i = 0; i < effects.Count; i++)
            effects[i].Validate(string.IsNullOrWhiteSpace(cardName) ? name : cardName, i);
    }
#endif
}
