using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Item : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    [SerializeField] private Image itemBackground;
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI itemNum;

    public ItemRuntime item;

    private Tooltip itemTooltip;

    private bool isEnter = false;
    private void Update()
    {
        if (isEnter)
        {
            itemTooltip.UpdateTooltipPosition(GameInputManager.instance.MouseScreenPos);

        }
    }
    public void Init(ItemRuntime item,Tooltip itemTooltip)
    {
        if(item == null)
        {
            this.item = item;
            this.itemTooltip = itemTooltip;
            Refresh();
            return;
        }
        this.item = item;
        this.itemTooltip = itemTooltip;
        Refresh();
    }
    public void Refresh()
    {
        if(item == null)
        {
            itemBackground.raycastTarget = false;
            itemIcon.sprite = null;
            itemIcon.raycastTarget = false;
            itemNum.text = string.Empty;
            return;
        }
        itemBackground.raycastTarget = true;
        itemIcon.sprite = item.itemSO.icon;
        itemIcon.raycastTarget = true;
        itemNum.text = item.count > 1 ? item.count.ToString() : "";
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
