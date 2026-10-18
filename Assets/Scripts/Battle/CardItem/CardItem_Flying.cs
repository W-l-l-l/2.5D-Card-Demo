using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 一次性飞行卡：从生成点沿随机弧线飞到目标点，途中卡面与路径正切，到位即销毁。
/// 只被「新增一张卡」时调用，不参与任何列表/牌库逻辑，也不响应鼠标、不弹 tooltip。
///
/// 继承 CardItem 的原因：prefab 根上只有本组件 + CardItem_Tween + CardItem_View，
/// 而 CardItem_View.Awake 用 GetComponent&lt;CardItem&gt;() 取引用（RefreshAllView_SO 会读 cardItem.index），
/// 不继承会直接 NullReferenceException。与 CardItem_Bag / CardItem_Hand 同构。
///
/// 拖尾用「UI 残影」而不是 TrailRenderer：主 UI 是 Screen Space - Overlay，
/// TrailRenderer 由相机渲染、会被 Canvas 整个盖住；残影是 Image，天然在最上层。
/// 残影挂在飞行层（不是卡下面），否则会跟着卡的切线旋转一起转。
/// </summary>
public class CardItem_Flying : CardItem
{
    [Header("飞行")]
    [Tooltip("整段时长（秒）。&gt; 0 用它；&lt;= 0 时按 distance / speed 估算")]
    [SerializeField] private float duration = 0.45f;
    [Tooltip("duration &lt;= 0 时按此速度（像素/秒）算时长")]
    [SerializeField] private float speed = 900f;

    [Header("弧度")]
    [Tooltip("弧高 = 起终点距离 x arcRatio")]
    [SerializeField] private float arcRatio = 0.25f;
    [Tooltip("arcRatio 的随机浮动（每次 +-该值）")]
    [SerializeField] private float arcRandom = 0.12f;
    [Tooltip("是否随机向左/右弯")]
    [SerializeField] private bool randomArcSide = true;

    [Header("朝向")]
    [Tooltip("飞行中卡面与路径切线对齐")]
    [SerializeField] private bool rotateToTangent = true;
    [Tooltip("切线角附加偏移（度）。卡面「上」为正向 =&gt; -90")]
    [SerializeField] private float tangentAngleOffset = -90f;

    [Header("UI 残影")]
    [SerializeField] private bool useUiTrail = true;
    [Tooltip("残影张数；0 = 不生成")]
    [SerializeField] private int trailCount = 6;
    [Tooltip("相邻两张残影的采样间隔（秒）")]
    [SerializeField] private float trailInterval = 0.035f;
    [Tooltip("紧贴卡身那张残影的透明度，往后线性递减到 0")]
    [SerializeField] private float trailStartAlpha = 0.32f;
    [Tooltip("最远那张残影的相对缩放")]
    [SerializeField] private float trailEndScale = 0.6f;

    [Header("尺寸")]
    [Tooltip("额外缩放倍数，乘在 prefab 根的 Scale 之上；残影会跟着一起缩")]
    [SerializeField] private float sizeScale = 1f;

    [Header("收尾")]
    [Tooltip("到位后延迟销毁（秒）")]
    [SerializeField] private float destroyDelay = 0f;

    private const string FlyLayerName = "Layer_FlyingCard";

    private CanvasGroup canvasGroup;
    private Coroutine flyCo;

    private struct TrailSample
    {
        public Vector3 pos;
        public Quaternion rot;
    }

    private readonly List<TrailSample> history = new List<TrailSample>();
    private readonly List<Image> trailImages = new List<Image>();
    private float sampleTimer;
    private Vector3 baseScale = Vector3.one;            // prefab 上的原始缩放，Play 时乘 sizeScale
    private float trailScale = 1f;                      // 卡相对飞行层的缩放，残影照此缩

    protected override void Awake()
    {
        base.Awake();                                   // 取 rect / tween / view
        baseScale = rect.localScale;                    // 记住 prefab 原始缩放
    }

    // ---------------------------------------------------------------- 初始化

    /// <summary>按卡 SO 刷卡面。飞行卡不显示序号、不弹 tooltip。</summary>
    public void Init(CardItemSO so)
    {
        if (so == null)
        {
            Debug.LogError("[FlyingCard] CardItemSO 为空，飞行卡不初始化");
            return;
        }

        cardRuntime = null;
        cardItemSO = so;

        if (view == null) return;

        view.BindCard(so);                                                     // 图/名/描述/费用一次刷完
        if (view.CardIndexText != null) view.CardIndexText.text = string.Empty; // 飞行卡不显示序号
        view.SetDisable(false);
    }

    public void Init(CardRuntime runtime) => Init(runtime != null ? runtime.cardItemSO : null);

    // ---------------------------------------------------------------- 静态入口

    /// <summary>世界坐标入口。parent 传飞行层（Layer_FlyingCard），null 时按名字自动找。</summary>
    public static CardItem_Flying Play(CardItem_Flying prefab, CardItemSO so,
                                       Vector3 fromWorld, Vector3 toWorld,
                                       Transform parent = null, float durationOverride = -1f)
    {
        if (prefab == null || so == null)
        {
            Debug.LogError("[FlyingCard] prefab 或 CardItemSO 为空，飞行卡未创建");
            return null;
        }

        Transform root = parent != null ? parent : FindFlightLayer();
        if (root == null) return null;

        CardItem_Flying card = Instantiate(prefab, root, false);
        card.Init(so);
        card.Play(fromWorld, toWorld, durationOverride);
        return card;
    }

    /// <summary>RectTransform 入口：取两个节点的 pivot 世界坐标（列表格子最常用）。</summary>
    public static CardItem_Flying Play(CardItem_Flying prefab, CardItemSO so,
                                       RectTransform from, RectTransform to,
                                       float durationOverride = -1f)
    {
        if (from == null || to == null)
        {
            Debug.LogError("[FlyingCard] 起点/终点为空，飞行卡未创建");
            return null;
        }

        return Play(prefab, so, from.position, to.position, null, durationOverride);
    }

    // ---------------------------------------------------------------- 播放

    public void Play(Vector3 fromWorld, Vector3 toWorld, float durationOverride = -1f)
    {
        if (flyCo != null) StopCoroutine(flyCo);

        rect.position = fromWorld;
        rect.rotation = Quaternion.identity;

        // prefab 上那个 TrailRenderer 在 Overlay 下看不见，直接关掉省一次网格生成
        TrailRenderer legacyTrail = GetComponentInChildren<TrailRenderer>(true);
        if (legacyTrail != null) legacyTrail.enabled = false;

        // 不吃鼠标：CanvasGroup 挡射线 + 本类不实现任何 IPointerXxx 接口
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();   // prefab 没挂时补一个，别让卡面吞点击
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        ApplySizeScale();                               // 必须先于 BuildTrail：残影要读缩放
        BuildTrail();

        float dur = durationOverride > 0f ? durationOverride : duration;
        if (dur <= 0f) dur = speed > 0f ? Vector3.Distance(fromWorld, toWorld) / speed : 0.35f;

        flyCo = StartCoroutine(FlyCo(fromWorld, toWorld, Mathf.Max(dur, 0.01f)));
    }

    /// <summary>把 sizeScale 乘到 prefab 原始缩放上，不叠加（可反复调用）。</summary>
    private void ApplySizeScale()
    {
        float k = sizeScale > 0f ? sizeScale : 1f;
        rect.localScale = baseScale * k;
    }

    private IEnumerator FlyCo(Vector3 from, Vector3 to, float dur)
    {
        Vector3 delta = to - from;
        float dist = delta.magnitude;

        // 中点沿垂直方向偏移 => 二次贝塞尔就是一段弧
        Vector3 normal = dist > 0.001f ? new Vector3(-delta.y, delta.x, 0f) / dist : Vector3.up;

        float ratio = arcRatio + (arcRandom > 0f ? Random.Range(-arcRandom, arcRandom) : 0f);
        if (randomArcSide && Random.value < 0.5f) ratio = -ratio;

        Vector3 control = (from + to) * 0.5f + normal * (dist * ratio);

        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / dur);
            float e = u * u * (3f - 2f * u);            // smoothstep：两端慢中间快

            rect.position = Bezier(from, control, to, e);
            if (rotateToTangent) ApplyTangent(from, control, to, e);

            TickTrail();
            yield return null;
        }

        rect.position = to;
        flyCo = null;

        if (destroyDelay > 0f) yield return new WaitForSecondsRealtime(destroyDelay);
        Destroy(gameObject);
    }

    private static Vector3 Bezier(Vector3 a, Vector3 c, Vector3 b, float u)
    {
        float v = 1f - u;
        return v * v * a + 2f * v * u * c + u * u * b;
    }

    /// <summary>用曲线导数取切线，比「朝向下一个采样点」稳（后者在 u 趋近 1 时会抖）。</summary>
    private void ApplyTangent(Vector3 a, Vector3 c, Vector3 b, float u)
    {
        Vector3 tangent = 2f * (1f - u) * (c - a) + 2f * u * (b - c);
        if (tangent.sqrMagnitude < 1e-6f) return;

        float angle = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg + tangentAngleOffset;
        rect.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ---------------------------------------------------------------- UI 残影

    private void BuildTrail()
    {
        ClearTrail();

        if (!useUiTrail || trailCount <= 0) return;
        if (view == null || view.CardArtImage == null || view.CardArtImage.sprite == null)
        {
            Debug.LogWarning("[FlyingCard] 卡面图缺失，残影不生成");
            return;
        }

        Transform layer = transform.parent;                 // 飞行层：残影不随卡的旋转一起转
        Vector2 size = rect.rect.size;
        trailScale = ScaleRelativeTo(layer);                 // 卡缩了残影也得缩，否则残影比卡大一圈

        for (int i = 0; i < trailCount; i++)
        {
            GameObject go = new GameObject("Trail_" + i, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(layer, false);

            Image img = go.GetComponent<Image>();
            img.sprite = view.CardArtImage.sprite;
            img.raycastTarget = false;                      // 双保险：不吃射线
            img.color = new Color(1f, 1f, 1f, 0f);

            RectTransform rt = img.rectTransform;
            rt.sizeDelta = size;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.gameObject.SetActive(false);

            trailImages.Add(img);
        }

        transform.SetAsLastSibling();                        // 卡永远压在自己的残影之上
    }

    private void TickTrail()
    {
        if (trailImages.Count == 0) return;

        sampleTimer += Time.unscaledDeltaTime;
        if (sampleTimer >= trailInterval)
        {
            sampleTimer -= trailInterval;
            history.Insert(0, new TrailSample { pos = rect.position, rot = rect.rotation });
            if (history.Count > trailImages.Count) history.RemoveAt(history.Count - 1);
        }

        for (int i = 0; i < trailImages.Count; i++)
        {
            Image img = trailImages[i];
            if (i >= history.Count)
            {
                if (img.gameObject.activeSelf) img.gameObject.SetActive(false);
                continue;
            }

            float k = 1f - (float)i / trailImages.Count;    // 1（贴身）-> 0（最远）

            if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
            img.rectTransform.position = history[i].pos;
            img.rectTransform.rotation = history[i].rot;
            img.rectTransform.localScale = Vector3.one * (trailScale * Mathf.Lerp(trailEndScale, 1f, k));
            img.color = new Color(1f, 1f, 1f, trailStartAlpha * k);
        }
    }

    private void ClearTrail()
    {
        for (int i = 0; i < trailImages.Count; i++)
        {
            if (trailImages[i] != null) Destroy(trailImages[i].gameObject);
        }
        trailImages.Clear();
        history.Clear();
        sampleTimer = 0f;
    }

    private void OnDestroy() => ClearTrail();

    // ---------------------------------------------------------------- 工具

    /// <summary>卡的缩放相对飞行层的倍数（层 scale 一般为 1，换算防以后给容器加缩放）。</summary>
    private float ScaleRelativeTo(Transform layer)
    {
        float self = rect.lossyScale.x;
        float parent = layer != null ? layer.lossyScale.x : 1f;
        return Mathf.Approximately(parent, 0f) ? self : self / parent;
    }

    private static Transform FindFlightLayer()
    {
        GameObject go = GameObject.Find(FlyLayerName);       // 只找激活物体
        if (go != null) return go.transform;

        Debug.LogError("[FlyingCard] 场景里找不到 " + FlyLayerName + "，飞行卡未创建");
        return null;
    }
}
