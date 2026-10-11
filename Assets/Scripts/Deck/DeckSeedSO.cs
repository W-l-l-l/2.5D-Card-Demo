using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 首次播种用的卡组种子表：characterId -> 一组 (卡 id, 是否出战)。
///
/// 这是【独立资产】，不挂在任何 prefab / 场景上。
/// 因此 Unity 保存 prefab 时不会碰它 -- 而把种子塞在 Character_Battle 字段里
/// 曾因序列化不同步被静默吞成空列表（10-11 事故）。
///
/// 与 CardLibrarySO 同一套路：懒建字典，编辑器改 rows 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "DeckSeed_", menuName = "沧澜界/卡组种子", order = 3)]
public class DeckSeedSO : ScriptableObject
{
    /// <summary>一个角色的一行种子。字段与 GameSaveManager.CardEntrySave 一致。</summary>
    [System.Serializable]
    public class Row
    {
        [Tooltip("角色身份键，必须与 Character_Battle.characterId 一致")]
        public int characterId;

        [Tooltip("该角色的全部卡（每张自带 inBattle）。重复 id 表示同名的多张。")]
        public List<CardEntrySave> cards = new List<CardEntrySave>();
    }

    [Tooltip("所有角色的种子行。characterId 重复时保留第一条并告警。")]
    public List<Row> rows = new List<Row>();

    private Dictionary<int, List<CardEntrySave>> _map;

    /// <summary>按 characterId 取种子卡表。没有则返回 null。</summary>
    public List<CardEntrySave> Get(int characterId)
    {
        if (_map == null) BuildIndex();
        if (_map == null) return null;
        return _map.TryGetValue(characterId, out List<CardEntrySave> list) ? list : null;
    }

    /// <summary>建索引。characterId 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, List<CardEntrySave>>();
        if (rows == null) return;

        for (int i = 0; i < rows.Count; i++)
        {
            Row r = rows[i];
            if (r == null)
            {
                Debug.LogWarning($"[DeckSeed] rows[{i}] 为空，已跳过");
                continue;
            }
            if (r.characterId == 0)
            {
                Debug.LogWarning($"[DeckSeed] rows[{i}] 的 characterId 为 0（未填），已跳过");
                continue;
            }
            if (_map.ContainsKey(r.characterId))
            {
                Debug.LogWarning($"[DeckSeed] characterId={r.characterId} 重复，保留第一条，已跳过 rows[{i}]");
                continue;
            }
            _map.Add(r.characterId, r.cards ?? new List<CardEntrySave>());
        }
    }

    /// <summary>清掉运行时索引（编辑器改 rows 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
