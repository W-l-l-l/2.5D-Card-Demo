using System.Collections.Generic;
using UnityEngine;

public class BuffInatanceContainer : MonoBehaviour
{
    [SerializeField] private TurnOrderItem turnOrderItem;
    private Character character;

    [SerializeField] private TooltipCanvas tooltipCanvas;

    [SerializeField] private List<BuffInatance> slots = new List<BuffInatance>();


    private void Awake()
    {
    }

    public void Init(Character character)
    {
        this.character = character;
        Refresh();
    }

    public void Refresh()
    {
        int effectCount = character.buff.effects.Count;
        for (int i = 0; i < effectCount; i++)
        {
            StatusRuntime effect = character.buff.effects[i];
            slots[i].Init(effect,character);
        }
    }
}
