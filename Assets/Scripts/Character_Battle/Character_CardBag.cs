using System.Collections.Generic;
using UnityEngine;

public class Character_CardBag : MonoBehaviour
{
    private Character_Battle owner;

    public CardDeckRuntime cardDeck;

    private void Awake()
    {
        owner = GetComponent<Character_Battle>();
        cardDeck = new CardDeckRuntime(owner.cardDeckSO);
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
