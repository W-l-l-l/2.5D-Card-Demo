using UnityEngine;

/// <summary>地图连线配色.</summary>
public static class MapLineColor
{
    /// <summary>未连通.</summary>
    public static readonly Color Locked = new Color32(0x3A, 0x3A, 0x46, 0xFF);

    /// <summary>可前往.</summary>
    public static readonly Color Open = new Color32(0x8A, 0x8A, 0x9E, 0xFF);

    /// <summary>已走过.</summary>
    public static readonly Color Passed = new Color32(0xFF, 0xD3, 0x7A, 0xFF);
}
