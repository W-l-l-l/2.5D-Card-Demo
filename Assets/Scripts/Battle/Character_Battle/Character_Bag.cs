using System.Collections.Generic;
using UnityEngine;

public class Character_Bag : MonoBehaviour
{
    public List<ItemRuntime> items = new List<ItemRuntime>();
    
    public void AddItems(ItemSO newItemSO, int count)
    {
        if (newItemSO == null || count <= 0) return;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].itemSO == newItemSO)
            {
                items[i].Count += count;
                return;
            }
        }
        items.Add(new ItemRuntime(newItemSO, count));
    }
    public void RemoveItems(ItemSO costItemSO, int count)
    {
        if (costItemSO == null || count <= 0) return;

        ItemRuntime targetItem = items.Find(x => x.itemSO == costItemSO);
        if (targetItem == null || targetItem.Count < count) return;

        targetItem.Count -= count;
        if (targetItem.Count <= 0) items.Remove(targetItem);
    }
    public void ClearBag()
    {
        items.Clear();
    }
}
