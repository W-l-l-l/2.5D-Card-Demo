using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TurnOrderItemContainer : MonoBehaviour
{
    public static TurnOrderItemContainer instance;

    [SerializeField] private int maxCount;

    [SerializeField] private float spacing_y;

    [SerializeField] private List<TurnOrderItem> turnOrders = new List<TurnOrderItem>();

    [SerializeField] private GameObject TurnOrderItemPrefab;

    [Header("放大程度")]
    [SerializeField] private float maxScale;
    [SerializeField] private float minScale;

    [SerializeField] private CharacterContainer playerContainer;

    [SerializeField] private List<Character_Battle> allCharacter = new List<Character_Battle>();

    public Dictionary<Character_Battle, int> characterOrderDic = new Dictionary<Character_Battle, int>();

    private Character_Battle[] sortedCharacters;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }
    private void Start()
    {
    }
    public void Init(List<Character_Battle> players,List<Character_Battle> enemys)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
        turnOrders.Clear();
        allCharacter.Clear();

        List<Character_Battle> tempChars = new List<Character_Battle>();
        tempChars.AddRange(players);
        tempChars.AddRange(enemys);
        allCharacter.AddRange(tempChars);

        characterOrderDic = CalculateAllOrders_Init();

        foreach (var c in tempChars)
        {
            AddTurnOrderItem(c);
        }

        Refresh_view();

        ApplyItemPosition();
    }
    public void AfterCharacterAction()
    {
        if (sortedCharacters == null || sortedCharacters.Length == 0) return;

        Character_Battle firstChar = sortedCharacters[0];
        Character_Battle secondChar = sortedCharacters[1];

        float speedVal = firstChar.stats.statGroup.speed.GetValue();
        characterOrderDic[firstChar] = (int)(10000 / speedVal);

        int firstOrder = characterOrderDic[firstChar];
        int secondOrder = characterOrderDic[secondChar];

        int shouldReduceOrder = Mathf.Min(firstOrder, secondOrder);

        foreach (var kvp in characterOrderDic.ToList())
        {
            Character_Battle ch = kvp.Key;
            if (ch.isDeaded)
            {
                characterOrderDic[ch] = 9999;
                continue;
            }
            characterOrderDic[ch] -= shouldReduceOrder;
            ch.mana.HealMana(ch.stats.statGroup.manaRegen.GetValue() * shouldReduceOrder);
        }

        SortedCharacters(characterOrderDic);
        SortedTurnOrderItems();
        Refresh_view();
        ApplyItemPosition();
    }
    public void Refresh_NextTurn()
    {
        AfterCharacterAction();
        SortedCharacters(characterOrderDic);
        SortedTurnOrderItems();

        ApplyItemPosition();
    }
    public void Refresh_view()
    {
        for (int i = 0; i < turnOrders.Count; i++)
        {
            turnOrders[i].Refresh();
        }
    }
    public Character_Battle GetFirstCharacter()
    {
        if (sortedCharacters == null || sortedCharacters.Length == 0)
            return null;
        return sortedCharacters[0];
    }
    public TurnOrderItem GetFirstTurnOrder()
    {
        if(turnOrders.Count == 0)
            return null;
        return turnOrders[0];
    }
    public void AddTurnOrderItem(Character_Battle character)
    {
        if (character == null) return;
        GameObject newTurnOrderItem_GameObject = Instantiate(TurnOrderItemPrefab,transform);
        TurnOrderItem newTurnOrderItem = newTurnOrderItem_GameObject.GetComponent<TurnOrderItem>();

        turnOrders.Add(newTurnOrderItem);

        newTurnOrderItem.Init(character);
    }

    public void ResetAllTurnOrderItem()
    {
        foreach (TurnOrderItem trunOrder in turnOrders)
        {
            trunOrder.ApplyScaleByIndex();
            trunOrder.transform.SetSiblingIndex(trunOrder.index);
            trunOrder.UnShowTooltip();
        }
        ApplyItemPosition();
    }

    public void ApplyItemPosition()
    {
        Vector2[] targetPositions = CalculateAllItemPositions();

        SortedTurnOrderItems();

        for (int i = 0; i < turnOrders.Count; i++)
        {
            if (turnOrders[i] != null)
            {
                turnOrders[i].tween.SetTargetPosition(targetPositions[i]);
                turnOrders[i].tween.SetTargetScale(Mathf.Clamp01( 1 - i * 0.1f));
            }
        }
    }
    private Vector2[] CalculateAllItemPositions()
    {
        int count = turnOrders.Count;
        Vector2[] targetPositions = new Vector2[count];

        if (count == 0) return targetPositions;

        for (int i = 0; i < count; i++)
        {
            float y = 0 + i * spacing_y;
            Vector2 pos = new Vector2(0, y);
            targetPositions[i] = pos;
        }

        return targetPositions;
    }

    private Dictionary<Character_Battle,int> CalculateAllOrders_Init()
    {
        Dictionary<Character_Battle,int> Dic = new Dictionary<Character_Battle,int>();
        for (int i = 0; i < allCharacter.Count; i++) 
        {
            Character_Battle character = allCharacter[i];
            if(character.isDeaded == true)
            {
                Dic.Add(character, 9999);
                continue;
            }
            int order = (int)(10000 / character.stats.statGroup.speed.GetValue());
            Dic.Add(character, order);
        }

        SortedCharacters(Dic);
        SortedTurnOrderItems();

        Character_Battle firstChar = sortedCharacters[0];
        int firstOrder = Dic[firstChar];

        foreach (var kvp in Dic.ToList())
        {
            Character_Battle ch = kvp.Key;
            if (ch.isDeaded)
            {
                Dic[ch] = 9999;
                continue;
            }
            Dic[ch] -= firstOrder;
        }

        return Dic;
    }
    private void SortedCharacters(Dictionary<Character_Battle, int> dic)
    {
        var sorted = dic
            .OrderBy(kvp => kvp.Value)
            .ThenBy(kvp => allCharacter.IndexOf(kvp.Key))
            .Select(kvp => kvp.Key)
            .ToArray();
        sortedCharacters = sorted;
    }
    private void SortedTurnOrderItems()
    {
        List<TurnOrderItem> finalTurnOrderItems = new List<TurnOrderItem>();
        if (sortedCharacters == null)
        {
            turnOrders = finalTurnOrderItems;
            return;
        }
        foreach (var ch in sortedCharacters)
        {
            var item = turnOrders.FirstOrDefault(x => x.owner == ch);
            if (item != null)
            {
                finalTurnOrderItems.Add(item);
            }
        }
        turnOrders = finalTurnOrderItems;
    }
    public void SomeItemBeChoosen(Character_Battle character)
    {
        int index = -1;
        for (int i = 0; i < turnOrders.Count; i++)
        {
            if (turnOrders[i].owner == character)
            {
                index = i;
                break;
            }
        }
        for (int i = 0; i < turnOrders.Count; i++)
        {
            TurnOrderItem turnOrderItem = turnOrders[i];
            if (i == index)
            {
                turnOrderItem.tween.SetTargetScale(maxScale);
                turnOrderItem.transform.SetAsLastSibling();
                turnOrderItem.ShowTooltip();
                continue;
            }
            if (Mathf.Abs(i - index) == 1)
            {
                turnOrderItem.tween.SetTargetScale(1f);
                continue;
            }
            float targetScale = Mathf.Clamp(1 - Mathf.Abs(i - index) * 0.1f, minScale, 1);
            turnOrderItem.tween.SetTargetScale(targetScale);
        }
    }
    public void RemoveDeadCharacter(Character_Battle deadChar)
    {
        allCharacter.Remove(deadChar);
        var targetItem = turnOrders.FirstOrDefault(x => x.owner == deadChar);
        if (targetItem != null)
        {
            Destroy(targetItem.gameObject);
        }
        characterOrderDic.Remove(deadChar);
        SortedCharacters(characterOrderDic);
        SortedTurnOrderItems();
        ApplyItemPosition();
    }
}
