using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Deck_", menuName = "沧澜界/卡组", order = 1)]
public class CardDeckSO : ScriptableObject
{
    [Tooltip("卡组名称")]
    public string deckName;
    [Tooltip("卡组卡牌列表，存放卡牌SO，用于构建卡组")]
    public List<CardItemSO> cardList;
}
