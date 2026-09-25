using UnityEngine;

[System.Serializable]
public class ItemRuntime
{
    public ItemSO itemSO;
    public int count;

    public ItemRuntime(ItemSO itemSO, int count)
    {
        this.itemSO = itemSO;
        this.count = count;
    }
}
