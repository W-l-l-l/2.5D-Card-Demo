using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UI_Panel_Stat : MonoBehaviour
{
    [Header("数值文本（留空则自动按子物体顺序收集）")]
    [SerializeField] private List<TextMeshProUGUI> statTexts = new List<TextMeshProUGUI>();

    private Character_Battle owner;

    public void Init(Character_Battle owner)
    {
        this.owner = owner;
        if (statTexts == null || statTexts.Count == 0) CollectTexts();
        owner.SetupStats();

        Refresh();
    }

    public void Refresh()
    {
        if (owner == null || owner.stats == null) return;
        Stat_Group g = owner.stats.statGroup;

        Set(0, "生命值", g.maxHp.GetValue());
        Set(1, "攻击力", g.attack.GetValue());
        Set(2, "防御力", g.defence.GetValue());
        Set(3, "速度", g.speed.GetValue());
        Set(4, "暴击率", g.critChance.GetValue(), "%");
        Set(5, "暴击伤害", g.critDamage.GetValue(), "%");
        Set(6, "法力值", g.maxMana.GetValue());
        Set(7, "法力回复", g.manaRegen.GetValue());
    }

    private void CollectTexts()
    {
        statTexts = new List<TextMeshProUGUI>();
        for (int i = 0; i < transform.childCount; i++)
        {
            TextMeshProUGUI t = transform.GetChild(i).GetComponentInChildren<TextMeshProUGUI>();
            if (t != null) statTexts.Add(t);
        }
    }

    private void Set(int index, string label, float value, string suffix = "")
    {
        if (index < 0 || index >= statTexts.Count || statTexts[index] == null) return;
        statTexts[index].text = $"{label}:{value:0}{suffix}";
    }
}
