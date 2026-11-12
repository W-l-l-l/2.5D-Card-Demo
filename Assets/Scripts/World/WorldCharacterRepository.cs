using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时唯一真相：世界实例 id -> 这一条角色的状态（位置 / 击败 / 队伍）。
///
/// 纪律：
///  - 与 DeckRepository / BagRepository / StatRepository 同构，只做编排；
///  - 玩家 id 固定 0，敌人沿用 Enemy.id；
///  - CaptureAll 只覆盖存档里已有的 id，绝不新建、也绝不 Clear。
///
/// 生命周期：读档由 GameSaveManager.LoadAll 触发；播种是懒的，
/// 表为空时由 CharacterGenerator 在生成前按 WorldSeedSO 建。
/// </summary>
public static class WorldCharacterRepository
{
    /// <summary>玩家固定 id。</summary>
    public const int PlayerId = 0;

    private static readonly Dictionary<int, WorldCharacterSave> _map = new Dictionary<int, WorldCharacterSave>();

    private static WorldCharacterLibrarySO _library;
    private static WorldSeedSO _seed;

    /// <summary>现有行数。生成器用它判断是否需要播种。</summary>
    public static int Count => _map.Count;

    /// <summary>绑定索引与出生表。由 GameManager.Awake 在读档前调用。</summary>
    public static void Initialize(WorldCharacterLibrarySO library, WorldSeedSO seed)
    {
        _library = library;
        _seed = seed;
    }

    /// <summary>取一条；没有返回 null。</summary>
    public static WorldCharacterSave Get(int id)
    {
        return _map.TryGetValue(id, out WorldCharacterSave row) ? row : null;
    }

    /// <summary>所有行，顺序不保证。</summary>
    public static IEnumerable<WorldCharacterSave> All() => _map.Values;

    /// <summary>新增一行以空状态占位；已存在则原样返回。</summary>
    public static WorldCharacterSave GetOrCreate(int id)
    {
        if (_map.TryGetValue(id, out WorldCharacterSave exist)) return exist;

        WorldCharacterSave row = new WorldCharacterSave { id = id, kindId = 0, position = Vector3.zero };
        _map[id] = row;
        return row;
    }

    /// <summary>下一个可用的敌人 id（现存最大值 + 1，最小 1）。</summary>
    public static int NextEnemyId()
    {
        int max = 0;
        foreach (KeyValuePair<int, WorldCharacterSave> kv in _map)
        {
            if (kv.Key > max) max = kv.Key;
        }
        return max + 1;
    }

    /// <summary>按 kindId 取世界 prefab。</summary>
    public static bool TryGetPrefab(int kindId, out GameObject prefab)
    {
        prefab = null;
        return _library != null && _library.TryGetPrefab(kindId, out prefab);
    }

    /// <summary>把 characterId 列表翻译成战斗 prefab；失败返回 null。</summary>
    public static List<GameObject> ResolveTeam(List<int> characterIds)
    {
        return _library != null ? _library.ResolveTeam(characterIds) : null;
    }

    /// <summary>表为空时按出生表播种（新游戏）。已有数据时什么也不做。</summary>
    public static void SeedIfEmpty()
    {
        if (_map.Count > 0) return;

        if (_seed == null || _seed.rows == null)
        {
            Debug.LogError("[WorldRepository] 出生表为空，世界不会生成任何角色");
            return;
        }

        for (int i = 0; i < _seed.rows.Count; i++)
        {
            WorldCharacterSave row = _seed.rows[i];
            if (row == null)
            {
                Debug.LogWarning($"[WorldRepository] 出生表 rows[{i}] 为空，已跳过");
                continue;
            }
            if (_map.ContainsKey(row.id))
            {
                Debug.LogWarning($"[WorldRepository] 出生表 id={row.id} 重复，保留第一条，已跳过 rows[{i}]");
                continue;
            }
            _map[row.id] = Clone(row);
        }
    }

    /// <summary>把场景里所有 Character 的当前位置 / 队伍写回内存。只覆盖已有 id。</summary>
    public static void CaptureAll()
    {
        Character[] characters = Object.FindObjectsByType<Character>(FindObjectsSortMode.None);

        for (int i = 0; i < characters.Length; i++)
        {
            Character c = characters[i];
            if (c == null) continue;

            int id = c is Enemy enemy ? enemy.id : PlayerId;
            WorldCharacterSave row = Get(id);
            if (row == null) continue;   // 存档里没有这条就跳过，绝不新建

            CaptureInto(row, c);
        }
    }

    /// <summary>标记已击败；id 不存在时只告警，不补假行。</summary>
    public static void MarkDefeated(int id)
    {
        WorldCharacterSave row = Get(id);
        if (row == null)
        {
            Debug.LogWarning($"[WorldRepository] 击败的敌人 id={id} 不在世界数据里，击败状态未记录");
            return;
        }
        row.defeated = true;
    }

    /// <summary>清空所有运行时数据（重新开局用）。</summary>
    public static void Reset() => _map.Clear();

    // ------------------------------------------------------------------
    // 与存档互转（只由 GameSaveManager.SaveAll / LoadAll 调用）
    // ------------------------------------------------------------------
    /// <summary>落盘前先抓一次实时位置，再写进存档文档。</summary>
    public static void FillSave(CardSaveData save)
    {
        if (save == null) return;

        CaptureAll();

        save.worldCharacters.Clear();
        foreach (KeyValuePair<int, WorldCharacterSave> kv in _map)
        {
            save.worldCharacters.Add(kv.Value);
        }
    }

    /// <summary>从存档文档恢复。save 为 null（无存档/损坏）时只清空，交给播种。</summary>
    public static void ReadSave(CardSaveData save)
    {
        _map.Clear();
        if (save == null || save.worldCharacters == null) return;

        for (int i = 0; i < save.worldCharacters.Count; i++)
        {
            WorldCharacterSave row = save.worldCharacters[i];
            if (row == null) continue;
            if (_map.ContainsKey(row.id))
            {
                Debug.LogWarning($"[WorldRepository] 存档里 id={row.id} 重复，保留第一条，已跳过");
                continue;
            }
            _map[row.id] = Clone(row);
        }
    }

    private static void CaptureInto(WorldCharacterSave row, Character c)
    {
        row.position = c.transform.position;

        if (c.team == null || c.team.members == null) return;

        List<int> ids = new List<int>(c.team.members.Count);
        for (int i = 0; i < c.team.members.Count; i++)
        {
            GameObject member = c.team.members[i];
            if (member == null) continue;

            Character_Battle battle = member.GetComponent<Character_Battle>();
            if (battle == null || battle.characterId == 0) continue;

            ids.Add(battle.characterId);
        }

        if (ids.Count > 0) row.teamMembers = ids;
    }

    /// <summary>深拷贝：出生表与存档行都不能直接进 _map，否则改数值会写回资产。</summary>
    private static WorldCharacterSave Clone(WorldCharacterSave src)
    {
        return new WorldCharacterSave
        {
            id = src.id,
            kindId = src.kindId,
            position = src.position,
            defeated = src.defeated,
            teamMembers = src.teamMembers != null
                ? new List<int>(src.teamMembers)
                : new List<int>(),
        };
    }

    /// <summary>编辑器调试：打印当前世界数据。</summary>
    public static void LogState()
    {
        foreach (KeyValuePair<int, WorldCharacterSave> kv in _map)
        {
            WorldCharacterSave r = kv.Value;
            string team = r.teamMembers == null ? "-" : string.Join(",", r.teamMembers);
            Debug.Log($"[WorldRepository] id={kv.Key} kind={r.kindId} pos={r.position} " +
                      $"defeated={r.defeated} team=[{team}]");
        }
    }
}
