using UnityEngine;

[System.Serializable]
public class ItemRuntime
{
    public ItemSO itemSO;

    // Unity can only serialize fields, so the real value lives here.
    // Keep the field name "count" so existing scene and prefab data is preserved.
    [SerializeField] private int count = 1;

    // Quantity. Clamped on write, never below 0.
    public int Count
    {
        get => count;
        set => count = Mathf.Max(0, value);
    }

    public ItemRuntime(ItemSO itemSO, int count)
    {
        this.itemSO = itemSO;
        this.Count = count;
    }
}
