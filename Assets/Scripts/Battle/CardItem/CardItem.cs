using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem : MonoBehaviour
{
    protected RectTransform rect;

    protected TooltipCanvas tooltipCanvas;

    public CardItem_Tween tween {  get; private set; }
    public CardItem_View view {  get; private set; }

    [SerializeField] protected GameObject tooltips;

    public CardRuntime cardRuntime;
    public CardItemSO cardItemSO;

    public int index;
    public Vector2 originalPos;



    protected virtual void Awake()
    {
        rect = GetComponent<RectTransform>();

        if (tooltips != null) tooltipCanvas = tooltips.GetComponent<TooltipCanvas>();
        if (tooltipCanvas == null) tooltipCanvas = GetComponentInChildren<TooltipCanvas>(true);

        tween = GetComponent<CardItem_Tween>();
        view = GetComponent<CardItem_View>();
    }
    private void Start()
    {
    }
    private void Update()
    {

    }

    public virtual void Init(CardRuntime cardRuntime, int index = 0)
    {
        this.cardRuntime = cardRuntime;
        cardItemSO = cardRuntime.cardItemSO;
        view.BindCard(cardRuntime);
    }

    public void ShowTooltip()
    {
        if (tooltips == null) return;

        tooltips.SetActive(true);

        if (tooltipCanvas == null) return;

        if (view == null || view.cardItemSO == null)
        {
            tooltipCanvas.Clear();
            return;
        }
        tooltipCanvas.Refresh_Card(view.cardItemSO);
    }
    public void UnshowTooltip()
    {
        if (tooltips == null) return;
        tooltips.SetActive(false);
    }
}
