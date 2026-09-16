using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    private HandCardItemContainer handContainer;
    private TooltipCanvas tooltipCanvas;

    public CardItem_Tween tween;
    public CardItem_View view;

    public int index = 1;

    [SerializeField] private GameObject tooltips;

    private void Awake()
    {
        handContainer = GetComponentInParent<HandCardItemContainer>();

        if (tooltips != null) tooltipCanvas = tooltips.GetComponent<TooltipCanvas>();
        if (tooltipCanvas == null) tooltipCanvas = GetComponentInChildren<TooltipCanvas>(true);

        tween = GetComponent<CardItem_Tween>();
        view = GetComponent<CardItem_View>();
    }
    private void Start()
    {
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (handContainer != null) handContainer.SomeItemBeChoosen(index);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (handContainer != null) handContainer.ResetAllCard();
    }
    public void ShowTooltip()
    {
        if (tooltips == null) return;

        tooltips.SetActive(true);

        if (tooltipCanvas == null) return;

        if (view == null || view.cardData == null)
        {
            tooltipCanvas.Clear();
            return;
        }
        tooltipCanvas.Refresh_Card(view.cardData);
    }
    public void UnshowTooltip()
    {
        if (tooltips == null) return;
        tooltips.SetActive(false);
    }
}
