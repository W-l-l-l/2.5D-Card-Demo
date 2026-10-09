using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem_Bag : CardItem, IPointerEnterHandler, IPointerExitHandler
{
    private Util_Content content;
    private float baseScale = 1f;
    protected override void Awake()
    {
        base.Awake();
        content = GetComponentInParent<Util_Content>();
        if (content != null) baseScale = content.scale;
    }
    private void Start()
    {
    }
    private void Update()
    {

    }


    public override void Init(CardRuntime cardRuntime, int index = 0)
    {
        this.index = index;
        base.Init(cardRuntime, index);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tween.SetTargetScale(baseScale * 1.2f);
        ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tween.SetTargetScale(baseScale);
        UnshowTooltip();
    }

}
