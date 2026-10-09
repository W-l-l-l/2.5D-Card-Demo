using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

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

    [Header("––¡–")]
    [SerializeField] private int size_x;
    [SerializeField] private int size_y;

    [Header("Àı∑≈")]
    [SerializeField, Range(0.05f, 2f)] public float scale = 1f;

    [Header("º‰œ∂")]
    [SerializeField] private float offset_x;
    [SerializeField] private float offset_y;
    private float spacing_x;
    private float spacing_y;

    [Header("∂•≤øæ‡¿Î")]
    [SerializeField] private float padding_top;
    [Header("◊Û±ﬂæ‡¿Î")]
    [SerializeField] private float padding_left;

    [SerializeField] private List<RectTransform> children = new List<RectTransform>();

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        childRect = prefab.GetComponent<RectTransform>();
        content = gameObject;

        width = rect.rect.width;
        height = rect.rect.height;
        child_width = childRect.rect.width;
        child_height = childRect.rect.height;
    }
    private void Start()
    {
        if (rect == null) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        width = rect.rect.width;
        height = rect.rect.height;

        Refresh();
    }
    private void OnValidate()
    {
    }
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
    private int GetRows()
    {
        int cols = Mathf.Max(1, size_x);
        return Mathf.CeilToInt((float)children.Count / cols);
    }
    private void SetContentHeight()
    {
        int rows = GetRows();
        float itemH = child_height * scale;
        float h = padding_top + rows * itemH + Mathf.Max(0, rows - 1) * offset_y;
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
}
public enum Util_ContentType 
{ 
    UpperLeft,
    UpperMiddle,
    UpperRight,
}

