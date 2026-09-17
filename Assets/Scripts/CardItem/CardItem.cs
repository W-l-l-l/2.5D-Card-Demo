using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler
{
    private RectTransform rect;

    private HandCardItemContainer handContainer;
    private TooltipCanvas tooltipCanvas;

    public CardItem_Tween tween;
    public CardItem_View view;

    public int index = 1;

    [SerializeField] private GameObject tooltips;

    public Vector2 originalPos;

    [SerializeField] private List<StatusRuntime> effects;

    private bool isDragging;

    [Header("跟随时动画")]
    [Range(0.1f,1f)]
    [SerializeField] private float smallScale;
    [Range(1f,1.5f)]
    [SerializeField] private float bigScale;
    [SerializeField] private float dividerY;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        handContainer = GetComponentInParent<HandCardItemContainer>();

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
        if (isDragging)
        {
            FollowMouse();
        }
    }
    private void FollowMouse()
    {
        Vector2 screenMouse = GameInputManager.Instance.MouseScreenPos;
        RectTransform cardRect = GetComponent<RectTransform>();
        Rect parentRect = handContainer.GetComponent<RectTransform>().rect;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            handContainer.GetComponent<RectTransform>(),
            screenMouse,
            handContainer.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : handContainer.canvas.worldCamera,
            out Vector2 localMousePos
        );
        tween.SetTargetPosition(localMousePos);

        if(localMousePos.y < dividerY)
            tween.SetTargetScale(bigScale);
        else if(localMousePos.y > dividerY)
            tween.SetTargetScale(smallScale);

    }

    public void Init(Vector2 Pos,int index)
    {
        //this.index = index;
        //originalPos = Pos;

        //effects = view.cardData.effects;
        //for (int i = 0; i < effects.Count; i++)
        //{
        //    effects[i].ChangeApplier(handContainer.character);
        //}
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (handContainer.isDragging == false)
        {
            if (handContainer != null) handContainer.SomeItemBeChoosen(index);

            tween.Card_BeChoosen_Tween();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (handContainer.isDragging == false)
        {
            if (handContainer != null) handContainer.ResetAllCard();
            tween.Card_UnBeChoosen_Tween();
        }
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

    public void OnPointerDown(PointerEventData eventData)
    {
        if(eventData.button == PointerEventData.InputButton.Left)
        {
            if (handContainer.isDragging == false)
            {
                isDragging = true;
                handContainer.isDragging = true;
                tween.SetTargetScale(1.5f);
                UnshowTooltip();
            }
        }
        if(eventData.button == PointerEventData.InputButton.Right)
        {
            if(handContainer.isDragging == true)
            {
                isDragging = false;
                handContainer.isDragging = false;
                tween.SetTargetScale(1f);
                tween.SetTargetPosition(originalPos);
            }
        }

    }
}
