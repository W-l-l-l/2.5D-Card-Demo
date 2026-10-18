using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 首次播种用的物品种子表：characterId -> 一组 (物品 Id, 数量)。
///
/// 这是【独立资产】，不挂在任何 prefab / 场景上。
/// 因此 Unity 保存 prefab 时不会碰它 —— 而把种子塞在 Character_Bag.items 里
/// 曾因序列化不同步被静默吞成空列表（10-11 事故，见 DeckSeedSO 同款注释）。
///
/// 与 ItemLibrarySO 同一套路：懒建字典，编辑器改 rows 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "ItemSeed_", menuName = "沧澜界/物品种子", order = 5)]
public class ItemSeedSO : ScriptableObject
{
    /// <summary>一个角色的一行种子。字段与 GameSaveManager.ItemEntrySave 一致。</summary>
    [System.Serializable]
    public class Row
    {
        [Tooltip("角色身份键，必须与 Character_Battle.characterId 一致")]
        public int characterId;

        [Tooltip("该角色的全部物品。重复 id 表示同一种物品的叠加。")]
        public List<ItemEntrySave> items = new List<ItemEntrySave>();
    }

    [Tooltip("所有角色的种子行。characterId 重复时保留第一条并告警。")]
    public List<Row> rows = new List<Row>();

    private Dictionary<int, List<ItemEntrySave>> _map;

    /// <summary>按 characterId 取种子物品表。没有则返回 null。</summary>
    public List<ItemEntrySave> Get(int characterId)
    {
        if (_map == null) BuildIndex();
        if (_map == null) return null;
        return _map.TryGetValue(characterId, out List<ItemEntrySave> list) ? list : null;
    }

    /// <summary>建索引。characterId 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, List<ItemEntrySave>>();
        if (rows == null) return;

        for (int i = 0; i < rows.Count; i++)
        {
            Row r = rows[i];
            if (r == null)
            {
                Debug.LogWarning($"[ItemSeed] rows[{i}] 为空，已跳过");
                continue;
            }
            if (r.characterId == 0)
            {
                Debug.LogWarning($"[ItemSeed] rows[{i}] 的 characterId 为 0（未填），已跳过");
                continue;
            }
            if (_map.ContainsKey(r.characterId))
            {
                Debug.LogWarning($"[ItemSeed] characterId={r.characterId} 重复，保留第一条，已跳过 rows[{i}]");
                continue;
            }
            _map.Add(r.characterId, r.items ?? new List<ItemEntrySave>());
        }
    }

    /// <summary>清掉运行时索引（编辑器改 rows 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
