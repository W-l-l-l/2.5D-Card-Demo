using System.Collections.Generic;
using UnityEngine;

public class Character_CardBag : MonoBehaviour
{
    [SerializeField] private Character character;

    public CardDeckRuntime cardDeck;

    private void Awake()
    {
        cardDeck = new CardDeckRuntime(character.cardDeckSO);
    }
    public List<CardRuntime> GetHandCard()
    {
        return cardDeck.handPile;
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
