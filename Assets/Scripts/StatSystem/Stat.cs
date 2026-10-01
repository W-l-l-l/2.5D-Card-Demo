using System;
using System.Collections.Generic;
using UnityEngine;

public enum StatModifierKind
{
    Flat = 0,       // 直接加减, 最后无条件叠加的绝对值
    Percent = 1     // 百分比, 只放大基础值
}

[Serializable]
public class Stat
{
    [SerializeField] private float baseValue;
    [SerializeField] private float minValue = 0f;
    [SerializeField] private float maxValue = 100000f;
    [SerializeField] private List<StatModifier> modifiers = new List<StatModifier>();

    private bool needToCalculate = true;
    private float finalValue;

    public float GetValue()
    {
        if (needToCalculate)
        {
            finalValue = GetFinalValue();
            needToCalculate = false;
        }
        return finalValue;
    }
    public void AddModifier(float value, string source, StatModifierKind kind = StatModifierKind.Flat)
    {
        StatModifier modToAdd = new StatModifier(value, source, kind);
        modifiers.Add(modToAdd);
        needToCalculate = true;
    }
    public void RemoveModifier(string source)
    {
        modifiers.RemoveAll(modifier => modifier.sourceBuffName == source);
        needToCalculate = true;
    }

    private float GetFinalValue()
    {
        float flatTotal = 0f;
        float percentTotal = 0f;

        foreach (var modifier in modifiers)
        {
            if (modifier.kind == StatModifierKind.Flat) flatTotal += modifier.value;
            else percentTotal += modifier.value;        // 多个百分比先相加
        }

        float lo = Mathf.Min(minValue, maxValue);
        float hi = Mathf.Max(minValue, maxValue);
        return Mathf.Clamp(baseValue * (1f + percentTotal) + flatTotal, lo, hi);

    }

    public void SetBaseValue(float value)
    {
        baseValue = value;
        needToCalculate = true;
    }

    public void SetMin(float value) { minValue = value; needToCalculate = true; }
    public void SetMax(float value) { maxValue = value; needToCalculate = true; }

    // 上下限一次设完, 供 Stat_Group.Setup 统一声明取值范围
    public void SetRange(float min, float max) { minValue = min; maxValue = max; needToCalculate = true; }

}

[Serializable]
public class StatModifier
{
    public float value;
    public StatModifierKind kind;
    public StatusId Status;
    public string sourceBuffName;

    public StatModifier(float value, string source, StatModifierKind kind = StatModifierKind.Flat)
    {
        this.value = value;
        this.sourceBuffName = source;
        this.kind = kind;
    }
}
