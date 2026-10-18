using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Character_Loot
{
    [SerializeField] private List<ItemEntrySave> loots = new List<ItemEntrySave>();

    /// <summary>战利品条数。列表为空时返回 0。</summary>
    public int Count => loots != null ? loots.Count : 0;

    /// <summary>取战利品列表。可能为 null（旧资产没初始化列表），调用方需判空。</summary>
    public List<ItemEntrySave> GetAllLoot()
    {
        return loots;
    }
}
