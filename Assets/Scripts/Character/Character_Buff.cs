using System;
using System.Collections.Generic;
using UnityEngine;

public class Character_Buff : MonoBehaviour
{
    [SerializeField] private Character owner;

    public List<StatusRuntime> effects = new List<StatusRuntime>();

    public void AddStatus(Character applier, BuffSO buffSO, int stackCount)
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
        float totalValue = def.baseEffectMultiplier * status.Stacks;
        switch (def.effectType)
        {
            case EffectType.DamageToSelf:
                owner.TakeDamage(totalValue);
                break;
            case EffectType.HealToSelf:
                owner.HealHp(totalValue);
                break;

                // 其他效果在这里扩展
        }
    }
    private void AddStatModifierByType(BuffSO buffSO)
    {
        switch (buffSO.effectType)
        {
            case EffectType.AddMaxHp:
                owner.stats.statGroup.maxHp.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                owner.health.RefreshMax();
                break;
            case EffectType.DecreaseMaxHp:
                owner.stats.statGroup.maxHp.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                owner.health.RefreshMax();
                break;

            case EffectType.AddAttack:
                owner.stats.statGroup.attack.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                break;
            case EffectType.DecreaseAttack:
                owner.stats.statGroup.attack.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                break;

            case EffectType.AddDefence:
                owner.stats.statGroup.defence.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                break;
            case EffectType.DecreaseDefence:
                owner.stats.statGroup.defence.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                break;

            case EffectType.AddSpeed:
                owner.stats.statGroup.speed.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                break;
            case EffectType.DecreaseSpeed:
                owner.stats.statGroup.speed.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                break;

            case EffectType.AddCritChance:
                owner.stats.statGroup.critChance.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                break;
            case EffectType.DecreaseCritChance:
                owner.stats.statGroup.critChance.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                break;

            case EffectType.AddCritDamage:
                owner.stats.statGroup.critDamage.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                break;
            case EffectType.DecreaseCritDamage:
                owner.stats.statGroup.critDamage.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                break;

            case EffectType.AddMaxMana:
                owner.stats.statGroup.maxMana.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                owner.mana.RefreshMax();
                break;
            case EffectType.DecreaseMaxMana:
                owner.stats.statGroup.maxMana.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                owner.mana.RefreshMax();
                break;

            case EffectType.AddManaRegen:
                owner.stats.statGroup.manaRegen.AddModifier(buffSO.baseEffectMultiplier, buffSO.statusName);
                break;
            case EffectType.DecreaseManaRegen:
                owner.stats.statGroup.manaRegen.AddModifier(-buffSO.baseEffectMultiplier, buffSO.statusName);
                break;
        }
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
    public IReadOnlyList<StatusRuntime> GetAllStatus()
    {
        return effects.AsReadOnly();
    }
}
