using System.Collections.Generic;
using UnityEngine;

public class Character_Buff : MonoBehaviour
{
    [SerializeField] private Character character;

    public List<EffectDef> effects = new List<EffectDef>();

    public void AddEffect(Character applier, Character receiver, BuffSO buffSO, int stackCount, float effectValue)
    {
        EffectDef newEffect = new EffectDef(applier,receiver,buffSO,stackCount,effectValue);
        effects.Add(newEffect);
    }
}
