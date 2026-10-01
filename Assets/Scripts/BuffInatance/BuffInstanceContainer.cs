using System.Collections.Generic;
using UnityEngine;

public class BuffInstanceContainer : MonoBehaviour
{
    [SerializeField] private TurnOrderItem turnOrderItem;
    private Character_Battle character;

    [SerializeField] private TooltipCanvas tooltipCanvas;

    [SerializeField] private List<BuffInstance> slots = new List<BuffInstance>();


    private void Awake()
    {
    }

    public void Init(Character_Battle character)
    {
        this.character = character;
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].Init(null, character);
        }
        Refresh();
    }

    public void Refresh()
    {
        Clear();
        int effectCount = character.buff.effects.Count;
        for (int i = 0; i < effectCount; i++)
        {
            StatusRuntime effect = character.buff.effects[i];
            slots[i].Refresh(effect);
        }
    }
    private void Clear()
    {
        for(int i=0;i < slots.Count; i++)
        {
            slots[i].gameObject.SetActive(false);
        }
    }
}
