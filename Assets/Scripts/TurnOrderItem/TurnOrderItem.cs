using UnityEngine;
using UnityEngine.EventSystems;

public class TurnOrderItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TurnOrderItem_Tween tween;
    [SerializeField] private TurnOrderItem_View view;

    [SerializeField] private BuffInstanceContainer buffInatanceContainer;

    public TurnOrderItemContainer container;

    [SerializeField] private TooltipCanvas tooltipCanvas;

    public Character_Battle owner;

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

        if (buffInatanceContainer == null)
            buffInatanceContainer = GetComponentInChildren<BuffInstanceContainer>(true);
    }
    public void Init(Character_Battle character)
    {
        this.owner = character;
        buffInatanceContainer.Init(character);
        view.Init(character);
    }
    public void Refresh()
    {
        view.Refresh();
        buffInatanceContainer.Refresh();
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        container.SomeItemBeChoosen(owner);
        owner.BeChoosen();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        container.ResetAllTurnOrderItem();
        owner.UnBeChoosen();
    }
    public void ApplyScaleByIndex()
    {
        tween.SetTargetScale(1.2f - index * 0.1f);
    }
    public void ShowTooltip()
    {
        tooltipCanvas.Refresh_TurnOrder(owner);
    }
    public void UnShowTooltip()
    {
        tooltipCanvas.Clear();
    }
}
