using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>卡组页的卡牌详情层：只做放大展示，点非卡牌区域或右键关闭。</summary>
public class UI_Panel_CardDetail : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private CanvasGroup canvasGroup;
    [Tooltip("详情里那张卡，只用 CardItem_View 刷图，不参与交互")]
    [SerializeField] private CardItem_View cardView;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        // 详情只做展示：关掉 Bag 那套「悬停放大 + tooltip」，否则 2.5 倍会被缩成 1.2 倍
        if (cardView != null)
        {
            CardItem_Bag bag = cardView.GetComponent<CardItem_Bag>();
            if (bag != null) bag.enabled = false;
        }

        SetVisible(false);
    }

    /// <summary>显示一张卡。index 是来源卡的序号（卡面显示 index + 1）。</summary>
    public void Open(CardItemSO so, int index)
    {
        if (so == null || cardView == null)
        {
            Debug.LogError("[CardDetail] 卡或卡面缺失，详情无法显示");
            return;
        }

        CardItem card = cardView.GetComponent<CardItem>();
        if (card != null) card.index = index;

        cardView.BindCard(so);

        IsOpen = true;
        transform.SetAsLastSibling();
        SetVisible(true);
    }

    public void Close()
    {
        IsOpen = false;
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        if (canvasGroup == null) return;

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.blocksRaycasts = visible;
        canvasGroup.interactable = visible;
    }

    /// <summary>左键点卡面不关；点其他区域或任意位置的右键都关。</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!IsOpen) return;
        if (eventData.button == PointerEventData.InputButton.Middle) return;

        if (eventData.button == PointerEventData.InputButton.Left
            && IsOnCard(eventData.position, eventData.pressEventCamera))
        {
            return;
        }

        Close();
    }

    private bool IsOnCard(Vector2 screenPos, Camera eventCamera)
    {
        if (cardView == null) return false;

        RectTransform rt = cardView.transform as RectTransform;
        return rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, eventCamera);
    }
}
