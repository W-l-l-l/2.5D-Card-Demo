using UnityEngine;

/// <summary>按脚底世界坐标计算 Order in Layer。脚底取 bounds.min.y，与 pivot 位置无关。</summary>
[DisallowMultipleComponent]
public class YSort : MonoBehaviour
{
    [Tooltip("该对象所在层的排序基准偏移，用于同层内做微调")]
    [SerializeField] private int baseOrder = 0;
    [Tooltip("1 个世界单位对应多少 order，精度越高越不容易撞序")]
    [SerializeField] private float scale = 100f;
    [Tooltip("手调脚底补偿，正数把脚底往下推")]
    [SerializeField] private float footOffset = 0f;

    private SpriteRenderer[] renderers;
    private int[] offsets;

    private void Awake()
    {
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        offsets = new int[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            offsets[i] = renderers[i].sortingOrder;
    }

    private void LateUpdate()
    {
        if (renderers == null || renderers.Length == 0) return;

        float footY = float.MaxValue;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (!renderers[i].enabled || !renderers[i].gameObject.activeInHierarchy) continue;
            float bottom = renderers[i].bounds.min.y;
            if (bottom < footY) footY = bottom;
        }
        if (footY == float.MaxValue) return;

        int order = baseOrder - Mathf.RoundToInt((footY + footOffset) * scale);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].sortingOrder = order + offsets[i];
    }
}
