using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 地图连线工具: 单个 Image 拉伸成矩形后绕 Z 轴旋转.
/// 前提: from / to 与 parent 处于同一局部坐标系 (同父级, anchor 与 pivot 一致).
/// </summary>
public static class MapLineUtil
{
    /// <summary>创建一条连线, 返回其 Image.</summary>
    /// <param name="parent">连线容器.</param>
    /// <param name="from">起点局部坐标.</param>
    /// <param name="to">终点局部坐标.</param>
    /// <param name="color">线条颜色.</param>
    /// <param name="thickness">线宽 (默认 5).</param>
    /// <param name="sprite">线贴图, 留空用纯色矩形.</param>
    public static Image Draw(RectTransform parent, Vector2 from, Vector2 to, Color color,
                             float thickness = 5f, Sprite sprite = null)
    {
        if (parent == null)
        {
            Debug.LogError("[MapLineUtil] parent 为空");
            return null;
        }

        var go = new GameObject("Line", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;

        // 顺序固定: pivot -> anchor -> position -> size -> rotation
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = (from + to) * 0.5f;
        rt.sizeDelta = new Vector2(Vector2.Distance(from, to), thickness);
        rt.localScale = Vector3.one;
        rt.localEulerAngles = new Vector3(0f, 0f,
            Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);

        return img;
    }

    /// <summary>清空 parent 下的全部连线.</summary>
    public static void Clear(RectTransform parent)
    {
        if (parent == null) return;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i).gameObject;
            if (Application.isPlaying) Object.Destroy(child);
            else Object.DestroyImmediate(child);
        }
    }
}
