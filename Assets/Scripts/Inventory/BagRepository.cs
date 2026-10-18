using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时唯一真相：characterId -> 该角色的背包（List<ItemRuntime>）。
///
/// 纪律：
///  - 外部只读 Get(id)，改数据一律走 Character_Bag 上的方法；
///  - 本类不引用任何显示层；
///  - 翻译 Id<->SO 唯一经由 ItemLibrarySO，本类只做编排。
///
/// 生命周期：Initialize(lib, seed) 由 GameManager 启动时调用；
///           读档统一由 GameSaveManager.LoadAll 触发（内部调 ReadSave）。
/// 播种是懒的：某个 characterId 第一次被访问且库里没有时才用种子表建。
/// </summary>
public static class BagRepository
{
    private static ItemLibrarySO _library;
    private static ItemSeedSO _seed;
    private static readonly Dictionary<int, List<ItemRuntime>> _map = new Dictionary<int, List<ItemRuntime>>();

    /// <summary>物品池就绪标志。未 Initialize 前任何操作都是安全空转。</summary>
    public static bool IsReady => _library != null;

    /// <summary>启动时调用：绑物品池 + 绑种子表。读档由 GameSaveManager.LoadAll 负责。</summary>
    public static void Initialize(ItemLibrarySO library, ItemSeedSO seed = null)
    {
        _library = library;
        _seed = seed;
        if (_library == null)
            Debug.LogError("[BagRepository] ItemLibrarySO 为 null，物品数据将不可用");
        if (_seed == null)
            Debug.LogWarning("[BagRepository] ItemSeedSO 为 null，首次播种将没有种子（新角色会是空背包）");
    }

    /// <summary>取某角色的背包，没有则返回 null（用 GetOrCreate 才会播种）。</summary>
    public static List<ItemRuntime> Get(int characterId)
    {
        return _map.TryGetValue(characterId, out List<ItemRuntime> bag) ? bag : null;
    }

    /// <summary>
    /// 取某角色的背包；不存在时用[种子物品表]播种一个。
    /// 读档优先：只要存档里已有该 id，种子永远不参与。
    /// 返回的是 Repository 持有的那个 List 实例，调用方直接改它即可。
    /// </summary>
    public static List<ItemRuntime> GetOrCreate(int characterId)
    {
        if (_map.TryGetValue(characterId, out List<ItemRuntime> exist)) return exist;

        List<ItemRuntime> bag = new List<ItemRuntime>();

        List<ItemEntrySave> useSeed = _seed != null ? _seed.Get(characterId) : null;
        if (useSeed != null)
        {
            if (_library == null)
            {
                Debug.LogError($"[BagRepository] 角色 {characterId} 播种时物品池为 null，无法翻译 Id");
            }
            else
            {
                for (int i = 0; i < useSeed.Count; i++)
                {
                    ItemEntrySave row = useSeed[i];
                    if (row == null) continue;
                    if (!_library.TryGet(row.id, out ItemSO so))
                    {
                        Debug.LogError($"[BagRepository] 角色 {characterId} 的种子含未知物品 id={row.id}，已跳过");
                        continue;
                    }
                    AddTo(bag, so, row.count);
                }
            }
        }

        _map[characterId] = bag;
        return bag;
    }

    /// <summary>清空所有运行时数据（重新开局用）。</summary>
    public static void Reset() => _map.Clear();

    /// <summary>按 Id 取物品。战利品等只有 Id 的来源由它翻译，取不到返回 null。</summary>
    public static ItemSO GetItem(int id)
    {
        if (_library == null)
        {
            Debug.LogError($"[BagRepository] 物品池为 null，无法翻译 id={id}");
            return null;
        }
        return _library.Get(id);
    }

    /// <summary>按 Id 给某角色加物品（同物品叠加）。成功返回 true。</summary>
    public static bool AddById(int characterId, int itemId, int count)
    {
        if (count <= 0) return false;

        ItemSO so = GetItem(itemId);
        if (so == null) return false;

        AddTo(GetOrCreate(characterId), so, count);
        return true;
    }

    // ------------------------------------------------------------------
    // 与存档互转（只由 GameSaveManager.SaveAll / LoadAll 调用）
    // ------------------------------------------------------------------
    /// <summary>把内存所有背包填进存档文档（SO -> (Id, count)）。空背包也写，保持角色行完整。</summary>
    public static void FillSave(CardSaveData save)
    {
        if (save == null) return;
        save.itemBags.Clear();

        foreach (KeyValuePair<int, List<ItemRuntime>> kv in _map)
        {
            CharacterItemSave row = new CharacterItemSave { characterId = kv.Key };
            List<ItemRuntime> bag = kv.Value;

            for (int i = 0; i < bag.Count; i++)
            {
                ItemRuntime it = bag[i];
                if (it == null || it.itemSO == null || it.Count <= 0) continue;
                row.items.Add(new ItemEntrySave { id = it.itemSO.Id, count = it.Count });
            }

            save.itemBags.Add(row);
        }
    }

    /// <summary>
    /// 从存档文档翻译成运行时数据（(Id, count) -> ItemRuntime）。
    /// save 为 null（无存档/存档损坏）时只清空，交给懒播种。
    /// </summary>
    public static void ReadSave(CardSaveData save)
    {
        _map.Clear();

        if (save == null || save.itemBags == null) return;

        for (int i = 0; i < save.itemBags.Count; i++)
        {
            CharacterItemSave row = save.itemBags[i];
            if (row == null) continue;

            List<ItemRuntime> bag = new List<ItemRuntime>();

            if (_library == null)
            {
                Debug.LogWarning("[BagRepository] 读档时物品池为 null，跳过 Id 翻译");
                _map[row.characterId] = bag;
                continue;
            }

            if (row.items != null)
            {
                for (int k = 0; k < row.items.Count; k++)
                {
                    ItemEntrySave e = row.items[k];
                    if (e == null || e.count <= 0) continue;

                    if (!_library.TryGet(e.id, out ItemSO so))
                    {
                        Debug.LogWarning($"[BagRepository] 物品 id={e.id} 在物品池中不存在，已跳过（可能物品池改过）");
                        continue;
                    }

                    AddTo(bag, so, e.count);
                }
            }

            _map[row.characterId] = bag;
        }
    }

    /// <summary>同物品叠加、不同物品追加 —— 与 Character_Bag.AddItems 同语义。</summary>
    private static void AddTo(List<ItemRuntime> bag, ItemSO so, int count)
    {
        if (so == null || count <= 0) return;

        for (int i = 0; i < bag.Count; i++)
        {
            if (bag[i].itemSO == so)
            {
                bag[i].Count += count;
                return;
            }
        }
        bag.Add(new ItemRuntime(so, count));
    }

    /// <summary>编辑器调试：打印当前所有角色的物品种数。</summary>
    public static void LogState()
    {
        foreach (KeyValuePair<int, List<ItemRuntime>> kv in _map)
            Debug.Log($"[BagRepository] 角色 {kv.Key}: {kv.Value.Count} 种物品");
    }
}
