using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardItem_View : MonoBehaviour
{
    private CardItem cardItem;
    private CardRuntime cardRuntime;
    public CardItemSO cardItemSO;

    [Header("UI节点引用，和Hierarchy一一对应")]
    public Image CardBackground;
    public GameObject CardHighlight;
    public GameObject CardDisabledMask;
    public Image CardArtImage;
    public Image ElementIconImage;
    public Image CardFrame;
    public TextMeshProUGUI CardNameText;
    public TextMeshProUGUI CardDescText;
    public TextMeshProUGUI CardCostText;
    public TextMeshProUGUI CardIndexText;
    public Transform CardVfxRoot;

    private void Awake()
    {
        cardItem = GetComponent<CardItem>();
    }
    public void BindCard(CardRuntime runtime)
    {
        this.cardRuntime = runtime;
        cardItemSO = cardRuntime.cardItemSO;
        RefreshAllView();
    }
    public void BindCard(CardItemSO cardItemSO)
    {
        this.cardItemSO = cardItemSO;
        RefreshAllView_SO(cardItemSO);

    }

    public void RefreshAllView()
    {
        if (cardRuntime == null) return;
        CardItemSO so = cardRuntime.cardItemSO;
        RefreshAllView_SO(so);
    }
    public void RefreshAllView_SO(CardItemSO so)
    {
        if (so == null) return;

        CardArtImage.sprite = so.cardArt;
        CardFrame.sprite = so.frameSprite;
        CardNameText.text = so.cardName;
        CardDescText.text = so.description;
        CardCostText.text = "灵力消耗：" + so.baseCost.ToString();
        CardIndexText.text = (cardItem.index + 1).ToString();

        SetHighlight(false);
        // 注：不在这里做"能否打出"的禁用判定（IsPlayable 属于战斗语义，
        // 且编辑界面不存在灵力）。战斗侧需要禁用表现时自行调 SetDisable。
    }

    /// <summary>
    /// 只刷新卡面序号（= index + 1）。
    /// 用于列表插/删后重排编号，不重刷图文，也不触碰禁用/高亮状态。
    /// </summary>
    public void RefreshIndexText()
    {
        if (CardIndexText == null) return;
        CardIndexText.text = (cardItem.index + 1).ToString();
    }

    public void SetHighlight(bool isHighlight)
    {
        CardHighlight.SetActive(isHighlight);
    }

    public void SetDisable(bool isDisabled)
    {
        CardDisabledMask.SetActive(isDisabled);
    }

    /// <summary>卡面序号显示开关（炼卡页的卡槽里不显示编号）。</summary>
    public void SetIndexVisible(bool visible)
    {
        if (CardIndexText == null) return;
        CardIndexText.gameObject.SetActive(visible);
    }
    public void UnBind()
    {
        cardRuntime = null;
    }
    public void SetFrameColor()
    {

    }
}
