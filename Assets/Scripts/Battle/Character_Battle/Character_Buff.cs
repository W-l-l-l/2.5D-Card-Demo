using System;
using System.Collections.Generic;
using UnityEngine;

public class Character_Buff : MonoBehaviour
{
    private Character_Battle owner;

    public List<StatusRuntime> effects = new List<StatusRuntime>();

    // 掩埋：层数达标阈值与触发时施加的层数（0027 规格）
    private const int TriggerThreshold = 5;
    private const int TriggerGrantStacks = 1;

    private void Awake()
    {
        owner = GetComponent<Character_Battle>();
    }
    public void AddStatus(Character_Battle applier, BuffSO buffSO, int stackCount)
    {
        if (owner == null || buffSO == null) return;

        int index = effects.FindIndex(s => s.buffSO.statusId == buffSO.statusId);
        if (index >= 0)
        {
            effects[index].AddStack(stackCount);
        }
        else
        {
            StatusRuntime newStatus = new StatusRuntime(buffSO, applier, owner, stackCount);
            effects.Add(newStatus);
            AddStatModifierByType(buffSO);
        }

    }
    public void RemoveStatus(StatusId statusId)
    {
        if (owner == null) return;

        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var s = effects[i];
            if (s.buffSO.statusId == statusId)
            {
                RemoveStatModifierByType(s.buffSO);
                effects.RemoveAt(i);
            }
        }
        owner.RefreshStatusView();
    }

    public void ClearAllStatus()
    {
        if (owner == null) return;

        foreach (var status in effects)
        {
            RemoveStatModifierByType(status.buffSO);
        }
        effects.Clear();
        owner.RefreshStatusView();

    }

    /// <summary>
    /// 回合驱动，执行状态结算
    /// isTurnStart=true：回合开始结算；false=回合结束结算
    /// </summary>
    public void TickAllStatus(bool isTurnStart)
    {
        if (owner == null) return;

        // 倒序遍历，防止删除元素导致索引错乱
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var status = effects[i];
            BuffSO buffSO = status.buffSO;

            // 判断是否当前时机触发结算
            bool shouldTick = isTurnStart ? buffSO.tickOnTurnStart : buffSO.tickOnTurnEnd;

            if (shouldTick)
            {
                ExecuteStatusEffect(status);

                // 扣除持续回合，到期移除
                bool isExpired = status.DecreaseStackByTurn();
                if (isExpired)
                {
                    effects.RemoveAt(i);
                    RemoveStatModifierByType(buffSO);
                }
            }
        }
        owner.RefreshStatusView();

    }

    /// <summary>
    /// 执行单条状态效果（灼烧、中毒等）
    /// </summary>
    private void ExecuteStatusEffect(StatusRuntime status)
    {
        var def = status.buffSO;
        float totalValue = status.Stacks;       // 周期伤害改用层数, 不再读 baseEffectMultiplier
        switch (def.effectType)
        {
            case EffectType.DamageToSelf:
                // 中毒/着火走直伤（不吃护盾与减伤）；旧 DoT 维持原路径，避免静默改平衡
                if (!TryExecuteElementDot(status)) owner.TakeDamage(totalValue);
                break;
            case EffectType.HealToSelf:
                owner.HealHp(totalValue);
                break;
            case EffectType.DeathCheck:
                ExecuteDeathCheck(status);
                break;
            case EffectType.TriggerStatus:
                ExecuteTriggerStatus(status);
                break;

                // 其他效果在这里扩展
        }
    }
    private void AddStatModifierByType(BuffSO buffSO)
    {
        switch (buffSO.effectType)
        {
            case EffectType.AddMaxHp:
                Apply(owner.stats.statGroup.maxHp, buffSO, +1f);
                owner.health.RefreshMax();
                break;
            case EffectType.DecreaseMaxHp:
                Apply(owner.stats.statGroup.maxHp, buffSO, -1f);
                owner.health.RefreshMax();
                break;

            case EffectType.AddAttack:
                Apply(owner.stats.statGroup.attack, buffSO, +1f);
                break;
            case EffectType.DecreaseAttack:
                Apply(owner.stats.statGroup.attack, buffSO, -1f);
                break;

            case EffectType.AddDefence:
                Apply(owner.stats.statGroup.defence, buffSO, +1f);
                break;
            case EffectType.DecreaseDefence:
                Apply(owner.stats.statGroup.defence, buffSO, -1f);
                break;

            case EffectType.AddSpeed:
                Apply(owner.stats.statGroup.speed, buffSO, +1f);
                break;
            case EffectType.DecreaseSpeed:
                Apply(owner.stats.statGroup.speed, buffSO, -1f);
                break;

            case EffectType.AddCritChance:
                Apply(owner.stats.statGroup.critChance, buffSO, +1f);
                break;
            case EffectType.DecreaseCritChance:
                Apply(owner.stats.statGroup.critChance, buffSO, -1f);
                break;

            case EffectType.AddCritDamage:
                Apply(owner.stats.statGroup.critDamage, buffSO, +1f);
                break;
            case EffectType.DecreaseCritDamage:
                Apply(owner.stats.statGroup.critDamage, buffSO, -1f);
                break;

            case EffectType.AddMaxMana:
                Apply(owner.stats.statGroup.maxMana, buffSO, +1f);
                owner.mana.RefreshMax();
                break;
            case EffectType.DecreaseMaxMana:
                Apply(owner.stats.statGroup.maxMana, buffSO, -1f);
                owner.mana.RefreshMax();
                break;

            case EffectType.AddManaRegen:
                Apply(owner.stats.statGroup.manaRegen, buffSO, +1f);
                break;
            case EffectType.DecreaseManaRegen:
                Apply(owner.stats.statGroup.manaRegen, buffSO, -1f);
                break;
        }
    }

    /// 同时挂两条通道: 百分比与绝对值, 各非 0 才挂
    private static void Apply(Stat target, BuffSO buff, float sign)
    {
        string src = buff.statusName;
        float percent = buff.baseEffectMultiplier * sign;
        float flat = buff.baseEffectValue * sign;

        if (percent != 0f) target.AddModifier(percent, src, StatModifierKind.Percent);
        if (flat != 0f) target.AddModifier(flat, src, StatModifierKind.Flat);
    }

    private void RemoveStatModifierByType(BuffSO buffSO)
    {
        switch (buffSO.effectType)
        {
            case EffectType.AddMaxHp:
            case EffectType.DecreaseMaxHp:
                owner.stats.statGroup.maxHp.RemoveModifier(buffSO.statusName);
                owner.health.RefreshMax();
                break;

            case EffectType.AddAttack:
            case EffectType.DecreaseAttack:
                owner.stats.statGroup.attack.RemoveModifier(buffSO.statusName);
                break;

            case EffectType.AddDefence:
            case EffectType.DecreaseDefence:
                owner.stats.statGroup.defence.RemoveModifier(buffSO.statusName);
                break;

            case EffectType.AddSpeed:
            case EffectType.DecreaseSpeed:
                owner.stats.statGroup.speed.RemoveModifier(buffSO.statusName);
                break;

            case EffectType.AddCritChance:
            case EffectType.DecreaseCritChance:
                owner.stats.statGroup.critChance.RemoveModifier(buffSO.statusName);
                break;

            case EffectType.AddCritDamage:
            case EffectType.DecreaseCritDamage:
                owner.stats.statGroup.critDamage.RemoveModifier(buffSO.statusName);
                break;

            case EffectType.AddMaxMana:
            case EffectType.DecreaseMaxMana:
                owner.stats.statGroup.maxMana.RemoveModifier(buffSO.statusName);
                owner.mana.RefreshMax();
                break;

            case EffectType.AddManaRegen:
            case EffectType.DecreaseManaRegen:
                owner.stats.statGroup.manaRegen.RemoveModifier(buffSO.statusName);
                break;
        }
    }
    /// <summary>中毒/着火走直伤通道（不吃护盾、不吃减伤）。返回 false 表示不是元素 DoT。</summary>
    private bool TryExecuteElementDot(StatusRuntime status)
    {
        BuffSO def = status.buffSO;
        if (def == null || owner.health == null) return false;

        float damage;
        switch (def.statusId)
        {
            case StatusId.Toxin:                 // 每层 1 点绝对伤害
                damage = status.Stacks * def.baseEffectValue;
                break;
            case StatusId.Ignite:                // 当前生命 1% × 层数
                damage = owner.health.currentHealth * def.baseEffectMultiplier * status.Stacks;
                break;
            default:
                return false;
        }

        owner.health.TakeDamage_Dot(damage);
        return true;
    }

    /// <summary>溺水：层数即处决线（百分数），达到即死，无视护盾与减伤。</summary>
    private void ExecuteDeathCheck(StatusRuntime status)
    {
        if (owner.health == null || owner.health.isDeaded) return;

        float maxHp = owner.stats.statGroup.maxHp.GetValue();
        if (maxHp <= 0f) return;

        float percent = owner.health.currentHealth / maxHp * 100f;
        if (status.Stacks >= percent) owner.health.Die();
    }

    /// <summary>掩埋：每满 5 层触发一次，扣 5 层并给持有者挂 1 层触发状态。</summary>
    private void ExecuteTriggerStatus(StatusRuntime status)
    {
        BuffSO def = status.buffSO;
        if (def.triggerBuff == null)
        {
            Debug.LogWarning($"[Buff] {def.statusName} 未配置 triggerBuff，触发已跳过");
            return;
        }
        if (status.Stacks < TriggerThreshold) return;

        status.RemoveStack(TriggerThreshold);
        owner.AddBuff(status.Applier, def.triggerBuff, TriggerGrantStacks);
    }

    /// <summary>是否持有某状态（层数 &gt; 0）。供眩晕等身份型状态判定。</summary>
    public bool HasStatus(StatusId statusId)
    {
        for (int i = 0; i < effects.Count; i++)
        {
            StatusRuntime s = effects[i];
            if (s.buffSO != null && s.buffSO.statusId == statusId && s.Stacks > 0) return true;
        }
        return false;
    }

    /// <summary>破盾：每段受击 ×(1+倍率) 并消耗 1 层。没有破盾时原样返回。</summary>
    public float ApplyBeAttackMultiplier(float damage)
    {
        if (damage <= 0f) return damage;

        for (int i = 0; i < effects.Count; i++)
        {
            StatusRuntime s = effects[i];
            if (s.buffSO == null || s.buffSO.effectType != EffectType.ModifyMultiplier) continue;
            if (!s.buffSO.tickOnBeAttack || s.Stacks <= 0) continue;

            float result = damage * (1f + s.buffSO.baseEffectMultiplier);
            s.RemoveStack(1);
            if (s.Stacks <= 0) RemoveStatus(s.buffSO.statusId);   // 内部会改 effects，必须立刻返回
            return result;
        }
        return damage;
    }

    public IReadOnlyList<StatusRuntime> GetAllStatus()
    {
        return effects.AsReadOnly();
    }
}
