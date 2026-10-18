using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class Util_Content : MonoBehaviour
{
    private RectTransform rect;
    private float width;
    private float height;

    [SerializeField] private GameObject prefab;

    private RectTransform childRect;
    private float child_width;
    private float child_height;

    [SerializeField] private GameObject content;

    [SerializeField] private Util_ContentType contentType;

    [Header("行列")]
    [SerializeField] private int size_x;
    [SerializeField] private int size_y;

    [Header("缩放")]
    [SerializeField, Range(0.05f, 2f)] public float scale = 1f;

    [Header("间隙")]
    [SerializeField] private float offset_x;
    [SerializeField] private float offset_y;
    private float spacing_x;
    private float spacing_y;

    [Header("顶部距离")]
    [SerializeField] private float padding_top;
    [Header("左边距离")]
    [SerializeField] private float padding_left;

    [Header("额外高度")]
    [UnityEngine.Tooltip("内容区底部额外预留的高度：只把面板拉高，卡片位置不变；可为负")]
    [SerializeField] private float extra_height;

    [SerializeField] private List<RectTransform> children = new List<RectTransform>();

    private void Awake()
    {
        CacheRefs();
    }
    private void Start()
    {
        if (!Application.isPlaying) return;
        if (rect == null) CacheRefs();
        if (rect == null) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        CacheRefs();

        Refresh();
    }
    private void CacheRefs()
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (childRect == null && prefab != null) childRect = prefab.GetComponent<RectTransform>();
        content = gameObject;

        if (rect != null)
        {
            width = rect.rect.width;
            height = rect.rect.height;
        }
        if (childRect != null)
        {
            child_width = childRect.rect.width;
            child_height = childRect.rect.height;
        }
    }
#if UNITY_EDITOR
    // Editor only: live re-layout when inspector values change.
    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            Refresh();
            return;
        }
        EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            CacheRefs();
            if (rect == null || childRect == null) return;

            GetChildren();
            if (children.Count == 0) return;

            spacing_x = child_width * scale + offset_x;
            spacing_y = child_height * scale + offset_y;
            SetContentHeight();
            ApplyChildrenPos();
            EditorUtility.SetDirty(this);
        };
    }
#endif
    public void Refresh()
    {
        Refresh(null);
    }
    public void Refresh(List<RectTransform> overrideChildren)
    {
        if (childRect == null || rect == null) return;

        if (overrideChildren != null)
        {
            children.Clear();
            children.AddRange(overrideChildren);
        }
        else
        {
            GetChildren();
        }
        if (children.Count == 0) return;

        int childrenCount = transform.childCount;
        spacing_x = child_width * scale + offset_x;
        spacing_y = child_height * scale + offset_y;

        SetContentHeight();
        ApplyChildrenPos();
    }
    /// <summary>
    /// 只"准备"排版：更新 children 缓存、算好内容高度与每格目标位置，
    /// 并硬设卡的非位置属性（anchor / pivot / localScale）。
    /// 与 Refresh 的唯一区别是：**不写 anchoredPosition** ——
    /// 位置由调用方交给各自的 tween 做缓动，避免"硬设位置"与
    /// "tween 异步插值"同帧打架（表现为补位卡被旧协程拽回原位）。
    /// 返回按 children 顺序排列的目标位置列表；可能短于 children.Count，
    /// 调用方取值前必须判 Count。
    /// </summary>
    public List<Vector2> PrepareLayout(List<RectTransform> ordered)
    {
        if (childRect == null || rect == null) return null;

        if (ordered != null)
        {
            children.Clear();
            children.AddRange(ordered);
        }
        else
        {
            GetChildren();
        }
        if (children.Count == 0) return null;

        spacing_x = child_width * scale + offset_x;
        spacing_y = child_height * scale + offset_y;

        SetContentHeight();
        List<Vector2> positions = CalculateChildrenPos();

        for (int i = 0; i < children.Count && i < positions.Count; i++)
        {
            if (children[i] == null) continue;

            children[i].anchorMin = children[i].anchorMax = new Vector2(0f, 1f);
            children[i].pivot = new Vector2(0.5f, 0.5f);
            children[i].localScale = Vector3.one * scale;
        }
        return positions;
    }
    private int GetRows()
    {
        int cols = Mathf.Max(1, size_x);
        return Mathf.CeilToInt((float)children.Count / cols);
    }
    private void SetContentHeight()
    {
        int rows = GetRows();
        float itemH = child_height * scale;
        float h = padding_top + rows * itemH + Mathf.Max(0, rows - 1) * offset_y + extra_height;
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, h);
    }
    private void ApplyChildrenPos()
    {
        List<Vector2> positions = CalculateChildrenPos();

        for (int i = 0; i < children.Count && i < positions.Count; i++)
        {
            if (children[i] == null) continue;

            children[i].anchorMin = children[i].anchorMax = new Vector2(0f, 1f);
            children[i].pivot = new Vector2(0.5f, 0.5f);
            children[i].localScale = Vector3.one * scale;
            children[i].anchoredPosition = positions[i];
        }
    }
    private List<Vector2> CalculateChildrenPos()
    {
        List<Vector2> result = new List<Vector2>();

        int cols = Mathf.Max(1, size_x);
        int rows = size_y > 0 ? size_y : int.MaxValue;  
        int count = Mathf.Min(children.Count, cols * rows);

        float itemW = child_width * scale;
        float itemH = child_height * scale;

        float left = rect.rect.xMin; 
        float top = rect.rect.yMax;

        for (int i = 0; i < count; i++)
        {
            int row = i / cols;
            int col = i % cols;

            int inRow = Mathf.Min(cols, count - row * cols);
            float rowW = inRow * itemW + Mathf.Max(0, inRow - 1) * offset_x;

            float startX = contentType switch
            {
                Util_ContentType.UpperMiddle => (width - rowW) * 0.5f,
                Util_ContentType.UpperRight => width - rowW,
                _ => 0f,                   
            };

            result.Add(new Vector2(left + padding_left + startX + col * spacing_x + itemW * 0.5f,
                                   top - padding_top - row * spacing_y - itemH * 0.5f));
        }
        return result;
    }
    private void GetChildren()
    {
        children.Clear();
        for (int i = 0; i < content.transform.childCount; i++)
        {
            RectTransform rt = content.transform.GetChild(i) as RectTransform;
            if (rt != null) children.Add(rt);
        }
    }
#if UNITY_EDITOR
    [SerializeField] private int editorPreviewCount = 8;

    [ContextMenu("预览/生成占位卡")]
    private void EditorSpawnPreview()
    {
        if (prefab == null) return;
        EditorClearPreview();

        for (int i = 0; i < editorPreviewCount; i++)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, transform);
            go.name = "__Preview_Card";
            go.hideFlags = HideFlags.DontSave;
        }

        CacheRefs();
        Refresh();
    }

    [ContextMenu("预览/清除占位卡")]
    private void EditorClearPreview()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform c = transform.GetChild(i);
            if (c.name.StartsWith("__Preview_Card")) DestroyImmediate(c.gameObject);
        }

        CacheRefs();
        Refresh();
    }
#endif
}
public enum Util_ContentType 
{ 
    UpperLeft,
    UpperMiddle,
    UpperRight,
}

