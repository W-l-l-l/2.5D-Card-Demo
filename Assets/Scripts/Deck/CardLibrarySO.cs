using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局卡池：CardItemSO 的 id 与实例之间的唯一索引。
///
/// 一条纪律：所有"id -> SO"的翻译都必须走这里，
/// 其余模块不得散落引用 CardItemSO，否则存档读写会各写各的。
///
/// 运行时懒建字典，首次访问时建立；编辑器里改 cards 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "CardLibrary_", menuName = "沧澜界/卡池", order = 2)]
public class CardLibrarySO : ScriptableObject
{
    [Tooltip("全项目所有卡牌 SO。id 必须唯一，重复以第一条为准。")]
    public List<CardItemSO> cards = new List<CardItemSO>();

    private Dictionary<int, CardItemSO> _map;

    /// <summary>建索引。id 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, CardItemSO>();
        if (cards == null) return;

        for (int i = 0; i < cards.Count; i++)
        {
            CardItemSO so = cards[i];
            if (so == null)
            {
                Debug.LogWarning($"[CardLibrary] cards[{i}] 为空，已跳过");
                continue;
            }
            if (_map.ContainsKey(so.id))
            {
                Debug.LogWarning($"[CardLibrary] id={so.id} 重复（{so.cardName}），已跳过");
                continue;
            }
            _map.Add(so.id, so);
        }
    }

    /// <summary>按 id 取卡。不存在返回 null。</summary>
    public CardItemSO Get(int id)
    {
        TryGet(id, out CardItemSO so);
        return so;
    }

    /// <summary>按 id 取卡。存档读取专用：失败不抛异常，由调用方跳过。</summary>
    public bool TryGet(int id, out CardItemSO so)
    {
        so = null;
        if (_map == null) BuildIndex();
        if (_map == null) return false;
        return _map.TryGetValue(id, out so);
    }

    /// <summary>清掉运行时索引（编辑器热重载或手动改 cards 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
