using UnityEngine;

[ExecuteInEditMode]
public class PixelCloudGenerator : MonoBehaviour
{
    [Header("贴图尺寸（建议是pixelSize整数倍）")]
    public int texW = 128;
    public int texH = 64;

    [Header("像素格子大小，越大方块越大")]
    public int pixelSize = 1;

    [Header("云朵基础形状")]
    public Vector2 cloudCenter = new Vector2(0.5f, 0.5f);
    public Vector2 cloudRadius = new Vector2(0.35f, 0.32f);

    [Header("阴影设置")]
    public bool enableShadow = true;
    public float shadowEdge = 0.12f;
    public float waveFreq = 8f;
    public float waveAmp = 0.04f;
    public float waveOffset = 0f;
    public float waveSpeed = 0.8f;
    public float shadowNoiseScale = 10f;
    public float shadowNoiseAmp = 0.025f;

    [Header("小椭圆A（亮斑）")]
    public bool enableSmallEllipseA = true;
    public Vector2 smallEllipseACenter = new Vector2(0.40f, 0.55f);
    public Vector2 smallEllipseARadius = new Vector2(0.10f, 0.08f);
    [Header("A 位移动画")]
    public bool animA = true;
    public Vector2 animASpeed = new Vector2(0.3f, 0.2f);
    public Vector2 animAAmp = new Vector2(0.06f, 0.04f);
    public float animAPhase = 0f;

    [Header("小椭圆B")]
    public bool enableSmallEllipseB = true;
    public Vector2 smallEllipseBCenter = new Vector2(0.62f, 0.48f);
    public Vector2 smallEllipseBRadius = new Vector2(0.08f, 0.06f);
    [Header("B 位移动画")]
    public bool animB = true;
    public Vector2 animBSpeed = new Vector2(-0.25f, 0.18f);
    public Vector2 animBAmp = new Vector2(0.05f, 0.035f);
    public float animBPhase = 1.5f;

    [Header("Voronoi噪声（乌云毛边）")]
    public float noiseScale = 6f;
    public float noiseStrength = 0.0f;
    public float noiseTimeSpeed = 0f;

    [Header("调色")]
    public Color mainColor = new Color(0.25f, 0.25f, 0.28f);
    public Color lightColor = new Color(0.55f, 0.55f, 0.6f);
    public Color shadowColor = new Color(0.12f, 0.12f, 0.15f);
    public Color transparent = Color.clear;

    [Header("Gizmo设置")]
    public bool showGizmo = true;
    public bool drawCloudOutline = true;
    public Color gizmoCloudColor = Color.gray;
    public Color gizmoColorA = Color.yellow;
    public Color gizmoColorB = Color.cyan;
    public int gizmoSegment = 32;

    private Texture2D cloudTex;
    private SpriteRenderer sr;

    void OnEnable()
    {
        sr = GetComponent<SpriteRenderer>();
        GenerateCloudTexture();
    }

    void OnValidate()
    {
        pixelSize = Mathf.Max(1, pixelSize);
        noiseStrength = Mathf.Max(0, noiseStrength);
        shadowNoiseAmp = Mathf.Max(0, shadowNoiseAmp);
        GenerateCloudTexture();
    }

    void Update()
    {
        // 播放模式持续刷新动画
        if (Application.isPlaying)
        {
            GenerateCloudTexture();
        }
    }

    [ContextMenu("重新生成")]
    void GenerateCloudTexture()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            Debug.LogError("物体缺少 SpriteRenderer！");
            return;
        }

        cloudTex = new Texture2D(texW, texH, TextureFormat.RGBA32, false);
        cloudTex.filterMode = FilterMode.Point;
        cloudTex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[texW * texH];

        float time = Application.isPlaying ? Time.time : 0;
        float waveTime = Application.isPlaying ? Time.time : 0f;

        // ========== 计算A、B动画偏移（全局一次计算，Gizmo和渲染共用同一套偏移） ==========
        Vector2 offsetA = Vector2.zero;
        if (animA)
        {
            offsetA.x = Mathf.Sin(time * animASpeed.x + animAPhase) * animAAmp.x;
            offsetA.y = Mathf.Sin(time * animASpeed.y + animAPhase) * animAAmp.y;
        }
        Vector2 actualACenter = smallEllipseACenter + offsetA;

        Vector2 offsetB = Vector2.zero;
        if (animB)
        {
            offsetB.x = Mathf.Sin(time * animBSpeed.x + animBPhase) * animBAmp.x;
            offsetB.y = Mathf.Sin(time * animBSpeed.y + animBPhase) * animBAmp.y;
        }
        Vector2 actualBCenter = smallEllipseBCenter + offsetB;
        // =================================================================================

        for (int py = 0; py < texH; py++)
        {
            for (int px = 0; px < texW; px++)
            {
                float u = (px + 0.5f) / texW;
                float v = (py + 0.5f) / texH;

                float blockU = (Mathf.Floor(u * texW / pixelSize) + 0.5f) * pixelSize / texW;
                float blockV = (Mathf.Floor(v * texH / pixelSize) + 0.5f) * pixelSize / texH;
                Vector2 blockUV = new Vector2(blockU, blockV);

                Vector2 noiseUV = blockUV * noiseScale;
                Vector2 voro = Voronoi(noiseUV, time * noiseTimeSpeed);
                Vector2 distortedUV = blockUV + voro * noiseStrength;

                Vector2 delta = distortedUV - cloudCenter;
                float dx = delta.x / cloudRadius.x;
                float dy = delta.y / cloudRadius.y;
                float distSq = dx * dx + dy * dy;
                bool inCloud = distSq <= 1f;

                bool inSmallA = false;
                bool inSmallB = false;

                if (enableSmallEllipseA)
                {
                    Vector2 dA = distortedUV - actualACenter;
                    float dxA = dA.x / smallEllipseARadius.x;
                    float dyA = dA.y / smallEllipseARadius.y;
                    inSmallA = (dxA * dxA + dyA * dyA) <= 1f;
                }

                if (enableSmallEllipseB)
                {
                    Vector2 dB = distortedUV - actualBCenter;
                    float dxB = dB.x / smallEllipseBRadius.x;
                    float dyB = dB.y / smallEllipseBCenter.y;
                    inSmallB = (dxB * dxB + dyB * dyB) <= 1f;
                }

                Vector2 shadowNoiseUV = blockUV * shadowNoiseScale;
                Vector2 shadowVoro = Voronoi(shadowNoiseUV, time);
                float shadowNoise = shadowVoro.x;

                float sinWave = Mathf.Sin(distortedUV.x * waveFreq + waveOffset + waveTime * waveSpeed) * waveAmp;
                float shadowThreshold = -shadowEdge + sinWave + shadowNoise * shadowNoiseAmp;
                bool isShadow = (dy * cloudRadius.y) <= shadowThreshold;

                Color c = transparent;

                if (inCloud)
                {
                    if (inSmallA && !inSmallB)
                    {
                        c = lightColor;
                    }
                    else if (enableShadow && isShadow)
                    {
                        c = shadowColor;
                    }
                    else
                    {
                        c = mainColor;
                    }
                }

                pixels[py * texW + px] = c;
            }
        }

        cloudTex.SetPixels(pixels);
        cloudTex.Apply();
        sr.sprite = Sprite.Create(cloudTex, new Rect(0, 0, texW, texH), new Vector2(0.5f, 0.5f), pixelsPerUnit: 1);
    }

    void OnDrawGizmos()
    {
        if (!showGizmo) return;
        float time = Application.isPlaying ? Time.time : 0;

        if (drawCloudOutline)
        {
            DrawEllipseGizmo(cloudCenter, cloudRadius, gizmoCloudColor);
        }
        if (enableSmallEllipseA)
        {
            Vector2 offsetA = animA ? new Vector2(
                Mathf.Sin(time * animASpeed.x + animAPhase) * animAAmp.x,
                Mathf.Sin(time * animASpeed.y + animAPhase) * animAAmp.y
            ) : Vector2.zero;
            DrawEllipseGizmo(smallEllipseACenter + offsetA, smallEllipseARadius, gizmoColorA);
        }
        if (enableSmallEllipseB)
        {
            Vector2 offsetB = animB ? new Vector2(
                Mathf.Sin(time * animBSpeed.x + animBPhase) * animBAmp.x,
                Mathf.Sin(time * animBSpeed.y + animBPhase) * animBAmp.y
            ) : Vector2.zero;
            DrawEllipseGizmo(smallEllipseBCenter + offsetB, smallEllipseBRadius, gizmoColorB);
        }
    }

    void DrawEllipseGizmo(Vector2 uvC, Vector2 uvR, Color col)
    {
        Gizmos.color = col;
        float localX = (uvC.x - 0.5f) * texW;
        float localY = (uvC.y - 0.5f) * texH;

        float radiusX = uvR.x * texW;
        float radiusY = uvR.y * texH;

        Vector3 worldCenter = transform.TransformPoint(new Vector3(localX, localY, 0));
        Vector3 right = transform.TransformVector(new Vector3(radiusX, 0, 0));
        Vector3 up = transform.TransformVector(new Vector3(0, radiusY, 0));

        Vector3 prev = worldCenter + right;
        for (int i = 1; i <= gizmoSegment; i++)
        {
            float rad = Mathf.PI * 2f * i / gizmoSegment;
            Vector3 curr = worldCenter + Mathf.Cos(rad) * right + Mathf.Sin(rad) * up;
            Gizmos.DrawLine(prev, curr);
            prev = curr;
        }
    }

    Vector2 Voronoi(Vector2 uv, float t)
    {
        Vector2 i = new Vector2(Mathf.Floor(uv.x), Mathf.Floor(uv.y));
        Vector2 f = new Vector2(uv.x - i.x, uv.y - i.y);

        float minDist = 100f;
        Vector2 offset = Vector2.zero;

        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                Vector2 cell = new Vector2(x, y);
                Vector2 randPt = Hash22(i + cell, t);
                Vector2 delta = cell + randPt - f;
                float d = delta.magnitude;

                if (d < minDist)
                {
                    minDist = d;
                    offset = delta;
                }
            }
        }
        return offset;
    }

    Vector2 Hash22(Vector2 p, float t)
    {
        p = new Vector2(
            Vector2.Dot(p, new Vector2(127.1f, 311.7f)),
            Vector2.Dot(p, new Vector2(269.5f, 311.7f))
        );

        p = new Vector2(
            Mathf.Sin(p.x + t) * 43758.5453f,
            Mathf.Sin(p.y + t) * 43758.5453f
        );

        return new Vector2(
            p.x - Mathf.Floor(p.x),
            p.y - Mathf.Floor(p.y)
        ) * 2f - Vector2.one;
    }
}
