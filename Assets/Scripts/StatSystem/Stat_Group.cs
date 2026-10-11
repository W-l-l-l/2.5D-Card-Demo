using System;
using UnityEngine;

[Serializable]
public class Stat_Group 
{
    [Tooltip("血量上限")]
    public Stat maxHp;
    [Tooltip("攻击")]
    public Stat attack;
    [Tooltip("防御")]
    public Stat defence;
    [Tooltip("速度，决定行动顺序")]
    public Stat speed;
    [Tooltip("暴击率（百分比）")]
    public Stat critChance;
    [Tooltip("暴击伤害（百分比，例150 = 150%暴击伤害）")]
    public Stat critDamage;
    [Tooltip("灵力上限")]
    public Stat maxMana;
    [Tooltip("灵力每回合回复量")]
    public Stat manaRegen;
    public Stat damageBoost;  //增伤
    public Stat damageResist; //减伤
    public void Setup(Stat_SetupSO stat_SetupSO)
    {
        if (stat_SetupSO == null) { Debug.LogError("[Stat_Group] stat_SetupSO 为 null"); return; }
        if (maxHp == null) { Debug.LogError("[Stat_Group] statGroup.maxHp 为 null（嵌套字段丢失）"); return; }
        maxHp.SetBaseValue(stat_SetupSO.maxHp);
        attack.SetBaseValue(stat_SetupSO.attack);
        defence.SetBaseValue(stat_SetupSO.defense);
        speed.SetBaseValue(stat_SetupSO.speed);
        critChance.SetBaseValue(stat_SetupSO.critChance);
        critDamage.SetBaseValue(stat_SetupSO.critDamage);
        maxMana.SetBaseValue(stat_SetupSO.maxMana);
        manaRegen.SetBaseValue(stat_SetupSO.manaRegen);
        damageBoost.SetBaseValue(stat_SetupSO.damageBoost);
        damageResist.SetBaseValue(stat_SetupSO.damageResist);

        // 上下限统一在此声明, 覆盖 prefab 里遗留的序列化值
        // (旧值为 100, 会把 speed / maxHp / critDamage 等全部夹到 100)
        maxHp.SetRange(1f, 100000f);
        attack.SetRange(0f, 100000f);
        defence.SetRange(0f, 100000f);
        speed.SetRange(1f, 100000f);
        critChance.SetRange(0f, 100f);
        critDamage.SetRange(105f, 100000f);
        maxMana.SetRange(1f, 100000f);
        manaRegen.SetRange(0f, 100000f);
        damageBoost.SetRange(0f, 100000f);
        damageResist.SetRange(0f, 99f);
    }
}
