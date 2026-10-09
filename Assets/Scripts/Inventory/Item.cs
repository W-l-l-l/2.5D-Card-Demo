using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Item : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    [SerializeField] private Image itemBackground;
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI itemNum;

    [SerializeField] private Sprite defaultIcon;

    public ItemRuntime item;

    private Tooltip itemTooltip;

    private bool isEnter = false;
    private void Update()
    {
        if (isEnter)
        {
            itemTooltip.UpdateTooltipPosition(GameManager.Input.MouseScreenPos);

        }
    }
    public void Init(ItemRuntime item, Tooltip itemTooltip)
    {
        this.item = item;
        this.itemTooltip = itemTooltip;
        Refresh();
    }
    public void Refresh()
    {
        if(item == null || item.itemSO == null)
        {
            itemBackground.raycastTarget = false;
            itemIcon.sprite = defaultIcon;
            itemIcon.raycastTarget = false;
            itemNum.text = string.Empty;
            return;
        }
        itemBackground.raycastTarget = true;
        itemIcon.sprite = item.itemSO.icon;
        itemIcon.raycastTarget = true;
        itemNum.text = item.Count > 1 ? item.Count.ToString() : "";
    }



    public void OnPointerEnter(PointerEventData eventData)
    {
        if (item == null || item.itemSO == null)
            return;
        itemTooltip.UpdateTooltip(item.itemSO.itemName, item.itemSO.description);
        isEnter = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (item == null || item.itemSO == null)
            return;
        itemTooltip.UpdateTooltipPosition(new Vector2(1999, 1999));
        isEnter = false;
    }
}
