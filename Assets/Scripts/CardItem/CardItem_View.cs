using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardItem_View : MonoBehaviour
{
    [SerializeField] private CardItem cardItem;
    // 持有卡牌运行时实例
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

    /// <summary>
    /// 绑定卡牌运行时实例
    /// </summary>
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
        CardCostText.text = so.baseMultiplier.ToString("F1");
        CardIndexText.text = (cardItem.index + 1).ToString();

        SetHighlight(false);
        SetDisable(!cardRuntime.IsPlayable);
    }

    public void SetHighlight(bool isHighlight)
    {
        CardHighlight.SetActive(isHighlight);
    }

    public void SetDisable(bool isDisabled)
    {
        CardDisabledMask.SetActive(isDisabled);
    }

    public void UnBind()
    {
        cardRuntime = null;
    }
}
