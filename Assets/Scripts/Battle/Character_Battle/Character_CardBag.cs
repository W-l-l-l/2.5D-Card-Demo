using System.Collections.Generic;
using UnityEngine;

public class Character_CardBag : MonoBehaviour
{
    private Character_Battle owner;

    public CardDeckRuntime cardDeck;

    private void Awake()
    {
        owner = GetComponent<Character_Battle>();
    }

    /// <summary>
    /// 战斗开始时由 Character_Battle.Init 调用。
    /// 数据源＝DeckRepository 里该角色的[出战卡组]，不再直接读种子 SO。
    /// 必须在 DeckRepository.Initialize 之后调用（GameManager.Awake 已完成）。
    /// </summary>
    public void Setup(int characterId)
    {
        if (characterId == 0)
        {
            Debug.LogError("[CardBag] characterId 为 0（未在 Inspector 手填），卡库/卡组/存档都会互相串号，请补上");
        }

        if (owner == null)
        {
            Debug.LogError("[CardBag] owner 为空，无法播种卡组");
            cardDeck = new CardDeckRuntime(new List<CardItemSO>());
            return;
        }

        // 种子来自 DeckSeedSO（DeckRepository 内部按 characterId 查），此处不再传入
        CharacterDeckData data = DeckRepository.GetOrCreate(characterId);

        if (data == null)
        {
            Debug.LogError($"[CardBag] 角色 {characterId} 卡组数据缺失，牌堆为空");
            cardDeck = new CardDeckRuntime(new List<CardItemSO>());
            return;
        }

        cardDeck = new CardDeckRuntime(data.BattleCards);
    }
    public List<CardRuntime> GetHandCard()
    {
        return cardDeck.handPile;
    }
    public CardRuntime GetHandCardByIndex(int i)
    {
        return cardDeck.handPile[i];
    }
    public List<CardRuntime> GetDrawCard()
    {
        return cardDeck.drawPile;
    }
    public CardRuntime GetDrawCardByIndex(int i)
    {
        return cardDeck.drawPile[i];
    }
    public List<CardRuntime> GetDiscardCard()
    {
        return cardDeck.discardPile;
    }
    public CardRuntime GetDiscardCardByIndex(int i)
    {
        return cardDeck.discardPile[i];
    }
    public void DrawCards(int count)
    {
        cardDeck.DrawCards(count);
    }
    public void DiscardCard(CardRuntime card)
    {
        cardDeck.DiscardCard(card);
    }
    public void HandToDiscard()
    {
        cardDeck.HandToDiscard();
    }
}
