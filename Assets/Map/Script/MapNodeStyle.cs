using UnityEngine;

/// <summary>节点类型的外观: 字符, 名称与基准色.</summary>
public static class MapNodeStyle
{
    /// <summary>true 显示中文字符, false 退回 ASCII 单字母.</summary>
    public const bool UseChinese = true;

    /// <summary>取节点类型在界面上的字符.</summary>
    public static string LabelOf(MapNodeType type)
    {
        switch (type)
        {
            case MapNodeType.Elite: return UseChinese ? "精" : "E";
            case MapNodeType.Rest: return UseChinese ? "憩" : "R";
            case MapNodeType.Merchant: return UseChinese ? "商" : "$";
            case MapNodeType.Treasure: return UseChinese ? "宝" : "T";
            case MapNodeType.Event: return "?";
            case MapNodeType.Boss: return UseChinese ? "王" : "B";
            case MapNodeType.Start: return UseChinese ? "入" : "S";
            case MapNodeType.End: return UseChinese ? "终" : "X";
            default: return UseChinese ? "战" : "M";
        }
    }

    /// <summary>取节点类型的中文名, 用于日志与提示.</summary>
    public static string NameOf(MapNodeType type)
    {
        switch (type)
        {
            case MapNodeType.Elite: return "精英";
            case MapNodeType.Rest: return "休息";
            case MapNodeType.Merchant: return "商店";
            case MapNodeType.Treasure: return "宝箱";
            case MapNodeType.Event: return "事件";
            case MapNodeType.Boss: return "BOSS";
            case MapNodeType.Start: return "起点";
            case MapNodeType.End: return "终点";
            default: return "战斗";
        }
    }

    /// <summary>取节点类型的基准色, 不叠加任何状态明度.</summary>
    public static Color BaseColorOf(MapNodeType type)
    {
        switch (type)
        {
            case MapNodeType.Elite: return new Color32(0xE8, 0x89, 0x4A, 0xFF);
            case MapNodeType.Rest: return new Color32(0x5F, 0xA8, 0x6B, 0xFF);
            case MapNodeType.Merchant: return new Color32(0xD9, 0xB4, 0x5A, 0xFF);
            case MapNodeType.Treasure: return new Color32(0x8E, 0x7B, 0xE0, 0xFF);
            case MapNodeType.Event: return new Color32(0x4E, 0x9B, 0xC8, 0xFF);
            case MapNodeType.Boss: return new Color32(0x8C, 0x2F, 0x39, 0xFF);
            case MapNodeType.Start: return new Color32(0x6B, 0x7A, 0x8F, 0xFF);
            case MapNodeType.End: return new Color32(0x3F, 0xBF, 0xA0, 0xFF);
            default: return new Color32(0xC8, 0x54, 0x4E, 0xFF);
        }
    }
}
