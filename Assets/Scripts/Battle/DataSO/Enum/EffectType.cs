public enum EffectType
{
    // ===== 数值类效果 =====
    DamageToTarget,             // 造成伤害
    DamageToSelf,
    HealToTarget,               // 治疗（恢复生命）
    HealToSelf,
    AddShieldToTarget,          // 添加护盾
    AddShieldToSelf,
    RemoveShieldToTarget,       // 移除护盾
    RemoveShieldToSelf,
    CostManaToTarget,
    CostManaToSelf,


    // ===== 角色状态(Buff/Debuff) 相关 =====
    ApplyStatusToTarget,        // 施加状态（挂Buff/Debuff到角色身上，StatusRuntime）
    ApplyStatusToSelf,
    RemoveStatus,       // 移除指定状态
    ClearAllStatus,     // 清除全部状态

    // ===== 卡牌操作类（作用在卡组/手牌） =====
    DrawCard,           // 抽牌
    DiscardCard,        // 弃牌
    AddCardToHand_Self,      // 直接将卡牌加入手牌
    AddCardToDraw_Self,
    AddCardToDiscard_Self,
    AddCardToHand_Target,     
    AddCardToDraw_Target,
    AddCardToDiscard_Target,
    ExileCard,          // 放逐卡牌
    DestroyCard,        // 销毁卡牌

    // ===== 卡牌自身状态（挂在CardRuntime上，不是角色Buff） =====
    ApplyCardStatus,    // 给单张卡牌施加状态
    RemoveCardStatus,   // 移除卡牌身上状态

    // ===== 特殊机制 =====
    ModifyMultiplier,   // 修改临时倍率（角色/卡牌）
    ModifyCost,         // 修改卡牌费用
    TriggerOtherEffect, // 触发另一个效果（联动、回响类）

    // ===== 属性效果 =====
    AddMaxHp,
    DecreaseMaxHp,
    AddAttack,
    DecreaseAttack,
    AddDefence,
    DecreaseDefence,
    AddSpeed,
    DecreaseSpeed,
    AddCritChance,
    DecreaseCritChance,
    AddCritDamage,
    DecreaseCritDamage,
    AddMaxMana,
    DecreaseMaxMana,
    AddManaRegen,
    DecreaseManaRegen,

    // ===== 五行状态与出牌控制（45-47）：只能尾部追加 =====
    DeathCheck,     // 45 按生命百分比处决（溺水）
    TriggerStatus,  // 46 层数达标时施加另一状态（掩埋）
    BlockPlay,      // 47 仅身份标识，拦截点在 CardItem_Hand.TryToUseCard
}