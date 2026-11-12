using UnityEngine;

public class Character_Health : MonoBehaviour
{
    private Character_Battle owner;
    [SerializeField] private Character_Stats stats;

    [SerializeField] private UI_Bar healthBar;

    [Header("伤害数字颜色")]
    [SerializeField] private Color normalDamageColor = new Color(1f, 0.28f, 0.28f, 1f);
    [SerializeField] private Color critDamageColor = new Color(1f, 0.78f, 0.18f, 1f);
    [SerializeField] private Color dotDamageColor = new Color(0.75f, 0.45f, 1f, 1f);
    [SerializeField] private Color healColor = new Color(0.36f, 0.95f, 0.5f, 1f);

    [Header("伤害数字")]
    [SerializeField] private DamageNumberPool damageNumberPool;

    [Header("护甲公式常量")]
    private const float ArmorFormulaConstant = 100f;

    public float currentHealth;

    public bool isDeaded;

    /// <summary>血量条宽度动画是否还在播。结算前要等它播完再弹面板。</summary>
    public bool IsHealthBarAnimating => healthBar != null && healthBar.IsAnimating;

    private void Awake()
    {
        owner = GetComponent<Character_Battle>();
        if (damageNumberPool == null)
        {
            damageNumberPool = GetComponent<DamageNumberPool>();
        }
    }
    private void Start()
    {
        // 血量跨战斗保留: 库里存过就带伤开局(秘境推进), 没见过这一行就是满血
        float maxHp = stats.statGroup.maxHp.GetValue();
        float stored = owner != null ? StatRepository.GetHealth(owner.characterId) : 0f;

        currentHealth = stored <= 0f ? maxHp : Mathf.Clamp(stored, 1f, maxHp);

        healthBar.Init_Max(maxHp, currentHealth);
    }
    public void TakeDamageByCard(Character_Battle applier, CardEffectData effectData)
    {
        if (isDeaded)
            return;
        float finalDamage = FinalDamageByEffectType(applier, effectData);

        bool isCrit = IsCrit(applier);
        if (isCrit)
        {
            finalDamage *= applier.stats.statGroup.critDamage.GetValue() / 100f;
        }

        for (int i = 0; i < effectData.hitCount; i++)
        {
            if (isDeaded) break;
            float oneHit = finalDamage;
            if (owner.shield != null) oneHit = owner.shield.TakeDamage(oneHit);
            if (owner.buff != null) oneHit = owner.buff.ApplyBeAttackMultiplier(oneHit);   // 破盾：每段受击消耗 1 层
            ReduceHealth(oneHit, isCrit ? DamageNumberKind.Crit : DamageNumberKind.Normal);
        }
    }
    private float FinalDamageByEffectType(Character_Battle applier, CardEffectData effectData)
    {
        // 按 damageType 只挑基础属性, 其余乘区五个分支完全一致
        float statValue;
        switch (effectData.damageType)
        {
            case DamageType.Defance: statValue = applier.stats.statGroup.defence.GetValue(); break;
            case DamageType.Speed: statValue = applier.stats.statGroup.speed.GetValue(); break;
            case DamageType.MaxHp: statValue = applier.stats.statGroup.maxHp.GetValue(); break;
            case DamageType.MaxMana: statValue = applier.stats.statGroup.maxMana.GetValue(); break;
            case DamageType.Attack:
            default: statValue = applier.stats.statGroup.attack.GetValue(); break;
        }

        float defence = stats.statGroup.defence.GetValue();
        float mitigation = 1f - defence / (defence + ArmorFormulaConstant);            // 护甲减伤乘区
        float boost = 1f + applier.stats.statGroup.damageBoost.GetValue() / 100f;      // 增伤乘区, 默认 0 时为 1
        float resist = 1f - owner.stats.statGroup.damageResist.GetValue() / 100f;      // 减伤乘区, 默认 0 时为 1

        // damage_True 是真实伤害: 不吃护甲, 与核心伤害同括号后一起乘增伤/减伤
        return (statValue * effectData.damageMultiplier * mitigation + effectData.damage_True) * boost * resist;
    }

    public void HealByCard(Character_Battle applier, CardEffectData effectData)
    {
        if (isDeaded)
            return;
        float finalHeal = FinalHealByEffectType(applier, effectData);

        Heal(finalHeal);
    }
    private float FinalHealByEffectType(Character_Battle applier, CardEffectData effectData)
    {
        float finalHeal = 0;

        switch (effectData.healType)
        {
            case HealType.Attack:
                {
                    finalHeal = applier.stats.statGroup.attack.GetValue() *
                    effectData.healMultiplier +
                    effectData.heal_True;
                    break;
                }
            case HealType.Defance:
                return applier.stats.statGroup.defence.GetValue() * effectData.healMultiplier + effectData.heal_True;
            case HealType.Speed:
                return applier.stats.statGroup.speed.GetValue() * effectData.healMultiplier + effectData.heal_True;
            case HealType.MaxHp:
                return applier.stats.statGroup.maxHp.GetValue() * effectData.healMultiplier + effectData.heal_True;
            case HealType.MaxMana:
                return applier.stats.statGroup.maxMana.GetValue() * effectData.healMultiplier + effectData.heal_True;
            case HealType.TargetMaxHp:
                return owner.stats.statGroup.maxHp.GetValue() * effectData.healMultiplier + effectData.heal_True;
            default:
                {
                    finalHeal = applier.stats.statGroup.attack.GetValue() *
                    effectData.healMultiplier +
                    effectData.heal_True;
                    break;
                }
        }
        return finalHeal;
    }
    public void Heal(float healAmount)
    {
        if (isDeaded) return;
        float maxHp = stats.statGroup.maxHp.GetValue();
        float before = currentHealth;
        currentHealth = Mathf.Min(maxHp, currentHealth + healAmount);

        float actualHeal = currentHealth - before;

        healthBar.ChangeToValue_Max(currentHealth);

        if (actualHeal > 0f)
        {
            ShowDamageNumber(actualHeal, DamageNumberKind.Heal);
        }
    }
    private void ReduceHealth(float value, DamageNumberKind kind)
    {
        float before = currentHealth;
        currentHealth = Mathf.Max(currentHealth - value, 0);

        float actualLost = before - currentHealth;

        healthBar.ChangeToValue_Max(currentHealth);

        if (actualLost > 0f)
        {
            ShowDamageNumber(actualLost, kind);
        }
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    public void TakeDamage_Dot(float value)
    {
        if (isDeaded) return;

        ReduceHealth(value, DamageNumberKind.DoT);
    }
    private void ShowDamageNumber(float amount, DamageNumberKind kind)
    {
        if (damageNumberPool == null || owner == null || owner.rect == null) return;

        int shown = Mathf.Max(1, Mathf.RoundToInt(amount));
        string content = shown.ToString();
        Color color;
        float scale = 1f;

        switch (kind)
        {
            case DamageNumberKind.Crit:
                color = critDamageColor;
                scale = 1.4f;
                content = shown + "!";
                break;
            case DamageNumberKind.DoT:
                color = dotDamageColor;
                break;
            case DamageNumberKind.Heal:
                color = healColor;
                break;
            default:
                color = normalDamageColor;
                break;
        }

        damageNumberPool.Pop(owner.rect, content, color, scale);
    }
    public void Die()
    {
        if (isDeaded) return;
        isDeaded = true;
        currentHealth = 0;
        healthBar.ChangeToValue_Max(0);
    }
    public void RefreshMax()
    {
        float newMax = stats.statGroup.maxHp.GetValue();
        currentHealth = Mathf.Min(currentHealth, newMax);   
        healthBar.SetMax(newMax);
        healthBar.ChangeToValue_Max(currentHealth);     
        // 护盾条的分母 = 最大血量, 跟着一起刷新(没有护盾组件的角色为 null)
        if (owner.shield != null) owner.shield.RefreshMax();
    }

    private bool IsCrit(Character_Battle applier)
    {
        if (applier == null) return false;
        float chance = applier.stats.statGroup.critChance.GetValue();
        if (chance <= 0f) return false;
        if (chance >= 100f) return true;
        return Random.Range(0f, 100f) < chance;
    }
}
