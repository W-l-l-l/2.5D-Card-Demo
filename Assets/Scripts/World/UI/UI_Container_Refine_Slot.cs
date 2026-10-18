using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 精炼盘的槽位容器：在自己的 rect 椭圆上按 slotCount 等角度摆槽位，并用 Gizmo 画出该椭圆。
/// 圆心取自身 rect.center，半轴取 rect 尺寸的一半 —— 容器怎么缩放，整圈跟着缩，不需要另配半径。
/// 槽位只摆位、不转向（rotation 保持 prefab 原样）。
/// </summary>
public class UI_Container_Refine_Slot : MonoBehaviour
{
    [Header("槽位")]
    [Tooltip("槽位格子 prefab；为空时退化成用容器已有的子物体，按 Hierarchy 顺序")]
    [SerializeField] private GameObject slotPrefab;
    [Tooltip("槽位数量；改完右键 Build Slots 重建")]
    [SerializeField] private int slotCount = 6;
    [Tooltip("第一个槽位的角度（度）。0 = 3 点钟方向，90 = 12 点钟方向")]
    [SerializeField] private float startAngleDeg = 0f;
    [Tooltip("Start 时自动按数量摆一次位")]
    [SerializeField] private bool applyOnStart = true;

    [Header("槽位尺寸")]
    [Tooltip("槽位格子的整体缩放。1 = prefab 原样，>1 放大，<1 缩小；写的是 localScale，等比不变形")]
    [SerializeField] private float slotScale = 1f;

    [Header("Gizmo")]
    [Tooltip("椭圆的折线段数，越大越圆滑")]
    [SerializeField] private int segments = 64;
    [SerializeField] private Color ellipseColor = Color.cyan;
    [SerializeField] private Color centerColor = Color.red;
    [Tooltip("圆心球的半径（Gizmo 单位）")]
    [SerializeField] private float centerSphereSize = 2f;
    [Tooltip("每个槽位落点的标记球半径（Gizmo 单位）")]
    [SerializeField] private float slotMarkerSize = 6f;

    [Tooltip("当前槽位引用；prefab 生成的和手摆的都记在这里")]
    [SerializeField] private List<RectTransform> slots = new List<RectTransform>();

    private const string SpawnedNamePrefix = "Slot_";

    private RectTransform rectTf;
    private bool posPending;        // 布局还没量出尺寸时置位，LateUpdate 补摆一次

    public int SlotCount => slots.Count;
    public int Capacity => slotCount;

    private RectTransform RectTf
    {
        get
        {
            if (rectTf == null) rectTf = GetComponent<RectTransform>();
            return rectTf;
        }
    }

    private void Awake()
    {
        if (RectTf == null)
        {
            Debug.LogError("[RefineSlot] 同物体上没有 RectTransform，槽位无法定位");
            return;
        }
        if (slots.Count == 0) BuildSlots();     // 场景里没烘过就按数量生成一次
        ApplySlotScale();
    }

    private void Start()
    {
        if (applyOnStart) ApplySlotPos();
    }

    private void LateUpdate()
    {
        if (!posPending) return;

        if (RectTf == null) return;
        Rect rect = RectTf.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;     // 还没量出来，下一帧再试

        posPending = false;
        ApplySlotPos();
    }

    /// <summary>越界返回 null（与 UI_Container_Bar_Element.GetBar 同构）。</summary>
    public RectTransform GetSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return null;
        return slots[index];
    }

    /// <summary>按 slotCount 重建槽位；slotPrefab 为空时改用已有子物体。</summary>
    [ContextMenu("Build Slots")]
    public void BuildSlots()
    {
        if (RectTf == null)
        {
            Debug.LogError("[RefineSlot] 同物体上没有 RectTransform，槽位无法生成");
            return;
        }
        if (slotCount <= 0)
        {
            Debug.LogWarning("[RefineSlot] slotCount <= 0，不生成槽位");
            return;
        }

        if (slotPrefab == null) CollectChildren();
        else SpawnSlots();

        ApplySlotPos();
    }

    /// <summary>把槽位摆到椭圆等分点上。</summary>
    [ContextMenu("Apply Slot Positions")]
    public void ApplySlotPos()
    {
        if (RectTf == null || slots.Count == 0) return;

        ApplySlotScale();               // 摆位和尺寸总是一起生效

        Rect rect = RectTf.rect;
        float a = rect.width * 0.5f;
        float b = rect.height * 0.5f;

        if (a <= 0f || b <= 0f)
        {
            posPending = true;          // 尺寸还没量出来（Awake 早于布局），交给 LateUpdate 补
            return;
        }
        posPending = false;

        float startRad = startAngleDeg * Mathf.Deg2Rad;
        int count = slots.Count;

        for (int i = 0; i < count; i++)
        {
            RectTransform slot = slots[i];
            if (slot == null) continue;

            float theta = 2f * Mathf.PI * i / count + startRad;

            slot.anchorMin = new Vector2(0.5f, 0.5f);
            slot.anchorMax = new Vector2(0.5f, 0.5f);
            // 锚点归中后，anchoredPosition 的参考点就是父级 rect 的中心（= rect.center），
            // 所以这里直接写相对圆心的偏移，不要再减一次 center，否则整圈会偏一个 rect.center。
            slot.anchoredPosition = new Vector2(Mathf.Cos(theta) * a, Mathf.Sin(theta) * b);
        }
    }

    /// <summary>把 slotScale 写到每个槽位的 localScale 上（绝对值，不叠加，可反复调用）。</summary>
    [ContextMenu("Apply Slot Scale")]
    public void ApplySlotScale()
    {
        if (slots.Count == 0) return;

        float s = slotScale > 0f ? slotScale : 1f;
        Vector3 scale = new Vector3(s, s, 1f);

        for (int i = 0; i < slots.Count; i++)
        {
            RectTransform slot = slots[i];
            if (slot == null) continue;
            slot.localScale = scale;
        }
    }

    /// <summary>运行时改大小；scale &lt;= 0 按 1 处理。</summary>
    public void SetSlotScale(float scale)
    {
        slotScale = scale;
        ApplySlotScale();
    }

    // ------------------------------------------------------------------
    // 生成
    // ------------------------------------------------------------------
    /// <summary>prefab 为空时的退化路径：按 Hierarchy 顺序收子物体，不销毁任何东西。</summary>
    private void CollectChildren()
    {
        slots.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            RectTransform child = transform.GetChild(i) as RectTransform;
            if (child != null) slots.Add(child);
        }

        if (slots.Count == 0)
        {
            Debug.LogError("[RefineSlot] 既没有 slotPrefab，容器下也没有子物体，槽位为空");
        }
    }

    /// <summary>按 slotCount 实例化 prefab；先清掉上一轮自己生成的实例。</summary>
    private void SpawnSlots()
    {
        ClearSpawned();
        slots.Clear();

        for (int i = 0; i < slotCount; i++)
        {
            GameObject go = Instantiate(slotPrefab, transform, false);
            go.name = SpawnedNamePrefix + i;

            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null)
            {
                Debug.LogError("[RefineSlot] slotPrefab 根上没有 RectTransform，跳过该槽位");
                DestroyObject(go);
                continue;
            }

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            slots.Add(rt);
        }
    }

    /// <summary>只销毁本容器按前缀生成的实例，手摆的子物体不动。</summary>
    private void ClearSpawned()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (!child.name.StartsWith(SpawnedNamePrefix)) continue;
            DestroyObject(child.gameObject);
        }
    }

    /// <summary>编辑模式必须 DestroyImmediate，Destroy 在非运行状态下不生效；DestroyImmediate 又不能运行时用。</summary>
    private static void DestroyObject(GameObject go)
    {
        if (go == null) return;
        if (Application.isPlaying) Object.Destroy(go);
        else Object.DestroyImmediate(go);
    }

    // ------------------------------------------------------------------
    // Gizmo
    // ------------------------------------------------------------------
    private void OnDrawGizmosSelected()
    {
        RectTransform rt = RectTf;
        if (rt == null) return;

        Rect rect = rt.rect;
        Vector2 center = rect.center;
        float a = rect.width * 0.5f;
        float b = rect.height * 0.5f;
        if (a <= 0f || b <= 0f) return;

        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = rt.localToWorldMatrix;      // 让 Gizmo 跟着容器的锚点/缩放/旋转走

        int seg = Mathf.Max(8, segments);
        Gizmos.color = ellipseColor;
        Vector3 prev = EllipsePoint(0f, center, a, b, 0f);
        for (int i = 1; i <= seg; i++)
        {
            Vector3 curr = EllipsePoint(2f * Mathf.PI * i / seg, center, a, b, 0f);
            Gizmos.DrawLine(prev, curr);
            prev = curr;
        }

        Gizmos.color = centerColor;
        Gizmos.DrawSphere(center, centerSphereSize);

        // 落点标记：用 slotCount 而不是 slots.Count，没生成时也能调参预判
        int count = slots.Count > 0 ? slots.Count : slotCount;
        if (count > 0)
        {
            float startRad = startAngleDeg * Mathf.Deg2Rad;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = EllipsePoint(2f * Mathf.PI * i / count, center, a, b, startRad);
                Gizmos.DrawWireSphere(p, slotMarkerSize * (slotScale > 0f ? slotScale : 1f));
            }
        }

        Gizmos.matrix = oldMatrix;
    }

    private static Vector3 EllipsePoint(float theta, Vector2 center, float a, float b, float startRad)
    {
        float t = theta + startRad;
        return new Vector3(center.x + Mathf.Cos(t) * a, center.y + Mathf.Sin(t) * b, 0f);
    }
}
