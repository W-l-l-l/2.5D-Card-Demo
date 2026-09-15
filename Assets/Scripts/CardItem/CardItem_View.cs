using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardItem_View : MonoBehaviour
{
    [SerializeField] private CardItem cardItem;

    public CardItemSO cardData;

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

    public void BindCard(CardItemSO cardSo)
    {
        cardData = cardSo;
        RefreshAllView();
    }
    public void RefreshAllView()
    {
        if (cardData == null) return;

        CardArtImage.sprite = cardData.cardArt;
        CardFrame.sprite = cardData.frameSprite;
        CardNameText.text = cardData.cardName;
        CardDescText.text = cardData.description;
        CardCostText.text = cardData.baseMultiplier.ToString("F1");
        CardIndexText.text = (cardItem.index + 1).ToString();

        //元素图标加载逻辑在这里
        //ElementIconImage.sprite = GetElementSprite(CardData.elementType);

        SetHighlight(false);
        SetDisable(false);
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
        cardData = null;
    }
    public CardItemSO getCardItemSO()
    {
        return cardData; 
    }
}