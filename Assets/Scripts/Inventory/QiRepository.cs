using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时唯一真相：characterId -> 该角色的五行气（List&lt;Qi&gt;）。
///
/// 纪律：
///  - 外部只读 Get(id)，改数据一律走 Character_Qi 上的方法；
///  - 本类不引用任何显示层，也不引用 CardItemSO / ItemSO；
///  - 与 DeckRepository / BagRepository 同构，只做编排。
///
/// 气必须住在这里而不是住在 Character_Qi 组件上：世界场景纳完气之后，
/// 进战斗是 Instantiate 出的新实例，挂在组件上的气会随实例一起丢。
///
/// 生命周期：读档由 GameSaveManager.LoadAll 触发；播种是懒的，
/// 某个 characterId 第一次被访问且库里没有时才按五行默认值建。
/// </summary>
public static class QiRepository
{
    /// <summary>五行顺序，与气环的 barTexts（金木水火土）一一对应。</summary>
    private static readonly ElementType[] FiveElements =
    {
        ElementType.Metal,
        ElementType.Wood,
        ElementType.Water,
        ElementType.Fire,
        ElementType.Earth,
    };

    private static readonly Dictionary<int, List<Qi>> _map = new Dictionary<int, List<Qi>>();

    /// <summary>取某角色的气，没有则返回 null（用 GetOrCreate 才会建）。</summary>
    public static List<Qi> Get(int characterId)
    {
        return _map.TryGetValue(characterId, out List<Qi> list) ? list : null;
    }

    /// <summary>
    /// 取某角色的气；不存在时按五行默认值建一个。
    /// 返回的是 Repository 持有的那个 List 实例，调用方直接改它即可。
    /// 出口处强制「五行齐全」：存表非空不等于五行齐（旧存档/外部改动都可能留缺口），
    /// 缺哪一行，哪一行的气就永远加不进去，所以每次取用时都补齐。
    /// </summary>
    public static List<Qi> GetOrCreate(int characterId)
    {
        if (_map.TryGetValue(characterId, out List<Qi> exist))
        {
            Normalize(exist);
            return exist;
        }

        List<Qi> list = new List<Qi>(FiveElements.Length);
        for (int i = 0; i < FiveElements.Length; i++)
            list.Add(new Qi(FiveElements[i], Qi.DefaultMaxValue));

        _map[characterId] = list;
        return list;
    }

    /// <summary>清空所有运行时数据（重新开局用）。</summary>
    public static void Reset() => _map.Clear();

    // ------------------------------------------------------------------
    // 与存档互转（只由 GameSaveManager.SaveAll / LoadAll 调用）
    // ------------------------------------------------------------------
    /// <summary>把内存所有角色的气填进存档文档（Qi -> (elementType, maxValue, currentValue)）。空气表也写，保持角色行完整。</summary>
    public static void FillSave(CardSaveData save)
    {
        if (save == null) return;
        save.qiStates.Clear();

        foreach (KeyValuePair<int, List<Qi>> kv in _map)
        {
            CharacterQiSave row = new CharacterQiSave { characterId = kv.Key };
            List<Qi> list = kv.Value;

            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    Qi qi = list[i];
                    if (qi == null || qi.elementType == ElementType.Empty) continue;

                    row.qi.Add(new QiEntrySave
                    {
                        elementType = (int)qi.elementType,
                        maxValue = qi.maxValue,
                        currentValue = qi.currentValue,
                    });
                }
            }

            save.qiStates.Add(row);
        }
    }

    /// <summary>
    /// 从存档文档翻译成运行时数据（(elementType, maxValue, currentValue) -> Qi）。
    /// save 为 null（无存档/存档损坏）时只清空，交给懒播种。
    /// </summary>
    public static void ReadSave(CardSaveData save)
    {
        _map.Clear();

        if (save == null || save.qiStates == null) return;

        for (int i = 0; i < save.qiStates.Count; i++)
        {
            CharacterQiSave row = save.qiStates[i];
            if (row == null) continue;

            List<Qi> list = new List<Qi>(FiveElements.Length);

            if (row.qi != null)
            {
                for (int k = 0; k < row.qi.Count; k++)
                {
                    QiEntrySave e = row.qi[k];
                    if (e == null) continue;

                    ElementType elementType = (ElementType)e.elementType;
                    if (elementType == ElementType.Empty)
                    {
                        Debug.LogWarning($"[QiRepository] 角色 {row.characterId} 的存档含非法五行 {e.elementType}，已跳过");
                        continue;
                    }
                    if (Find(list, elementType) != null)
                    {
                        Debug.LogWarning($"[QiRepository] 角色 {row.characterId} 的存档里 {elementType} 重复，已跳过");
                        continue;
                    }

                    list.Add(new Qi(elementType, e.maxValue) { currentValue = e.currentValue });
                }
            }

            Normalize(list);
            _map[row.characterId] = list;
        }
    }

    /// <summary>兜底脏存档：补齐缺失的五行行，并把数值修到合法区间（maxValue <= 0 会让进位死循环）。</summary>
    private static void Normalize(List<Qi> list)
    {
        for (int i = 0; i < FiveElements.Length; i++)
        {
            ElementType elementType = FiveElements[i];
            Qi qi = Find(list, elementType);

            if (qi == null)
            {
                list.Add(new Qi(elementType, Qi.DefaultMaxValue));
                continue;
            }

            if (qi.maxValue <= 0f)
            {
                Debug.LogWarning($"[QiRepository] {elementType} 的 maxValue 非法（{qi.maxValue}），已重置为 {Qi.DefaultMaxValue}");
                qi.maxValue = Qi.DefaultMaxValue;
            }
            qi.currentValue = Mathf.Clamp(qi.currentValue, 0f, qi.maxValue);
        }
    }

    /// <summary>按五行取某一行，没有则返回 null。</summary>
    private static Qi Find(List<Qi> list, ElementType elementType)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].elementType == elementType) return list[i];
        }
        return null;
    }

    /// <summary>编辑器调试：打印当前所有角色的气。</summary>
    public static void LogState()
    {
        foreach (KeyValuePair<int, List<Qi>> kv in _map)
        {
            string detail = string.Empty;
            List<Qi> list = kv.Value;

            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    Qi qi = list[i];
                    if (qi == null) continue;
                    detail += $" {qi.elementType}:{qi.currentValue:F2}/{qi.maxValue:F2}";
                }
            }

            Debug.Log($"[QiRepository] 角色 {kv.Key}:{detail}");
        }
    }
}
