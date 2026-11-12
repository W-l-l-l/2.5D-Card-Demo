using UnityEngine;

/// <summary>节点配色: 类型决定色相, 状态决定明度.</summary>
public static class MapNodeColor
{
    /// <summary>未解锁时的灰底基色.</summary>
    private static readonly Color LockedBase = new Color32(0x2A, 0x2F, 0x3A, 0xFF);

    /// <summary>按类型色相与状态明度算节点底色.</summary>
    public static Color Resolve(MapNodeType type, MapNodeState state)
    {
        return Resolve(MapNodeStyle.BaseColorOf(type), state);
    }

    /// <summary>按给定基准色算节点底色, 供模板自定义外观.</summary>
    public static Color Resolve(Color baseColor, MapNodeState state)
    {
        switch (state)
        {
            case MapNodeState.Available: return Color.Lerp(baseColor, Color.white, 0.18f);
            case MapNodeState.Visited: return Fade(baseColor, 0.55f);
            case MapNodeState.Current: return baseColor;
            default: return Color.Lerp(LockedBase, baseColor, 0.35f);
        }
    }

    /// <summary>等比压暗, alpha 保持不透明.</summary>
    private static Color Fade(Color color, float k)
    {
        return new Color(color.r * k, color.g * k, color.b * k, 1f);
    }
}
