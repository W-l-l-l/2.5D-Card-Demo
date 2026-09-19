using System.Collections.Generic;
using UnityEngine;

public class Character_Buff : MonoBehaviour
{
    [SerializeField] private Character owner;

    public List<StatusRuntime> effects = new List<StatusRuntime>();

    public void AddStatus(Character applier, BuffSO buffSO, int stackCount)
    {
        int index = effects.FindIndex(s => s.buffSO.statusId == buffSO.statusId);
        if (index >= 0)
        {
            effects[index].AddStack(stackCount);
        }
        else
        {
            StatusRuntime newStatus = new StatusRuntime(buffSO, applier, owner, stackCount);
            effects.Add(newStatus);
        }
    }
    public void RemoveStatus(StatusId statusId)
    {
        effects.RemoveAll(s => s.buffSO.statusId == statusId);
    }

    public void ClearAllStatus()
    {
        effects.Clear();
    }

    /// <summary>
    /// 回合驱动，执行状态结算
    /// isTurnStart=true：回合开始结算；false=回合结束结算
    /// </summary>
    public void TickAllStatus(bool isTurnStart)
    {
        // 倒序遍历，防止删除元素导致索引错乱
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var status = effects[i];
            BuffSO def = status.buffSO;

            // 判断是否当前时机触发结算
            bool shouldTick = isTurnStart ? def.tickOnTurnStart : def.tickOnTurnEnd;

            if (shouldTick)
            {
                ExecuteStatusEffect(status);

                // 扣除持续回合，到期移除
                bool isExpired = status.DecreaseStackByTurn();
                if (isExpired)
                {
                    effects.RemoveAt(i);
                    continue;
                }
            }


        }
        TurnOrderItemContainer.instance.Refresh_view();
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
                Debug.Log("BuffDamage"+totalValue);
                break;
            case EffectType.HealToSelf:
                owner.HealHp(totalValue);
                break;
                // 其他效果在这里扩展
        }
    }

    public IReadOnlyList<StatusRuntime> GetAllStatus()
    {
        return effects.AsReadOnly();
    }
}
