using System.Collections.Generic;
using UnityEngine;

public class TooltipCanvas : MonoBehaviour
{
    [SerializeField] private Tooltip[] tooltips;
    private CardItem cardItem;

    private int hadBuffIndex = 0;

    private void Awake()
    {
        cardItem = GetComponentInParent<CardItem>();
    }
    public void ShowSingleBuff(BuffSO buffSO)
    {
        Clear();
        //tooltips[0].gameObject.SetActive(true);
        tooltips[0].UpdateTooltip(buffSO.statusName, buffSO.description, buffSO.icon);
        tooltips[0].gameObject.SetActive(true);
    }
    public void Refresh_TurnOrder(Character_Battle character)
    {
        int effectCount = character.buff.effects.Count;
        List<StatusRuntime> effects = character.buff.effects;
        for (int i = 0; i < effectCount; i++)
        {
            tooltips[i].UpdateTooltip(effects[i].buffSO);
            tooltips[i].SetVisible(true);
        }
    }
    public void Refresh_Card(CardItemSO cardItemSO)
    {
        hadBuffIndex = 0;
        CardItemSO cardData = cardItem.cardItemSO;
        List<CardEffectData> cardEffectData = cardItemSO.effectDatas;

        int effectCount = cardEffectData.Count;
        for (int i = 0; i < effectCount; i++)
        {
            if (cardEffectData[i].effectType != EffectType.ApplyStatusToTarget)
                continue;

            BuffSO buff = cardEffectData[i].buffSO;
            tooltips[hadBuffIndex].UpdateTooltip(buff);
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
