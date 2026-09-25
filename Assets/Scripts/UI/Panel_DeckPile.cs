using System.Collections.Generic;
using UnityEngine;

public class Panel_DeckPile : Singleton<Panel_DeckPile>
{
    [SerializeField] private Transform CardContainer;

    [SerializeField] private GameObject cardItem_Bag_Prefab;

    private int currentIndex;

    private InputAction_System escInput;

    private void OnEnable()
    {
        escInput = GameInputManager.instance.input;
        if (escInput != null) escInput.UI.ESC.performed += OnESCPerformed;
    }
    private void OnDisable()
    {
        if (escInput != null) escInput.UI.ESC.performed -= OnESCPerformed;
    }
    private void Start()
    {
    }
    public void ShowDrawPile()
    {
        gameObject.SetActive(true);
        ShowDeck(BattleManager.instance.character_ThisTurn.cardBag.GetDrawCard());
    }
    public void ShowDiscardPile()
    {
        gameObject.SetActive(true);
        ShowDeck(BattleManager.instance.character_ThisTurn.cardBag.GetDiscardCard());
    }
    public void ShowDeck(List<CardRuntime> cards)
    {
        DestoryAllCard();

        for (int i = 0; i < cards.Count; i++)
        {
            AddCard(cards[i]);
        }
    }
    public void OnESCPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        gameObject.SetActive(false);
    }
    private void AddCard(CardRuntime card)
    {
        GameObject _card = Instantiate(cardItem_Bag_Prefab,CardContainer);
        CardItem_Bag _cardItem_Bag = _card.GetComponent<CardItem_Bag>();
        _cardItem_Bag.index = currentIndex;
        currentIndex++;
        _cardItem_Bag.view.BindCard(card);
    }
    private void DestoryAllCard()
    {
        for (int i = 0; i < CardContainer.childCount; i++)
        {
            GameObject _card = CardContainer.GetChild(i).gameObject;
            Destroy(_card);
        }
        currentIndex = 0;
    }
}
