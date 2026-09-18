using System.Collections.Generic;
using UnityEngine;

public class HandCardItemContainer : MonoBehaviour
{
    private RectTransform rect;

    private float width;
    private float height;

    [SerializeField] private List<CardItem> cards = new List<CardItem>();

    [SerializeField] private GameObject cardItemPrefab;
    [SerializeField] private CardItemSO defaultCardItemSO;
    [SerializeField] private TurnOrderItemContainer turnOrderItemContainer;
    public CharacterContainer playerCharacter;
    public CharacterContainer enemyCharacter;

    [SerializeField] public Canvas canvas;

    public Character owner;

    [Header("放大程度")]
    [SerializeField] private float maxScale;
    [SerializeField] private float minScale;

    public bool isDragging;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }
    private void Start()
    {
        width = rect.rect.width;
        height = rect.rect.height;

        ApplyCardPositions();


    }
    private void Update()
    {

    }
    public void DrawCards(int count)
    {
        GetCharacter();
        owner.cardBag.HandToDiscard();
        owner.cardBag.DrawCards(5);
        ShowHandCards(owner.cardBag.GetHandCard());
    }
    public void GetCharacter()
    {
        TurnOrderItem turnOrderItem = turnOrderItemContainer.GetFirstTurnOrder();
        GetCharacter(turnOrderItem);
    }
    public void GetCharacter(TurnOrderItem turnOrderItem)
    {
        owner = turnOrderItem.owner;
    }
    public void ShowHandCards(List<CardRuntime> handPile)
    {
        ClearHandCard();
        for (int i=0;i<handPile.Count; i++)
        {
            AddCard(handPile[i]);
        }
    }
    public void TurnCardByCharacter(Character character)
    {

    }
    public void SomeItemBeChoosen(int index)
    {
        if(isDragging == true)
        {
            return;
        }
        for (int i = 0; i < cards.Count; i++)
        {
            CardItem cardItem = cards[i];
            if (cardItem == null) continue;
            if (cardItem.tween == null) continue;
            if(i == index)
            {
                cardItem.tween.SetTargetScale(maxScale);
                cardItem.transform.SetAsLastSibling();
                cardItem.ShowTooltip();
                continue;
            }
            if (Mathf.Abs(i - index) == 1)
            {
                cardItem.tween.SetTargetScale(1f);
                continue;
            }
            float targetScale = Mathf.Clamp(1 - Mathf.Abs(i - index) * 0.1f,minScale,1);
            cardItem.tween.SetTargetScale(targetScale);
        }
    }
    public void ResetAllCard()
    {
        foreach(CardItem cardItem in cards)
        {
            if (cardItem == null) continue;
            if (cardItem.tween == null) continue;
            cardItem.tween.SetTargetScale(1f);
            cardItem.transform.SetSiblingIndex(cardItem.index);
            cardItem.UnshowTooltip();
        }
    }
    public void GetAllChildren()
    {
        cards.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.TryGetComponent(out CardItem card))
            {
                if(card.isExiting == false)
                {
                    cards.Add(card);
                }
            }
        }

    }
    public void ApplyCardPositions()
    {
        //GetAllChildren();

        Vector2[] targetPositions = CalculateAllCardPositions();

        for (int i = 0; i < targetPositions.Length; i++)
        {
            if (cards[i] != null)
            {
                cards[i].tween.SetTargetPosition(targetPositions[i]);
                cards[i].Refresh(targetPositions[i],i);
            }
        }
    }
    private Vector2[] CalculateAllCardPositions()
    {
        int count = cards.Count;
        Vector2[] targetPositions = new Vector2[count];

        if (count == 0) return targetPositions;

        float offset = width / (count + 1);

        for (int i = 0; i < count; i++)
        {
            float pos_x = -width / 2 + offset * (i + 1);
            Vector2 pos = new Vector2(pos_x, 0);
            targetPositions[i] = pos;
        }

        return targetPositions;
    }
    public void AddCard(CardRuntime cardRuntime)
    {
        CardItem cardItem = Instantiate(cardItemPrefab, transform).GetComponent<CardItem>();
        cardItem.Init(cardRuntime);

        cards.Add(cardItem);

        ApplyCardPositions();
    }
    public void RemoveCard(CardItem card)
    {
        if (cards.Remove(card))
        {
            card.ExitHand();
            owner.cardBag.DiscardCard(card.cardRuntime);
            Destroy(card.gameObject, 0.3f);
            ApplyCardPositions();
        }
    }
    public void RemoveCard(int index)
    {
        if (index < 0 || index >= cards.Count) return;
        CardItem card = cards[index];
        RemoveCard(card);
    }
    public void ClearHandCard()
    {
        for (int i = cards.Count - 1; i >= 0; i--)
        {
            CardItem card = cards[i];
            cards.RemoveAt(i);
            Destroy(card.gameObject);
        }
        //cards.Clear();
        ApplyCardPositions();
    }

}