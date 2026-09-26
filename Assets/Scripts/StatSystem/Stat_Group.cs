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

    public void Setup(Stat_SetupSO stat_SetupSO)
    {
        maxHp.SetBaseValue(stat_SetupSO.maxHp);
        attack.SetBaseValue(stat_SetupSO.attack);
        defence.SetBaseValue(stat_SetupSO.defense);
        speed.SetBaseValue(stat_SetupSO.speed);
        critChance.SetBaseValue(stat_SetupSO.critChance);
        critDamage.SetBaseValue(stat_SetupSO.critDamage);
        maxMana.SetBaseValue(stat_SetupSO.maxMana);
        manaRegen.SetBaseValue(stat_SetupSO.manaRegen);

        speed.SetMin(1f);           // 速度下限 1, 防止 10000 / speed 除零
    }
}
