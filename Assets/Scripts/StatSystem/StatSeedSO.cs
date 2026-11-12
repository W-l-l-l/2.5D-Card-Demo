using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 首次播种用的属性种子表：characterId -> 一组基础属性。
///
/// 这是【独立资产】，不挂在任何 prefab / 场景上。
/// 属性基础值不再由 Stat_SetupSO 提供，改为与卡组/背包同构：
///   种子表 -> StatRepository（运行时唯一真相）-> 存档。
///
/// 与 ItemSeedSO / DeckSeedSO 同一套路：懒建字典，编辑器改 rows 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "StatSeed_", menuName = "沧澜界/属性种子", order = 6)]
public class StatSeedSO : ScriptableObject
{
    [Tooltip("所有角色的属性种子行。characterId 重复时保留第一条并告警。")]
    public List<CharacterStatSave> rows = new List<CharacterStatSave>();

    private Dictionary<int, CharacterStatSave> _map;

    /// <summary>按 characterId 取种子属性。没有则返回 null。</summary>
    public CharacterStatSave Get(int characterId)
    {
        if (_map == null) BuildIndex();
        if (_map == null) return null;
        return _map.TryGetValue(characterId, out CharacterStatSave row) ? row : null;
    }

    /// <summary>建索引。characterId 为 0 或重复时跳过并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, CharacterStatSave>();
        if (rows == null) return;

        for (int i = 0; i < rows.Count; i++)
        {
            CharacterStatSave r = rows[i];
            if (r == null)
            {
                Debug.LogWarning($"[StatSeed] rows[{i}] 为空，已跳过");
                continue;
            }
            if (r.characterId == 0)
            {
                Debug.LogWarning($"[StatSeed] rows[{i}] 的 characterId 为 0（未填），已跳过");
                continue;
            }
            if (_map.ContainsKey(r.characterId))
            {
                Debug.LogWarning($"[StatSeed] characterId={r.characterId} 重复，保留第一条，已跳过 rows[{i}]");
                continue;
            }
            _map.Add(r.characterId, r);
        }
    }

    /// <summary>清掉运行时索引（编辑器改 rows 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
