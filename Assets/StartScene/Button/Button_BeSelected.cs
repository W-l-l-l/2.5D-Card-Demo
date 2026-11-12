using UnityEngine;
using UnityEngine.UI;

public class Button_BeSelected : MonoBehaviour
{
    private RectTweenBase tween;

    private RectTransform rect;

    private void Awake()
    {
        tween = GetComponent<RectTweenBase>();
        rect = GetComponent<RectTransform>();
    }

    /// <summary>从按钮中心向左右弹开，worldCenter 为按钮中心的世界坐标，offset 单位为 UI 像素。</summary>
    public void Animation_Move(Vector3 worldCenter, float offset)
    {
        if (tween == null)
        {
            Debug.LogError("[Button_BeSelected] 缺少 RectTweenBase 组件：" + name, this);
            return;
        }
        RectTransform target = tween.rect;
        RectTransform parent = target.parent as RectTransform;
        if (parent == null)
        {
            Debug.LogError("[Button_BeSelected] 高亮条没有 RectTransform 父级：" + name, this);
            return;
        }

        // 世界中心转父级局部坐标（原点在父级 pivot），跨 Canvas 模式都成立
        Vector2 local = parent.InverseTransformPoint(worldCenter);

        // 局部坐标转 anchoredPosition：anchor 未必在父级中心（高亮条是左上角）
        Rect pr = parent.rect;
        Vector2 anchorRef = pr.min + Vector2.Scale(pr.size, target.anchorMin);
        Vector2 anchored = local - anchorRef;

        tween.StopWorldMove();          // 清掉可能残留的世界坐标协程，否则弹性调用会被互斥判断挡掉
        target.anchoredPosition = anchored;
        tween.SetTargetPositionElastic(anchored + new Vector2(offset, 0f));
    }

    /// <summary>oAlpha 当前透明度，tAlpha 目标透明度。</summary>
    public void Animation_Alpha(float oAlpha, float tAlpha)
    {
        if (tween == null || tween.canvasGroup == null)
        {
            Debug.LogError("[Button_BeSelected] 缺少 RectTweenBase 或 CanvasGroup：" + name, this);
            return;
        }
        tween.canvasGroup.alpha = oAlpha;
        tween.SetTargetAlpha(tAlpha);
    }

    /// <summary>直接设置当前透明度，不走动画。初始隐藏用。</summary>
    public void SetAlphaImmediate(float alpha)
    {
        if (tween == null || tween.canvasGroup == null) return;
        tween.canvasGroup.alpha = Mathf.Clamp01(alpha);
    }

    /// <summary>淡出到 0。</summary>
    public void Animation_Hide()
    {
        if (tween == null || tween.canvasGroup == null) return;
        tween.SetTargetAlpha(0f);
    }
}
