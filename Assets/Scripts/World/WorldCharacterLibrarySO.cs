using System.Collections.Generic;
using UnityEngine;

/// <summary>世界角色种类：kindId + 生成用的 prefab。</summary>
[System.Serializable]
public class WorldKindEntry
{
    [Tooltip("种类键，存档里写它。必须 > 0 且唯一。")]
    public int kindId;

    [Tooltip("该种类生成用的世界 prefab。")]
    public GameObject prefab;

    [Tooltip("是否是玩家：玩家接管场景实例，不实例化。")]
    public bool isPlayer;
}

/// <summary>
/// 世界角色索引：kindId -> 世界 prefab，characterId -> 战斗 prefab。
///
/// 一条纪律：所有「id -> prefab」的翻译都必须走这里，
/// 存档里只写 id，不写资产路径或名字。
///
/// 运行时懒建字典，编辑器里改列表后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "WorldCharacterLibrary_", menuName = "沧澜界/世界角色池", order = 7)]
public class WorldCharacterLibrarySO : ScriptableObject
{
    [Tooltip("所有世界角色种类。kindId 重复时保留第一条并告警。")]
    public List<WorldKindEntry> kinds = new List<WorldKindEntry>();

    [Tooltip("所有战斗角色 prefab。characterId 取自 prefab 上的 Character_Battle。")]
    public List<GameObject> battlePrefabs = new List<GameObject>();

    private Dictionary<int, GameObject> _kindMap;
    private Dictionary<int, GameObject> _battleMap;

    /// <summary>建索引。kindId / characterId 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _kindMap = new Dictionary<int, GameObject>();
        _battleMap = new Dictionary<int, GameObject>();

        if (kinds != null)
        {
            for (int i = 0; i < kinds.Count; i++)
            {
                WorldKindEntry e = kinds[i];
                if (e == null || e.prefab == null)
                {
                    Debug.LogWarning($"[WorldLibrary] kinds[{i}] 为空或缺 prefab，已跳过");
                    continue;
                }
                if (e.kindId <= 0)
                {
                    Debug.LogWarning($"[WorldLibrary] kinds[{i}] 的 kindId 必须大于 0，已跳过");
                    continue;
                }
                if (_kindMap.ContainsKey(e.kindId))
                {
                    Debug.LogWarning($"[WorldLibrary] kindId={e.kindId} 重复，保留第一条，已跳过 kinds[{i}]");
                    continue;
                }
                _kindMap.Add(e.kindId, e.prefab);
            }
        }

        if (battlePrefabs != null)
        {
            for (int i = 0; i < battlePrefabs.Count; i++)
            {
                GameObject go = battlePrefabs[i];
                if (go == null)
                {
                    Debug.LogWarning($"[WorldLibrary] battlePrefabs[{i}] 为空，已跳过");
                    continue;
                }

                Character_Battle battle = go.GetComponent<Character_Battle>();
                if (battle == null)
                {
                    Debug.LogWarning($"[WorldLibrary] battlePrefabs[{i}]（{go.name}）没有 Character_Battle，已跳过");
                    continue;
                }
                if (battle.characterId == 0)
                {
                    Debug.LogWarning($"[WorldLibrary] battlePrefabs[{i}]（{go.name}）characterId 为 0，已跳过");
                    continue;
                }
                if (_battleMap.ContainsKey(battle.characterId))
                {
                    Debug.LogWarning($"[WorldLibrary] characterId={battle.characterId} 重复，保留第一条，已跳过 battlePrefabs[{i}]");
                    continue;
                }
                _battleMap.Add(battle.characterId, go);
            }
        }
    }

    /// <summary>按 kindId 取世界 prefab。失败返回 false。</summary>
    public bool TryGetPrefab(int kindId, out GameObject prefab)
    {
        prefab = null;
        if (_kindMap == null) BuildIndex();
        return _kindMap != null && _kindMap.TryGetValue(kindId, out prefab);
    }

    /// <summary>按 characterId 取战斗 prefab。失败返回 false。</summary>
    public bool TryGetBattlePrefab(int characterId, out GameObject prefab)
    {
        prefab = null;
        if (_battleMap == null) BuildIndex();
        return _battleMap != null && _battleMap.TryGetValue(characterId, out prefab);
    }

    /// <summary>把 characterId 列表翻译成战斗 prefab；有一条失败就整份返回 null。</summary>
    public List<GameObject> ResolveTeam(List<int> characterIds)
    {
        if (characterIds == null || characterIds.Count == 0) return null;

        List<GameObject> result = new List<GameObject>(characterIds.Count);
        for (int i = 0; i < characterIds.Count; i++)
        {
            if (!TryGetBattlePrefab(characterIds[i], out GameObject go))
            {
                Debug.LogWarning($"[WorldLibrary] 队伍里的 characterId={characterIds[i]} 不在索引里，整份队伍已忽略");
                return null;
            }
            result.Add(go);
        }
        return result;
    }

    /// <summary>清掉运行时索引（编辑器改列表后调用）。</summary>
    public void Invalidate()
    {
        _kindMap = null;
        _battleMap = null;
    }

    private void OnValidate() => Invalidate();
}
