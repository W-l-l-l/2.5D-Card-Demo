using System;
using UnityEngine;

[Serializable]
public struct StatusRuntime
{
    // 静态配置引用（只读，不要修改SO）
    public BuffSO buffSO { get; }

    // 角色引用
    public Character Applier { get; }     //施加者
    public Character Receiver { get; }    //被施加目标

    public int Stacks { get; private set; } //当前层数

    public StatusRuntime(BuffSO buffDef, Character applier, Character receiver, int startStack)
    {
        buffSO = buffDef;
        Applier = applier;
        Receiver = receiver;
        Stacks = startStack;

        ClampStack();
    }

    public void AddStack(int addCount)
    {
        Stacks += addCount;
        ClampStack();
    }

    public void RemoveStack(int reduceCount)
    {
        Stacks -= reduceCount;
    }

    public bool DecreaseTurn()
    {
        //永久状态不扣回合
        if (buffSO.isPermanent == true) return false;

        Stacks -= buffSO.defaultStackDecay;
        return Stacks <= 0;
    }

    private void ClampStack()
    {
        if (Stacks > buffSO.maxStack)
        {
            Stacks = buffSO.maxStack;
        }
        if (Stacks < 0)
        {
            Stacks = 0;
        }
    }
}
