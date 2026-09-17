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

    [SerializeField] public Canvas canvas;

    public Character character;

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

        GetAllChildren();
        ApplyCardPositions();
    }
    private void Update()
    {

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
                cards.Add(card);
                card.view.RefreshAllView();
            }
        }

    }
    public void ApplyCardPositions()
    {
        Vector2[] targetPositions = CalculateAllCardPositions();

        for (int i = 0; i < targetPositions.Length; i++)
        {
            if (cards[i] != null)
            {
                cards[i].tween.SetTargetPosition(targetPositions[i]);
                cards[i].Init(targetPositions[i], i);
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
    public void AddCard(CardItemSO cardSO)
    {
        CardItem cardItem = Instantiate(cardItemPrefab, Vector2.zero, Quaternion.identity, transform).GetComponent<CardItem>();
        cardItem.view.BindCard(cardSO);
        GetAllChildren();
        ApplyCardPositions();
    }
    public void RemoveCard(CardItem card)
    {
        if (cards.Contains(card))
        {
            cards.Remove(card);
            ApplyCardPositions();
        }
    }
}