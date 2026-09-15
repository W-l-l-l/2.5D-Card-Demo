using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class TurnOrderItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TurnOrderItem_Tween tween;
    [SerializeField] private TurnOrderItem_View view;

    private TurnOrderItemContainer container;

    [SerializeField] private List<BuffInatance> inatances;

    public int index = 1;
    public int Index
    {
        get
        {
            return index;
        }
        set
        {
            index = value;
            ApplyScaleByIndex();
        }
    }
    private void Awake()
    {
        container = GetComponentInParent<TurnOrderItemContainer>();
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        container.SomeItemBeChoosen(index);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        container.ResetAllCard();
    }
    public void ApplyScaleByIndex()
    {
        tween.SetTargetScale(1.2f - index * 0.1f);
    }
}
