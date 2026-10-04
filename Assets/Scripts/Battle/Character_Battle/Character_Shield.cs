using TMPro;
using UnityEngine;

public class Character_Shield : MonoBehaviour
{
    private Character_Battle owner;

    [SerializeField] private Character_Stats stats;

    [Header("表现")]
    [SerializeField] private UI_Bar shieldBar;

    [Header("伤害数字")]
    [SerializeField] private DamageNumberPool damageNumberPool;
    [SerializeField] private Color shieldDamageColor = new Color(1f, 1f, 1f, 1f);

    public float currentShield = 0;

    private void Awake()
    {
        owner = GetComponent<Character_Battle>();
        if (stats == null) stats = GetComponent<Character_Stats>();
    }
    private void Start()
    {
        // 分母 = 最大血量. UI_Bar.Init 内部拿 topBar.rect.width 当满宽, 必须在布局完成之后调用.
        if (shieldBar != null)
        {
            shieldBar.Init(stats.statGroup.maxHp.GetValue(), currentShield);
        }
        RefreshView();
    }

    /// <summary>
    /// 抵扣伤害: 先扣护盾, 返回没被吸收的余量(由调用方继续进生命).
    /// </summary>
    public float TakeDamage(float damage)
    {
        if (damage <= 0f) return damage;
        if (owner != null && owner.isDeaded) return damage;
        if (currentShield <= 0f) return damage;

        float absorbed = Mathf.Min(currentShield, damage);
        currentShield -= absorbed;

        RefreshView();
        ShowShieldNumber(absorbed);

        return damage - absorbed;
    }
    public void ShieldByCard(Character_Battle applier, CardEffectData effectData)
    {
        if (owner.isDeaded)
            return;

        float finalShield = FinalShieldByEffectType(applier, effectData);

        AddShield(finalShield);
    }
    private float FinalShieldByEffectType(Character_Battle applier, CardEffectData effectData)
    {
        if (applier == null || effectData == null) return 0f;

        switch (effectData.shieldType)
        {
            case ShieldType.Defance:
                return applier.stats.statGroup.defence.GetValue() * effectData.shieldMultiplier + effectData.shield_True;
            case ShieldType.Speed:
                return applier.stats.statGroup.speed.GetValue() * effectData.shieldMultiplier + effectData.shield_True;
            case ShieldType.MaxHp:
                return applier.stats.statGroup.maxHp.GetValue() * effectData.shieldMultiplier + effectData.shield_True;
            case ShieldType.MaxMana:
                return applier.stats.statGroup.maxMana.GetValue() * effectData.shieldMultiplier + effectData.shield_True;
            case ShieldType.Attack:
            default:
                return applier.stats.statGroup.attack.GetValue() * effectData.shieldMultiplier + effectData.shield_True;
        }
    }
    /// <summary>加盾(不设上限), 返回实际加上去的量.</summary>
    public float AddShield(float value)
    {
        if (value <= 0f) return 0f;
        if (owner != null && owner.isDeaded) return 0f;

        currentShield += value;
        RefreshView();

        return value;
    }

    /// <summary>清空护盾(对应"清除护盾"类卡牌效果).</summary>
    public void ClearShield()
    {
        currentShield = 0f;
        RefreshView();
    }

    /// <summary>最大血量被 buff 改动后调用, 重算条的分母.</summary>
    public void RefreshMax()
    {
        if (shieldBar != null)
        {
            shieldBar.SetMax(stats.statGroup.maxHp.GetValue());
        }
        RefreshView();
    }

    private void RefreshView()
    {
        if (shieldBar != null)
        {
            shieldBar.ChangeToValue(currentShield);
        }
    }

    private void ShowShieldNumber(float absorbed)
    {
        if (damageNumberPool == null || owner == null || owner.rect == null) return;
        if (absorbed <= 0f) return;

        damageNumberPool.Pop(owner.rect, Mathf.CeilToInt(absorbed).ToString(), shieldDamageColor, 1f);
    }
}
