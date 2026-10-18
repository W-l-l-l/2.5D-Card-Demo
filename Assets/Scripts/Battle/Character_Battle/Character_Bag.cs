using System;
using System.Collections.Generic;
using UnityEngine;

public class Character_Bag : MonoBehaviour
{
    private Character_Battle owner;

    public List<ItemRuntime> items = new List<ItemRuntime>();

    /// <summary>背包内容变了（增/删/清空）。显示层订阅它自动重取，不必各处手动 Refresh。</summary>
    public event Action Changed;

    /// <summary>
    /// 从 BagRepository 取该角色的背包（读档优先，无存档则按种子播种）。
    /// 必须在 BagRepository.Initialize 之后调用。
    /// items 直接引用 Repository 里的那个 List 实例，不是拷贝，
    /// 所以增删改就是对存档数据本身的增删改，不需要额外写回。
    /// </summary>

    private void Awake()
    {
        owner = GetComponent<Character_Battle>();
    }
    public void Setup(int characterId)
    {
        if (characterId == 0)
            Debug.LogError("[Bag] characterId 为 0（未在 Inspector 手填），背包会与别的角色串号，请补上");

        items = BagRepository.GetOrCreate(characterId);
    }

    public void AddItems(ItemSO newItemSO, int count)
    {
        if (newItemSO == null || count <= 0) return;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].itemSO == newItemSO)
            {
                items[i].Count += count;
                Changed?.Invoke();              // 累加分支也要通知
                return;
            }
        }
        items.Add(new ItemRuntime(newItemSO, count));
        Changed?.Invoke();
    }
    public void RemoveItems(ItemSO costItemSO, int count)
    {
        if (costItemSO == null || count <= 0) return;

        ItemRuntime targetItem = items.Find(x => x.itemSO == costItemSO);
        if (targetItem == null || targetItem.Count < count) return;

        targetItem.Count -= count;
        if (targetItem.Count <= 0) items.Remove(targetItem);
        Changed?.Invoke();                      // 必须在 Remove 之后，订阅者会整表拷一遍
    }
    public void ClearBag()
    {
        items.Clear();
        Changed?.Invoke();
    }
}
