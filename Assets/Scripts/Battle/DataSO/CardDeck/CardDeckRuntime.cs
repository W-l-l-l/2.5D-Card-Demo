using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CardDeckRuntime
{
    // 牌库（抽牌的地方）
    public List<CardRuntime> drawPile;
    // 手牌
    public List<CardRuntime> handPile;
    // 弃牌堆
    public List<CardRuntime> discardPile;
    // 放逐堆
    public List<CardRuntime> exilePile;

    /// <summary>
    /// 根据静态卡组SO，初始化一套运行时卡组
    /// </summary>
    public CardDeckRuntime(CardDeckSO deckSo)
    {
        drawPile = new List<CardRuntime>();
        handPile = new List<CardRuntime>();
        discardPile = new List<CardRuntime>();
        exilePile = new List<CardRuntime>();

        // 从SO生成CardRuntime实例
        foreach (var cardSo in deckSo.cardList)
        {
            drawPile.Add(new CardRuntime(cardSo));
        }
        // 开局洗牌
        ShuffleDrawPile();
    }

    /// <summary>
    /// 从「已经算好的卡列表」构造一场战斗牌堆。
    /// 供 DeckRepository 的 battle 列表直接传入，避免为临时 SO 兜圈子。
    /// </summary>
    public CardDeckRuntime(IReadOnlyList<CardItemSO> cards)
    {
        drawPile = new List<CardRuntime>();
        handPile = new List<CardRuntime>();
        discardPile = new List<CardRuntime>();
        exilePile = new List<CardRuntime>();

        if (cards != null)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] == null) continue;
                drawPile.Add(new CardRuntime(cards[i]));
            }
        }
        ShuffleDrawPile();
    }
    public void CreateCardToHand(CardRuntime card)
    {
        handPile.Add(card);
    }

    public void ShuffleDrawPile()
    {
        for (int i = drawPile.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            (drawPile[i], drawPile[randomIndex]) = (drawPile[randomIndex], drawPile[i]);
        }
    }

    public void DrawCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            //牌库为空，把弃牌堆洗回牌库
            if (drawPile.Count <= 0)
            {
                if (discardPile.Count <= 0) break;
                drawPile.AddRange(discardPile);
                discardPile.Clear();
                ShuffleDrawPile();
            }

            var card = drawPile[0];
            drawPile.RemoveAt(0);
            handPile.Add(card);
        }
    }

    /// <summary>
    /// 弃一张手牌到弃牌堆
    /// </summary>
    public void DiscardCard(CardRuntime card)
    {
        if (!handPile.Contains(card)) return;
        handPile.Remove(card);
        discardPile.Add(card);
        // 触发离场词条（CardExitTag）
        TriggerCardExit(card);
    }

    public void HandToDiscard()
    {
        // 先拷贝手牌快照，再循环弃牌，避免边遍历边删除导致索引错乱
        List<CardRuntime> tempHand = new List<CardRuntime>(handPile);
        foreach (var card in tempHand)
        {
            DiscardCard(card);
        }
    }

    /// <summary>
    /// 放逐卡牌（手牌->放逐堆）
    /// </summary>
    public void ExileCard(CardRuntime card)
    {
        if (!handPile.Contains(card)) return;
        handPile.Remove(card);
        exilePile.Add(card);
        TriggerCardExit(card);
    }

    /// <summary>
    /// 销毁卡牌，直接移除，不进弃牌/放逐
    /// </summary>
    public void DestroyCard(CardRuntime card)
    {
        if (handPile.Contains(card))
        {
            handPile.Remove(card);
        }
        else if (drawPile.Contains(card))
        {
            drawPile.Remove(card);
        }
        else if (discardPile.Contains(card))
        {
            discardPile.Remove(card);
        }
        else if (exilePile.Contains(card))
        {
            exilePile.Remove(card);
        }
        TriggerCardExit(card);
    }

    // 触发卡牌离场词条
    private void TriggerCardExit(CardRuntime card)
    {
        var tag = card.cardItemSO.cardExitTag;
        // 在这里执行离场效果，交给战斗系统处理
    }

    /// <summary>
    /// 清空所有牌区（战斗结束调用）
    /// </summary>
    public void ClearAll()
    {
        drawPile.Clear();
        handPile.Clear();
        discardPile.Clear();
        exilePile.Clear();
    }
}
