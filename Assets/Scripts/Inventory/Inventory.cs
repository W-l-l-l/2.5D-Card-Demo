using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public Character_Battle owner;

    public List<ItemRuntime> items = new List<ItemRuntime>();
    public List<Item> slots = new List<Item>();

    [SerializeField] private Tooltip tooltip;
    private void Awake()
    {
        slots.Clear();
        for(int i = 0; i < transform.childCount; i++)
        {
            Item slot = transform.GetChild(i).GetComponent<Item>();
            if (slot != null) slots.Add(slot);
        }
    }
    public void Init(Character_Battle character)
    {
        owner = character;
        // Copy the list: assigning it directly would hand the prefab asset's
        // own List to the UI, so any runtime change would dirty the asset.
        items = new List<ItemRuntime>(owner.bag.items);

        // Refresh every slot. Slots past the list length must be cleared,
        // otherwise the previous character's items stay in the trailing slots.
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null) continue;
            if (i < items.Count) slots[i].Init(items[i], tooltip);
            else slots[i].Init(null, tooltip);
        }
        RefreshAllItems();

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
