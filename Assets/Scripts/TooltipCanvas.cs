using System.Collections.Generic;
using UnityEngine;

public class TooltipCanvas : MonoBehaviour
{
    [SerializeField] private Tooltip[] tooltips;
    [SerializeField] private CardItem cardItem;

    private int hadBuffIndex = 0;

    private void Awake()
    {
        
    }
    public void ShowSingleBuff(BuffSO buffSO)
    {
        tooltips[0].gameObject.SetActive(true);
        tooltips[1].UpdateTooltip(buffSO.buffName, buffSO.description, buffSO.icon);
        tooltips[1].gameObject.SetActive(true);
    }
    public void Refresh(CardItemSO card)
    {
        hadBuffIndex = 0;
        CardItemSO cardData = cardItem.view.cardData;

        int count_Effect = cardData.effects.Count;
        for (int i=0;i<count_Effect; i++)
        {
            if (cardData.effects[i].buff == null)
                continue;

            BuffSO buff = cardData.effects[i].buff;
            tooltips[hadBuffIndex].UpdateTooltip(buff.buffName, buff.description);
            tooltips[hadBuffIndex].gameObject.SetActive(true);
            hadBuffIndex++;
        }
    }

    public void Clear()
    {
        if (tooltips == null) return;

        for (int i = 0; i < tooltips.Length; i++)
            if (tooltips[i] != null) tooltips[i].SetVisible(false);
    }

}
