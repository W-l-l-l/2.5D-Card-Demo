using System;

[Serializable]
public class StatusRuntime
{
    // 静态配置引用（只读，不要修改SO）
    public BuffSO buffSO;

    // 角色引用
    public Character_Battle Applier;       //施加者
    public Character_Battle Receiver;      //被施加目标

    public int Stacks;              //当前层数

    public StatusRuntime(BuffSO buffDef, Character_Battle applier, Character_Battle receiver, int startStack)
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

    public bool DecreaseStackByTurn()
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
