using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时唯一真相：持有 characterId -> CharacterDeckData 的映射，
/// 并负责"首次播种 / 读档 / 存盘"的编排。
///
/// 纪律：
///  - 外部只读 Get(id)，改数据一律走返回的 CharacterDeckData 上的方法（ToggleBattle 等）；
///  - 本类不引用任何显示层；
///  - 翻译 id<->SO 唯一经由 CardLibrarySO，本类只做编排。
///
/// 生命周期：Initialize(lib) 由 GameManager 启动时调用一次。
/// 播种是懒的：某个 characterId 第一次被访问且库里没有时才用种子卡牌表建。
/// </summary>
public static class DeckRepository
{
    private static CardLibrarySO _library;
    private static DeckSeedSO _seed;
    private static readonly Dictionary<int, CharacterDeckData> _map = new Dictionary<int, CharacterDeckData>();

    /// <summary>出战状态快照：characterId -> 每张卡（按下标）的 inBattle。编辑期拍，放弃时回滚。</summary>
    private static readonly Dictionary<int, List<bool>> _snapshot = new Dictionary<int, List<bool>>();

    /// <summary>卡池就绪标志。未 Initialize 前任何操作都是安全空转。</summary>
    public static bool IsReady => _library != null;

    /// <summary>卡组内容变更（加卡 / 删卡 / 改出战 / 读档 / 重开）。characterId = 0 表示全部。</summary>
    public static event System.Action<int> Changed;

    /// <summary>变更计数，供只想知道「有没有变」的调用方比较。</summary>
    public static int Version { get; private set; }

    private static void Raise(int characterId)
    {
        Version++;
        if (Changed != null) Changed(characterId);
    }

    /// <summary>入仓的 CharacterDeckData 都过这里，内部变更统一往上抛。</summary>
    private static CharacterDeckData Track(CharacterDeckData d)
    {
        d.Changed += () => Raise(d.characterId);
        return d;
    }

    /// <summary>启动时调用：绑卡池 + 绑种子表。读档由 GameSaveManager.LoadAll 负责。</summary>
    public static void Initialize(CardLibrarySO library, DeckSeedSO seed = null)
    {
        _library = library;
        _seed = seed;
        if (_library == null)
            Debug.LogError("[DeckRepository] CardLibrarySO 为 null，卡牌数据将不可用");
        if (_seed == null)
            Debug.LogWarning("[DeckRepository] DeckSeedSO 为 null，首次播种将没有种子（新角色会是空卡组）");
        // 读档统一由 GameSaveManager.LoadAll 触发，这里只绑库。
    }

    /// <summary>取某角色的卡牌数据，没有则返回 null（用 GetOrCreate 才会播种）。</summary>
    public static CharacterDeckData Get(int characterId)
    {
        return _map.TryGetValue(characterId, out CharacterDeckData d) ? d : null;
    }

    /// <summary>按卡号取卡 SO（炼卡产物用）。未初始化或不存在返回 null。</summary>
    public static CardItemSO GetCard(int id)
    {
        if (_library == null) return null;
        _library.TryGet(id, out CardItemSO so);
        return so;
    }

    /// <summary>
    /// 取某角色的卡牌数据；不存在时用[种子卡牌表]播种一个。
    /// 读档优先：只要存档里已有该 id，种子永远不参与。
    ///
    /// 种子来源两级兜底：显式传入的 seed 优先，否则回落到 DeckSeedSO 里按 id 查。
    /// 播种规则：种子里的每个条目建一张卡，inBattle 直接照抄（每张自带）。
    /// 查不到的 id 只报错跳过，不阻断（卡池可能改过）。
    /// 出战张数超上限时裁掉多余的（防手填越界）。
    /// </summary>
    public static CharacterDeckData GetOrCreate(int characterId, List<CardEntrySave> seed = null)
    {
        if (_map.TryGetValue(characterId, out CharacterDeckData exist)) return exist;

        CharacterDeckData data = new CharacterDeckData { characterId = characterId };

        // 种子两级兜底：显式传入优先，其次查 DeckSeedSO
        List<CardEntrySave> useSeed = seed;
        if (useSeed == null && _seed != null) useSeed = _seed.Get(characterId);

        if (useSeed != null && useSeed.Count > 0)
        {
            if (_library == null)
            {
                Debug.LogError($"[DeckRepository] 角色 {characterId} 播种时卡池为 null，无法翻译 id");
            }
            else
            {
                for (int i = 0; i < useSeed.Count; i++)
                {
                    CardEntrySave cs = useSeed[i];
                    if (cs == null) continue;

                    if (!_library.TryGet(cs.id, out CardItemSO so))
                    {
                        Debug.LogError($"[DeckRepository] 角色 {characterId} 的种子含未知卡 id={cs.id}，卡池中不存在，已跳过");
                        continue;
                    }

                    data.cards.Add(new CardEntry(so, cs.inBattle));
                }
            }
        }

        // 防手填越界：种子若把出战标超上限，按顺序裁掉多余的
        ClampBattle(data);

        _map[characterId] = Track(data);
        return data;
    }

    /// <summary>清空所有运行时数据（重新开局用）。</summary>
    public static void Reset()
    {
        _map.Clear();
        _snapshot.Clear();
        Raise(0);
    }

    // ------------------------------------------------------------------
    // 出战状态快照 / 回滚（编辑期改动可放弃）
    // ------------------------------------------------------------------
    /// <summary>给某角色拍一份出战状态快照（进入编辑模式时调用）。</summary>
    public static void SnapshotBattle(int characterId)
    {
        CharacterDeckData d = Get(characterId);
        if (d == null)
        {
            _snapshot.Remove(characterId);
            return;
        }
        List<bool> flags = new List<bool>(d.cards.Count);
        for (int i = 0; i < d.cards.Count; i++)
            flags.Add(d.cards[i] != null && d.cards[i].inBattle);
        _snapshot[characterId] = flags;
    }

    /// <summary>把某角色的出战状态回滚到快照（放弃改动时调用）。返回是否真的回滚过。</summary>
    public static bool RollbackBattle(int characterId)
    {
        if (!_snapshot.TryGetValue(characterId, out List<bool> flags)) return false;
        CharacterDeckData d = Get(characterId);
        if (d == null) return false;
        bool changed = false;
        for (int i = 0; i < d.cards.Count && i < flags.Count; i++)
        {
            CardEntry e = d.cards[i];
            if (e == null || e.inBattle == flags[i]) continue;
            e.inBattle = flags[i];
            changed = true;
        }

        if (changed) Raise(d.characterId);   // 直写字段绕过 setter，这里补发
        return true;
    }

    /// <summary>丢弃某角色的快照（保存成功后不再需要）。</summary>
    public static void ClearSnapshot(int characterId) => _snapshot.Remove(characterId);

    // ------------------------------------------------------------------
    // 存盘
    // ------------------------------------------------------------------
    /// <summary>把内存所有角色数据填进存档文档（SO -> (id, inBattle)）。</summary>
    public static void FillSave(CardSaveData save)
    {
        if (save == null) return;
        save.characters.Clear();

        foreach (KeyValuePair<int, CharacterDeckData> kv in _map)
        {
            CharacterDeckData d = kv.Value;
            CharacterCardSave row = new CharacterCardSave { characterId = d.characterId };

            for (int i = 0; i < d.cards.Count; i++)
            {
                CardEntry e = d.cards[i];
                if (e == null || e.so == null) continue;
                row.cards.Add(new CardEntrySave { id = e.so.id, inBattle = e.inBattle });
            }

            save.characters.Add(row);
        }
    }

    // ------------------------------------------------------------------
    // 读档
    // ------------------------------------------------------------------
    /// <summary>从存档文档翻译成运行时数据（(id, inBattle) -> CardEntry）。
    /// save 为 null（无存档/存档损坏）时只清空，交给懒播种。</summary>
    public static void ReadSave(CardSaveData save)
    {
        _map.Clear();

        if (save == null || save.characters == null) return;

        for (int i = 0; i < save.characters.Count; i++)
        {
            CharacterCardSave row = save.characters[i];
            if (row == null) continue;

            CharacterDeckData data = new CharacterDeckData { characterId = row.characterId };

            if (_library == null)
            {
                Debug.LogWarning("[DeckRepository] 读档时卡池为 null，跳过错 id 翻译");
                _map[data.characterId] = Track(data);
                continue;
            }

            if (row.cards != null)
            {
                for (int k = 0; k < row.cards.Count; k++)
                {
                    CardEntrySave cs = row.cards[k];
                    if (cs == null) continue;

                    if (!_library.TryGet(cs.id, out CardItemSO so))
                    {
                        Debug.LogWarning($"[DeckRepository] 卡 id={cs.id} 在卡池中不存在，已跳过（可能卡池改过）");
                        continue;
                    }

                    data.cards.Add(new CardEntry(so, cs.inBattle));
                }
            }

            // 兜底：脏存档可能把出战标超过上限
            ClampBattle(data);

            _map[data.characterId] = Track(data);
        }

        Raise(0);       // 整表替换：所有面板视为脏
    }

    /// <summary>兜底：出战张数超上限时按顺序裁掉多余的（防脏存档）。</summary>
    private static void ClampBattle(CharacterDeckData data)
    {
        if (data == null) return;

        int n = data.BattleCount;
        if (n <= CharacterDeckData.MaxBattle) return;

        int excess = n - CharacterDeckData.MaxBattle;
        for (int i = data.cards.Count - 1; i >= 0 && excess > 0; i--)
        {
            CardEntry e = data.cards[i];
            if (e == null || !e.inBattle) continue;
            e.inBattle = false;
            excess--;
        }

        Debug.LogWarning($"[DeckRepository] 角色 {data.characterId} 存档出战超上限，已裁掉 {n - CharacterDeckData.MaxBattle} 张");
    }

    /// <summary>编辑器调试：打印当前所有角色的卡牌数量。</summary>
    public static void LogState()
    {
        foreach (KeyValuePair<int, CharacterDeckData> kv in _map)
            Debug.Log($"[DeckRepository] 角色 {kv.Key}: all={kv.Value.Count} battle={kv.Value.BattleCount}");
    }
}
