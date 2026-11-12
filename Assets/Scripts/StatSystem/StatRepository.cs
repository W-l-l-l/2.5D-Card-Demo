using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时唯一真相：characterId -> 该角色的基础属性（CharacterStatSave）。
///
/// 纪律：
///  - 与 DeckRepository / BagRepository / QiRepository 同构，只做编排；
///  - 本类不引用任何显示层；
///  - Stat_Group 每次 Setup 都从这里取值，不再读 Stat_SetupSO。
///
/// 生命周期：读档由 GameSaveManager.LoadAll 触发；播种是懒的，
/// 某个 characterId 第一次被访问且库里没有时才用 StatSeedSO 建。
/// </summary>
public static class StatRepository
{
    // 种子表缺失时的兜底值，与旧 Stat_SetupSO 的字段默认值一致
    private const float DefaultMaxHp = 100f;
    private const float DefaultAttack = 100f;
    private const float DefaultDefence = 100f;
    private const float DefaultSpeed = 100f;
    private const float DefaultCritChance = 5f;
    private const float DefaultCritDamage = 110f;
    private const float DefaultMaxMana = 100f;
    private const float DefaultManaRegen = 1f;

    private static readonly Dictionary<int, CharacterStatSave> _map = new Dictionary<int, CharacterStatSave>();

    private static StatSeedSO _seed;

    /// <summary>绑定种子表。由 GameManager.Awake 在读档前调用。</summary>
    public static void Initialize(StatSeedSO seed) => _seed = seed;

    /// <summary>取某角色的属性，没有则返回 null（用 GetOrCreate 才会建）。</summary>
    public static CharacterStatSave Get(int characterId)
    {
        return _map.TryGetValue(characterId, out CharacterStatSave data) ? data : null;
    }

    /// <summary>取某角色的属性；不存在时按种子表（或默认值）建一个。</summary>
    public static CharacterStatSave GetOrCreate(int characterId)
    {
        if (_map.TryGetValue(characterId, out CharacterStatSave exist)) return exist;

        if (characterId == 0)
            Debug.LogError("[StatRepository] characterId 为 0（未在 Inspector 手填），属性会与别的角色串号");

        CharacterStatSave seed = _seed != null ? _seed.Get(characterId) : null;
        CharacterStatSave data = seed != null ? Clone(seed) : CreateDefault(characterId);

        _map[characterId] = data;
        return data;
    }

    /// <summary>取当前血量；返回 0 表示库里没有这一行（按满血处理）。</summary>
    public static float GetHealth(int characterId)
    {
        CharacterStatSave data = Get(characterId);
        return data == null ? 0f : data.currentHealth;
    }

    /// <summary>写回当前血量，夹在 [1, maxHp]；0 血按 1 存，避免下一场开局即死。</summary>
    public static void SetHealth(int characterId, float hp)
    {
        CharacterStatSave data = GetOrCreate(characterId);
        if (data == null) return;
        data.currentHealth = Mathf.Clamp(hp, 1f, data.maxHp);
    }

    /// <summary>清空所有运行时数据（重新开局用）。</summary>
    public static void Reset() => _map.Clear();

    // ------------------------------------------------------------------
    // 与存档互转（只由 GameSaveManager.SaveAll / LoadAll 调用）
    // ------------------------------------------------------------------
    /// <summary>把内存所有角色的属性填进存档文档。</summary>
    public static void FillSave(CardSaveData save)
    {
        if (save == null) return;

        save.statStates.Clear();
        foreach (KeyValuePair<int, CharacterStatSave> kv in _map)
            save.statStates.Add(kv.Value);
    }

    /// <summary>从存档文档恢复。save 为 null（无存档/损坏）时只清空，交给懒播种。</summary>
    public static void ReadSave(CardSaveData save)
    {
        _map.Clear();
        if (save == null || save.statStates == null) return;

        for (int i = 0; i < save.statStates.Count; i++)
        {
            CharacterStatSave row = save.statStates[i];
            if (row == null) continue;
            if (row.characterId == 0)
            {
                Debug.LogWarning("[StatRepository] 存档里有 characterId 为 0 的属性行，已跳过");
                continue;
            }
            if (_map.ContainsKey(row.characterId))
            {
                Debug.LogWarning($"[StatRepository] 存档里角色 {row.characterId} 的属性重复，保留第一条");
                continue;
            }
            _map[row.characterId] = Clone(row);
        }
    }

    /// <summary>深拷贝：种子行与存档行都不能直接进 _map，否则改数值会写回资产。</summary>
    private static CharacterStatSave Clone(CharacterStatSave src)
    {
        return new CharacterStatSave
        {
            characterId = src.characterId,
            maxHp = src.maxHp,
            attack = src.attack,
            defence = src.defence,
            speed = src.speed,
            critChance = src.critChance,
            critDamage = src.critDamage,
            maxMana = src.maxMana,
            manaRegen = src.manaRegen,
            damageBoost = src.damageBoost,
            damageResist = src.damageResist,

            // 0 表示旧数据没这个字段: 一律按满血, 否则一进战斗就是 0 血
            currentHealth = src.currentHealth > 0f ? Mathf.Min(src.currentHealth, src.maxHp) : src.maxHp,
        };
    }

    private static CharacterStatSave CreateDefault(int characterId)
    {
        return new CharacterStatSave
        {
            characterId = characterId,
            maxHp = DefaultMaxHp,
            attack = DefaultAttack,
            defence = DefaultDefence,
            speed = DefaultSpeed,
            critChance = DefaultCritChance,
            critDamage = DefaultCritDamage,
            maxMana = DefaultMaxMana,
            manaRegen = DefaultManaRegen,
            damageBoost = 0f,
            damageResist = 0f,
            currentHealth = DefaultMaxHp,
        };
    }

    /// <summary>编辑器调试：打印当前所有角色的属性。</summary>
    public static void LogState()
    {
        foreach (KeyValuePair<int, CharacterStatSave> kv in _map)
        {
            CharacterStatSave d = kv.Value;
            Debug.Log($"[StatRepository] 角色 {kv.Key}: hp={d.maxHp} atk={d.attack} def={d.defence} spd={d.speed} " +
                      $"crit={d.critChance}/{d.critDamage} mana={d.maxMana}/{d.manaRegen} boost={d.damageBoost} resist={d.damageResist}");
        }
    }
}
