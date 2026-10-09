using System.Collections.Generic;
using UnityEngine;

public class DeckContent : MonoBehaviour
{
    public Character_Battle owner;

    [SerializeField] private Util_Content Util_Content;

    private Transform cardContainer; 
    [SerializeField] private GameObject cardItemPrefab; 

    private readonly List<CardItem> spawned = new List<CardItem>();
    private readonly List<RectTransform> spawnedRects = new List<RectTransform>();

    private void Awake()
    {
        Util_Content = GetComponent<Util_Content>();
        cardContainer = transform;
    }
    public void Init(Character_Battle character)
    {
        owner = character;
        RefreshDeck();
    }

    public void RefreshDeck()
    {
        ClearCards();
        if (owner == null || owner.cardDeckSO == null) return;

        List<CardItemSO> cardList = owner.cardDeckSO.cardList;
        if (cardList == null) return;

        for (int i = 0; i < cardList.Count; i++)
        {
            if (cardList[i] == null) continue;
            AddCard(cardList[i], i);
        }
        Util_Content.Refresh(spawnedRects);
    }

    private void AddCard(CardItemSO so, int index)
    {
        if (cardItemPrefab == null || cardContainer == null) return;

        GameObject go = Instantiate(cardItemPrefab, cardContainer);
        CardItem_Bag item = go.GetComponent<CardItem_Bag>();
        if (item == null) { Destroy(go); return; }

        item.Init(new CardRuntime(so), index);
        item.view.SetDisable(false);
        item.view.SetHighlight(false);

        spawned.Add(item);
        spawnedRects.Add(go.transform as RectTransform);
    }

    private void ClearCards()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] == null) continue;
            spawned[i].gameObject.SetActive(false);
            spawned[i].transform.SetParent(null);
            Destroy(spawned[i].gameObject);
        }
        spawned.Clear();
        spawnedRects.Clear();
    }
}
