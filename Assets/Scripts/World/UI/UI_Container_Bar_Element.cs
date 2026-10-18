using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UI_Container_Bar_Element : MonoBehaviour
{
    [Header("Bar表现设置")]
    

    [Header("UI椭圆设置")]
    public RectTransform rectTf;
    public int segments = 40;
    public Color ellipseColor = Color.cyan;
    public Color centerColor = Color.red;
    public float centerSphereSize = 2f;

    [Header("Bar点位角度（仅点位旋转，椭圆轮廓不动）")]
    public float barStartAngleDeg = 0f;

    [SerializeField] private List<UI_Bar_Element> Bar_Elements = new List<UI_Bar_Element>();

    [Header("移动协程参数")]
    private float targetAngle;
    [SerializeField] private float moveSpeed = 180f; // 度/秒
    private IEnumerator barMoveCo;

    [Header("Bar 上下浮动（波浪）")]
    [Tooltip("启动时自动开始浮动；关闭则与添加本功能前完全一致。")]
    [SerializeField] private bool bobOnStart = false;
    [Tooltip("每根 bar 的振幅（像素）。")]
    [SerializeField] private float bobAmplitude = 4f;
    [Tooltip("每秒完整周期数；波浪绕环一圈耗时 = 1 / 该值。")]
    [SerializeField] private float bobFrequency = 1.2f;
    [Tooltip("相位铺开范围：0 = 整体同步，1 = 绕环一周的相位差。")]
    [SerializeField] private float bobPhaseSpread = 1f;

    [Header("Bar 颜色与文字")]
    [Tooltip("底条相对顶条颜色的暗度倍率；1 = 同色。")]
    [Range(0f, 1f)]
    [SerializeField] private float bottomBarDimFactor = 0.6f;
    [Tooltip("每根 bar 的文字，按 Bar_Elements 顺序；长度不足时取模循环，留空则不改。")]
    [SerializeField] private string[] barTexts;
    [Tooltip("每根 bar 的颜色，按 Bar_Elements 顺序；长度不足时取模循环。")]
    [SerializeField] private Color[] barColors;
    [Tooltip("Start 时自动套用上面的配置。")]
    [SerializeField] private bool applyOnStart = true;

    private void Start()
    {
        if (bobOnStart) StartBobAll();
        ApplyConfiguredBarStyle();
    }

    void OnDrawGizmosSelected()
    {
        if (rectTf == null) return;
        Rect rect = rectTf.rect;
        Vector2 rectCenter = rect.center;
        float semiMajor = rect.width / 2f;
        float semiMinor = rect.height / 2f;
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = rectTf.localToWorldMatrix;
        Gizmos.color = ellipseColor;
        Vector3 prev = GetEllipseLocalPoint(0, rectCenter, semiMajor, semiMinor, 0);
        for (int i = 1; i <= segments; i++)
        {
            float theta = 2 * Mathf.PI * i / segments;
            Vector3 curr = GetEllipseLocalPoint(theta, rectCenter, semiMajor, semiMinor, 0);
            Gizmos.DrawLine(prev, curr);
            prev = curr;
        }
        Gizmos.color = centerColor;
        Gizmos.DrawSphere(rectCenter, centerSphereSize);
        Gizmos.matrix = oldMatrix;
    }

    private Vector3 GetEllipseLocalPoint(float theta, Vector2 center, float a, float b, float startRad)
    {
        float totalRad = theta + startRad;
        float x = center.x + Mathf.Cos(totalRad) * a;
        float y = center.y + Mathf.Sin(totalRad) * b;
        return new Vector3(x, y, 0);
    }

    public void ApplyBarsPos()
    {
        if (rectTf == null || Bar_Elements.Count == 0)
            return;
        Rect rect = rectTf.rect;
        Vector2 rectCenter = rect.center;
        float semiMajor = rect.width / 2f;
        float semiMinor = rect.height / 2f;
        float barStartRad = barStartAngleDeg * Mathf.Deg2Rad;
        int count = Bar_Elements.Count;
        for (int i = 0; i < count; i++)
        {
            UI_Bar_Element bar = Bar_Elements[i];
            if (bar == null) continue;
            float theta = 2f * Mathf.PI * i / count;
            Vector3 localPt = GetEllipseLocalPoint(theta, rectCenter, semiMajor, semiMinor, barStartRad);
            bar.SetBasePosition(new Vector2(localPt.x, localPt.y));
        }
    }

    [ContextMenu("Start Bob")]
    public void StartBobAll()
    {
        int count = Bar_Elements.Count;
        for (int i = 0; i < count; i++)
        {
            UI_Bar_Element bar = Bar_Elements[i];
            if (bar == null) continue;
            bar.StartBob(bobAmplitude, bobFrequency, (float)i / count * bobPhaseSpread);
        }
    }

    [ContextMenu("Stop Bob")]
    public void StopBobAll()
    {
        for (int i = 0; i < Bar_Elements.Count; i++)
        {
            if (Bar_Elements[i] != null) Bar_Elements[i].StopBob();
        }
    }

    public int BarCount => Bar_Elements.Count;

    /// <summary>按序号取 bar；越界返回 null。</summary>
    public UI_Bar_Element GetBar(int index)
    {
        if (index < 0 || index >= Bar_Elements.Count) return null;
        return Bar_Elements[index];
    }

    /// <summary>一次设好某根 bar 的文字与颜色。</summary>
    public void SetBar(int index, string text, Color color)
    {
        UI_Bar_Element bar = GetBar(index);
        if (bar == null) return;
        if (!string.IsNullOrEmpty(text)) bar.SetElementName(text);
        bar.SetElementColor(color);
    }

    /// <summary>只改某根 bar 的文字。</summary>
    public void SetBarText(int index, string text)
    {
        UI_Bar_Element bar = GetBar(index);
        if (bar != null) bar.SetElementName(text);
    }

    /// <summary>只改某根 bar 的颜色。</summary>
    public void SetBarColor(int index, Color color)
    {
        UI_Bar_Element bar = GetBar(index);
        if (bar != null) bar.SetElementColor(color);
    }

    /// <summary>所有 bar 用同一段文字。</summary>
    public void SetBarTextAll(string text)
    {
        for (int i = 0; i < Bar_Elements.Count; i++)
        {
            if (Bar_Elements[i] != null) Bar_Elements[i].SetElementName(text);
        }
    }

    /// <summary>所有 bar 用同一个颜色。</summary>
    public void SetBarColorAll(Color color)
    {
        for (int i = 0; i < Bar_Elements.Count; i++)
        {
            if (Bar_Elements[i] != null) Bar_Elements[i].SetElementColor(color);
        }
    }

    /// <summary>按 Inspector 数组套用文字与颜色；数组为空则只下发暗度倍率。</summary>
    [ContextMenu("Apply Bar Colors And Texts")]
    public void ApplyConfiguredBarStyle()
    {
        for (int i = 0; i < Bar_Elements.Count; i++)
        {
            UI_Bar_Element bar = Bar_Elements[i];
            if (bar == null) continue;

            bar.BottomBarDimFactor = bottomBarDimFactor;

            if (barTexts != null && barTexts.Length > 0)
            {
                string text = barTexts[i % barTexts.Length];
                if (!string.IsNullOrEmpty(text)) bar.SetElementName(text);
            }
            if (barColors != null && barColors.Length > 0)
            {
                bar.SetElementColor(barColors[i % barColors.Length]);
            }
        }
    }
    [ContextMenu("left")]
    public void RotateLeft()
    {
        SetTargetAngle(-72);
    }
    [ContextMenu("right")]
    public void RotateRight()
    {
        SetTargetAngle(72);
    }

    private void SetTargetAngle(float deltaAngle)
    {
        if (barMoveCo != null) StopCoroutine(barMoveCo);
        targetAngle = barStartAngleDeg + deltaAngle;
        barMoveCo = MoveToTargetAngle();
        StartCoroutine(barMoveCo);
    }

    private IEnumerator MoveToTargetAngle()
    {
        while (!Mathf.Approximately(barStartAngleDeg, targetAngle))
        {
            // 向目标角度插值
            barStartAngleDeg = Mathf.MoveTowards(barStartAngleDeg, targetAngle, moveSpeed * Time.deltaTime);
            ApplyBarsPos();
            yield return null;
        }
        // 对齐最终值，消除浮点误差
        barStartAngleDeg = targetAngle;
        ApplyBarsPos();
        barMoveCo = null;
    }

    [ContextMenu("Apply Bar Positions")]
    private void EditorApplyBars()
    {
        ApplyBarsPos();
    }
}
