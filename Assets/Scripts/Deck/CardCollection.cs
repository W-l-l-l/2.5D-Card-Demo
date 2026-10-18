using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时的一张卡：SO 引用 + 出战标志。
///
/// 这是"精确到张"的真相 —— 同名多张时，每一张都有自己的 inBattle，
/// 不再靠"前 N 张算出战"来推断。
///
/// 本类不落盘；存盘时由 DeckRepository 翻成 (id, inBattle) 对。
/// </summary>
public class CardEntry
{
    public CardItemSO so;

    public bool inBattle;

    public CardEntry(CardItemSO so, bool inBattle = false)
    {
        this.so = so;
        this.inBattle = inBattle;
    }

    public int Id => so == null ? 0 : so.id;
}

/// <summary>
/// 某个角色的完整卡牌数据：一组卡，每张自带出战标志。
///
/// 取代旧的 { CardCollection all; BattleDeck battle; } 两列表结构。
/// 好处：
///  1) 出战状态精确到"张"，同名卡互不干扰；
///  2) battle 是 all 的子集 —— 天然成立（同一个列表，结构上不可能越界）；
///  3) 将来加"卡牌强化/等级"时，直接在 CardEntry 上挂字段即可。
///
/// 字段与 GameSaveManager.CharacterCardSave 一一对应。
/// </summary>
[System.Serializable]
public class CharacterDeckData
{
    /// <summary>出战卡组总张数上限。同名卡不额外限制。</summary>
    public const int MaxBattle = 20;

    public int characterId;

    /// <summary>该角色的全部卡牌。出战与否看每张自己的 inBattle。</summary>
    public List<CardEntry> cards = new List<CardEntry>();

    /// <summary>卡组内容变了（加卡 / 删卡 / 改出战）。显示层订阅它自动重取。</summary>
    public event System.Action Changed;

    private void Notify()
    {
        if (Changed != null) Changed();
    }

    public int Count => cards.Count;

    /// <summary>出战张数（现算，不缓存）。</summary>
    public int BattleCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < cards.Count; i++)
                if (cards[i] != null && cards[i].inBattle) n++;
            return n;
        }
    }

    public bool IsBattleFull => BattleCount >= MaxBattle;

    // ------------------------------------------------------------------
    // 查询
    // ------------------------------------------------------------------
    /// <summary>库里的同名卡张数。</summary>
    public int CountOf(CardItemSO so)
    {
        if (so == null) return 0;
        int n = 0;
        for (int i = 0; i < cards.Count; i++)
            if (cards[i] != null && cards[i].so == so) n++;
        return n;
    }

    /// <summary>出战里的同名卡张数。</summary>
    public int BattleCountOf(CardItemSO so)
    {
        if (so == null) return 0;
        int n = 0;
        for (int i = 0; i < cards.Count; i++)
            if (cards[i] != null && cards[i].so == so && cards[i].inBattle) n++;
        return n;
    }

    /// <summary>第 i 张是否出战。i 越界返回 false。</summary>
    public bool IsIndexBattle(int i)
    {
        if (i < 0 || i >= cards.Count) return false;
        return cards[i] != null && cards[i].inBattle;
    }

    public int IndexOf(CardEntry entry) => entry == null ? -1 : cards.IndexOf(entry);

    // ------------------------------------------------------------------
    // 修改：一律走这里
    // ------------------------------------------------------------------
    /// <summary>能否把这张切为出战（已在出战则返回 false）。</summary>
    public bool CanToggleToBattle(CardEntry entry)
    {
        if (entry == null) return false;
        if (entry.inBattle) return false;
        return !IsBattleFull;
    }

    /// <summary>
    /// 开关：出战的切为不出战；不出战的在未满时切为出战。
    /// 返回是否真的改动了（未满校验失败时返回 false，不抛异常）。
    /// </summary>
    public bool ToggleBattle(CardEntry entry)
    {
        if (entry == null) return false;

        if (entry.inBattle)
        {
            entry.inBattle = false;
            Notify();
            return true;
        }

        if (IsBattleFull) return false;
        entry.inBattle = true;
        Notify();
        return true;
    }

    /// <summary>把某张设为指定状态。返回是否真的改动了。</summary>
    public bool SetBattle(CardEntry entry, bool inBattle)
    {
        if (entry == null) return false;
        if (entry.inBattle == inBattle) return false;
        if (inBattle && IsBattleFull) return false;
        entry.inBattle = inBattle;
        Notify();
        return true;
    }

    /// <summary>全部撤出出战。</summary>
    public void ClearBattle()
    {
        bool had = false;
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] == null || !cards[i].inBattle) continue;
            cards[i].inBattle = false;
            had = true;
        }
        if (had) Notify();
    }

    /// <summary>
    /// 加一张卡。同名**不合并** —— 每张是独立的 CardEntry，各自带 inBattle。
    /// 出战已满时不给出战身份，退化成非出战（防调用方越界）。
    /// 返回新建的条目，so 为空时返回 null。
    /// </summary>
    public CardEntry AddCard(CardItemSO so, bool inBattle = false)
    {
        if (so == null)
        {
            Debug.LogError($"[Deck] 角色 {characterId} 要加的卡为空，已忽略");
            return null;
        }

        bool wantBattle = inBattle;
        if (wantBattle && IsBattleFull)
        {
            Debug.LogWarning($"[Deck] 角色 {characterId} 出战已满 {MaxBattle} 张，新卡 {so.cardName} 以非出战加入");
            wantBattle = false;
        }

        CardEntry entry = new CardEntry(so, wantBattle);
        cards.Add(entry);
        Notify();
        return entry;
    }

    /// <summary>
    /// 按卡号删卡：优先删非出战（保住出战卡组），非出战不够才动出战并打警告。
    /// 返回实际删除张数；数量不足时只删能删的，调用方自行核对。
    /// </summary>
    public int RemoveCard(int cardId, int count)
    {
        if (count <= 0) return 0;

        int removed = 0;

        for (int i = cards.Count - 1; i >= 0 && removed < count; i--)
        {
            CardEntry e = cards[i];
            if (e == null || e.so == null || e.so.id != cardId || e.inBattle) continue;
            cards.RemoveAt(i);
            removed++;
        }

        for (int i = cards.Count - 1; i >= 0 && removed < count; i--)
        {
            CardEntry e = cards[i];
            if (e == null || e.so == null || e.so.id != cardId) continue;
            Debug.LogWarning($"[Deck] 角色 {characterId} 的出战卡 {e.so.cardName} 被消耗");
            cards.RemoveAt(i);
            removed++;
        }

        if (removed > 0) Notify();
        return removed;
    }

    // ------------------------------------------------------------------
    // 派生视图（现算，供 UI / 战斗用）
    // ------------------------------------------------------------------
    /// <summary>全部卡的 SO（保序）。</summary>
    public List<CardItemSO> AllCards
    {
        get
        {
            List<CardItemSO> list = new List<CardItemSO>(cards.Count);
            for (int i = 0; i < cards.Count; i++)
                if (cards[i] != null && cards[i].so != null) list.Add(cards[i].so);
            return list;
        }
    }

    /// <summary>出战卡的 SO（保序）。</summary>
    public List<CardItemSO> BattleCards
    {
        get
        {
            List<CardItemSO> list = new List<CardItemSO>(cards.Count);
            for (int i = 0; i < cards.Count; i++)
                if (cards[i] != null && cards[i].so != null && cards[i].inBattle) list.Add(cards[i].so);
            return list;
        }
    }

    /// <summary>只取出战的条目（供右面板直接用作显示源）。</summary>
    public List<CardEntry> BattleEntries
    {
        get
        {
            List<CardEntry> list = new List<CardEntry>(cards.Count);
            for (int i = 0; i < cards.Count; i++)
                if (cards[i] != null && cards[i].inBattle) list.Add(cards[i]);
            return list;
        }
    }
}
