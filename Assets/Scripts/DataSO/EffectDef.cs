using System;
using UnityEngine;

[Serializable]
public struct EffectDef
{
    public Character applier;
    public Character receiver;

    public BuffSO buffSO;

    [Tooltip("施加层数")]
    public int stackCount;

    public float effectValue;

    public EffectDef(Character applier, Character receiver, BuffSO buffSO,int stackCount,float effectValue)
    {
        this.applier = applier;
        this.receiver = receiver;
        this.buffSO = buffSO;
        this.stackCount = stackCount;
        this.effectValue = effectValue;
    }
}
