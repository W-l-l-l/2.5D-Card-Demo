using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>地图节点表现: 一个实例对应一个图节点.</summary>
[RequireComponent(typeof(Image))]
public sealed class MapNodeItem : MonoBehaviour
{
    private Image image;
    private Button button;
    private TMP_Text label;
    private Action<int> clicked;
    private Color baseColor = Color.white;
    private int id = -1;
    private bool listening;

    /// <summary>当前节点的放大倍率.</summary>
    private const float CurrentScale = 1.08f;

    /// <summary>对应图节点 id.</summary>
    public int Id => id;

    /// <summary>用于取坐标与滚动的 RectTransform.</summary>
    public RectTransform Rect => (RectTransform)transform;

    private void Awake()
    {
        CacheRefs();
    }

    /// <summary>绑定节点数据与点击回调, showLabel 控制是否写类型字符.</summary>
    public void Bind(MapNode node, Action<int> onNodeClicked, bool showLabel)
    {
        CacheRefs();

        id = node.Id;
        clicked = onNodeClicked;

        // 模板优先: 有模板就用它的色与字符, 否则退回类型默认
        MapNodeTemplateSO template = node.Template;
        baseColor = template != null ? template.baseColor : MapNodeStyle.BaseColorOf(node.Type);

        string text = template != null && !string.IsNullOrEmpty(template.label)
            ? template.label
            : MapNodeStyle.LabelOf(node.Type);

        if (label != null)
        {
            label.raycastTarget = false;
            label.color = Color.white;
            label.text = showLabel ? text : string.Empty;
        }

        if (button != null)
        {
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            // 归一 ColorBlock, 保证悬停只轻微压暗且任何状态都不掉 alpha
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            button.colors = colors;

            if (!listening)
            {
                button.onClick.AddListener(HandleClick);
                listening = true;
            }
        }

        SetState(MapNodeState.Locked);
    }

    /// <summary>按类型与四态刷新底色, 当前节点另外略放大.</summary>
    public void SetState(MapNodeState state)
    {
        CacheRefs();
        if (image != null) image.color = MapNodeColor.Resolve(baseColor, state);

        float scale = state == MapNodeState.Current ? CurrentScale : 1f;
        if (!Mathf.Approximately(transform.localScale.x, scale))
        {
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    private void CacheRefs()
    {
        if (image == null) image = GetComponent<Image>();
        if (button == null) button = GetComponent<Button>();
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
    }

    private void HandleClick()
    {
        clicked?.Invoke(id);
    }
}
