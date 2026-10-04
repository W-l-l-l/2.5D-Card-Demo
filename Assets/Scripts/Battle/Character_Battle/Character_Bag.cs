using System.Collections.Generic;
using UnityEngine;

public class Character_Bag : MonoBehaviour
{
    public List<ItemRuntime> items = new List<ItemRuntime>();
    
    public void AddItems(ItemSO newItemSO,int count)
    {
        for (int i = 0; i < items.Count; i++)
        {
            ItemRuntime thisItem = items[i];
            if (thisItem.itemSO == newItemSO)
            {
                thisItem.count += count;
                return;
            }
        }
        items.Add(new ItemRuntime(newItemSO,count));
    }
    public void RemoveItems(ItemSO costItemSO, int count)
    {
        ItemRuntime targetItem = items.Find(x => x.itemSO == costItemSO);
        if(targetItem == null || targetItem.count < count)
        {
            return;
        }
        targetItem.count -= count;

        if(targetItem.count == 0)
        {
            items.Remove(targetItem);
        }
        if(targetItem.count < 0)
        {
            Debug.Log("ÊýÁ¿²»×ã");
            return;
        }
    }
    public void ClearBag()
    {
        items.Clear();
    }
}
