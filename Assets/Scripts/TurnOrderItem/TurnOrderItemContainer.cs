using System.Collections.Generic;
using UnityEngine;

public class TurnOrderItemContainer : MonoBehaviour
{
    [SerializeField] private int maxCount;

    [SerializeField] private float spacing_y;

    [SerializeField] private List<TurnOrderItem> turnOrders = new List<TurnOrderItem>();

    [SerializeField] private GameObject TurnOrderItemPrefab;

    [Header("放大程度")]
    [SerializeField] private float maxScale;
    [SerializeField] private float minScale;

    [SerializeField] private CharacterContainer playerContainer;

    private void Start()
    {
    }
    public TurnOrderItem GetFirstTurnOrder()
    {
        return turnOrders[0];
    }
    public void AddTurnOrderItem(Character character)
    {
        GameObject newTurnOrderItem_GameObject = Instantiate(TurnOrderItemPrefab,transform.position,Quaternion.identity,transform);
        TurnOrderItem newTurnOrderItem = newTurnOrderItem_GameObject.GetComponent<TurnOrderItem>();
        newTurnOrderItem.Init(character);

        ApplyItemPosition();

    }
    public void SomeItemBeChoosen(int index)
    {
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
    public void ResetAllCard()
    {
        foreach (TurnOrderItem trunOrder in turnOrders)
        {
            trunOrder.ApplyScaleByIndex();
            trunOrder.transform.SetSiblingIndex(trunOrder.index);
            trunOrder.UnShowTooltip();
        }
    }
    public void GetAllChildren()
    {
        turnOrders.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            TurnOrderItem item = transform.GetChild(i).GetComponent<TurnOrderItem>();

            if (item == null)
                continue;

            turnOrders.Add(item);
            item.Index = i;
        }
    }

    public void ApplyItemPosition()
    {
        GetAllChildren();

        Vector2[] targetPositions = CalculateAllItemPositions();

        for (int i = 0; i < turnOrders.Count; i++)
        {
            if (turnOrders[i] != null)
            {
                turnOrders[i].tween.SetTargetPosition(targetPositions[i]);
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
}
