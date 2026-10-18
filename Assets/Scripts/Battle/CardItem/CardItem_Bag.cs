using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem_Bag : CardItem, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>本卡所在容器的排版组件。跨面板移动后需 RebindContent 重取。</summary>
    protected Util_Content content;
    /// <summary>容器 scale（悬停放大以此为基准）。跨面板移动后需重取。</summary>
    protected float baseScale = 1f;

    /// <summary>是否允许悬停弹 tooltip（炼卡页由 DeckContent 下发 false）。</summary>
    [System.NonSerialized] public bool tooltipEnabled = true;

    protected override void Awake()
    {
        base.Awake();
        content = GetComponentInParent<Util_Content>();
        if (content != null) baseScale = content.scale;
    }
    /// <summary>
    /// 重新缓存父级 Util_Content 与 scale。
    /// 换父级（跨面板移动）后旧缓存会过期，必须重绑。
    /// </summary>
    protected void RebindContent()
    {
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
        if (tooltipEnabled) ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tween.SetTargetScale(baseScale);
        UnshowTooltip();
    }

}
