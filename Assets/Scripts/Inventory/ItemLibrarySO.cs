using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局物品池：ItemSO 的 Id 与实例之间的唯一索引。
///
/// 一条纪律：所有"Id -> SO"的翻译都必须走这里，
/// 其余模块不得散落引用 ItemSO，否则存档读写会各写各的。
///
/// 运行时懒建字典，首次访问时建立；编辑器里改 items 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "ItemLibrary_", menuName = "沧澜界/物品池", order = 4)]
public class ItemLibrarySO : ScriptableObject
{
    [Tooltip("全项目所有物品 SO。Id 必须唯一，重复以第一条为准。")]
    public List<ItemSO> items = new List<ItemSO>();

    private Dictionary<int, ItemSO> _map;

    /// <summary>建索引。Id 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, ItemSO>();
        if (items == null) return;

        for (int i = 0; i < items.Count; i++)
        {
            ItemSO so = items[i];
            if (so == null)
            {
                Debug.LogWarning($"[ItemLibrary] items[{i}] 为空，已跳过");
                continue;
            }
            if (_map.ContainsKey(so.Id))
            {
                Debug.LogWarning($"[ItemLibrary] Id={so.Id} 重复（{so.itemName}），已跳过");
                continue;
            }
            _map.Add(so.Id, so);
        }
    }

    /// <summary>按 Id 取物品。不存在返回 null。</summary>
    public ItemSO Get(int id)
    {
        TryGet(id, out ItemSO so);
        return so;
    }

    /// <summary>按 Id 取物品。存档读取专用：失败不抛异常，由调用方跳过。</summary>
    public bool TryGet(int id, out ItemSO so)
    {
        so = null;
        if (_map == null) BuildIndex();
        if (_map == null) return false;
        return _map.TryGetValue(id, out so);
    }

    /// <summary>清掉运行时索引（编辑器热重载或手动改 items 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
