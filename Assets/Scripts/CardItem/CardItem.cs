using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
{
    private RectTransform rect;

    private HandCardItemContainer handContainer;
    private TooltipCanvas tooltipCanvas;

    private CharacterContainer playerCharacter;
    private CharacterContainer enemyCharacter;

    public CardItem_Tween tween;
    public CardItem_View view;

    public int index = 1;

    [SerializeField] private GameObject tooltips;

    public Vector2 originalPos;

    public CardRuntime cardRuntime;
    public CardItemSO cardItemSO;

    private bool isDragging;
    public bool isExiting;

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
    public void ExitHand()
    {
        //离场动画
        isExiting = true;
        Destroy(gameObject);
    }
    private void FollowMouse()
    {
        Vector2 screenMouse = GameInputManager.instance.MouseScreenPos;
        RectTransform cardRect = GetComponent<RectTransform>();
        Rect parentRect = handContainer.GetComponent<RectTransform>().rect;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            handContainer.GetComponent<RectTransform>(),
            screenMouse,
            handContainer.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : handContainer.canvas.worldCamera,
            out Vector2 localMousePos
        );
        tween.SetTargetPosition(localMousePos,tween.dragging_MoveSpeed);

        if(localMousePos.y < dividerY)
            tween.SetTargetScale(bigScale);
        else if(localMousePos.y > dividerY)
            tween.SetTargetScale(smallScale);

    }

    public void Init(CardRuntime cardRuntime, int index = 0)
    {
        this.index = index;

        this.cardRuntime = cardRuntime;
        cardItemSO = cardRuntime.cardItemSO;
        view.BindCard(cardRuntime);

        playerCharacter = handContainer.playerCharacter;
        enemyCharacter = handContainer.enemyCharacter;
    }
    public void Refresh(Vector2 Pos, int index)
    {
        originalPos = Pos;
        this.index = index;
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if(isExiting) return;
        if (handContainer.isDragging == false)
        {
            if (handContainer != null) handContainer.SomeItemBeChoosen(index);

            tween.Card_BeChoosen_Tween();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if(isExiting) return;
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

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isExiting) return;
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
                BackToHand();
            }
        }

    }
    private void BackToHand()
    {
        isDragging = false;
        handContainer.isDragging = false;
        tween.SetTargetScale(1f);
        tween.SetTargetPosition(originalPos);
    }
    public void CardEffected(Character receiver)
    {
        handContainer.RemoveCard(this);
        if (handContainer != null) handContainer.ResetAllCard();
        isDragging = false;
        handContainer.isDragging = false;

        List<CardEffectData> effectDatas = cardItemSO.effectDatas;
        for (int i = 0; i < effectDatas.Count; i++) 
        {
            if(effectDatas[i].effectType == EffectType.Damage)
            {
                receiver.TakeDamageByCard(handContainer.owner, cardRuntime);
            }
            if (effectDatas[i].effectType == EffectType.ApplyStatus)
            {
                receiver.AddBuff(handContainer.owner, effectDatas[i].buffSO, effectDatas[i].AddBuffStackCount);
            }
        }

    }
    public void OnPointerUp(PointerEventData eventData)
    {
        if (isExiting) return;

        TargetType targetType = cardItemSO.cardTarget;

        switch (targetType)
        {
            case TargetType.SingleAlly:
                {
                    for (int i = 0; i < playerCharacter.rectTransforms.Count; i++)
                    {
                        if(UIRectHelper.IsRectOverlap(rect, playerCharacter.rectTransforms[i]) == true && playerCharacter.characters[i].health.isDeaded == false)
                        {
                            CardEffected(playerCharacter.characters[i]);

                        }
                    }
                    break;
                }
            case TargetType.AllAllies:
                {
                    if(UIRectHelper.IsRectOverlap(rect,playerCharacter.rect)== true )
                    {
                        for (int i = 0; i < playerCharacter.rectTransforms.Count && playerCharacter.characters[i].health.isDeaded == false; i++)
                        {
                            CardEffected(playerCharacter.characters[i]);
                        }
                    }
                    break;
                }
            case TargetType.SingleEnemy:
                {
                    for (int i = 0; i < enemyCharacter.rectTransforms.Count; i++)
                    {
                        if (UIRectHelper.IsRectOverlap(rect, enemyCharacter.rectTransforms[i]) == true && enemyCharacter.characters[i].health.isDeaded == false)
                        {
                            CardEffected(enemyCharacter.characters[i]);

                        }
                    }
                    break;
                }
            case TargetType.AllEnemies:
                {
                    if(UIRectHelper.ReferenceEquals(rect,enemyCharacter.rect) == true)
                    {
                        for (int i = 0; i < enemyCharacter.rectTransforms.Count && enemyCharacter.characters[i].health.isDeaded == false; i++)
                        {
                            CardEffected(enemyCharacter.characters[i]);
                        }
                    }
                    break;
                }
        }
    }
}
