using UnityEngine;
using UnityEngine.EventSystems;

public class TurnOrderItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TurnOrderItem_Tween tween;
    [SerializeField] private TurnOrderItem_View view;

    [SerializeField] private BuffInatanceContainer buffInatanceContainer;

    private TurnOrderItemContainer container;

    [SerializeField] private TooltipCanvas tooltipCanvas;

    public Character character;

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
            buffInatanceContainer = GetComponentInChildren<BuffInatanceContainer>(true);
    }
    public void Init(Character character)
    {
        this.character = character;
        buffInatanceContainer.Init(character);
        view.Init(character);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        container.SomeItemBeChoosen(index);
        character.BeChoosen();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        container.ResetAllCard();
        character.UnBeChoosen();
    }
    public void ApplyScaleByIndex()
    {
        tween.SetTargetScale(1.2f - index * 0.1f);
    }
    public void ShowTooltip()
    {
        tooltipCanvas.Refresh_TurnOrder(character);
    }
    public void UnShowTooltip()
    {
        tooltipCanvas.Clear();
    }
}
