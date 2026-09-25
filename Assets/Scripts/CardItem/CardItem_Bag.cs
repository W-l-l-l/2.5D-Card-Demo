using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem_Bag : CardItem, IPointerEnterHandler, IPointerExitHandler
{
    protected override void Awake()
    {
        base.Awake();
    }
    private void Start()
    {
    }
    private void Update()
    {

    }


    public override void Init(CardRuntime cardRuntime, int index = 0)
    {
        base.Init(cardRuntime, index);
        if (cardItemSO != null)
        {
            view.BindCard(cardItemSO);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tween.SetTargetScale(1.2f);

        ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tween.SetTargetScale(1f);

        UnshowTooltip();
    }
  
}
