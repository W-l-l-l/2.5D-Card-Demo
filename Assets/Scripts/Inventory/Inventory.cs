using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public Character_Battle owner;

    public List<ItemRuntime> items = new List<ItemRuntime>();
    public List<Item> slots = new List<Item>();

    [SerializeField] private Tooltip tooltip;
    public void Init(Character_Battle character)
    {
        owner = character;
        items = owner.bag.items;
        for (int i = 0; i < slots.Count; i++)
        {
            if (i == items.Count)
                return;
            Item slot = slots[i];
            slot.Init(items[i],tooltip);
        }
        

    }
    public void RefreshAllItems()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            Item slot = slots[i];
            slot.Refresh();
        }
    }
}
