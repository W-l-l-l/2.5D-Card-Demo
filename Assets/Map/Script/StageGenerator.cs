using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>按 MapGraph 摆放节点与连线, 并按进度刷新颜色.</summary>
public class StageGenerator : MonoBehaviour
{
    [SerializeField] private int count_Stage = 15;

    [SerializeField] private int column_Count = 7;

    [SerializeField] private GameObject Button_Stage;

    [SerializeField] private RectTransform container_Paths;

    [SerializeField] private float padding_Edge = 300f;

    [SerializeField] private float padding_Side = 180f;

    [SerializeField] private float line_Width = 5f;

    [FormerlySerializedAs("show_Index")]
    [SerializeField] private bool show_Label = true;

    private RectTransform body;

    private readonly Dictionary<int, MapNodeItem> items = new Dictionary<int, MapNodeItem>();

    private readonly List<Image> lines = new List<Image>();

    private readonly List<MapEdge> lineEdges = new List<MapEdge>();

    /// <summary>层数, 供 UI_Panel_Map 建图时读取.</summary>
    public int LayerCount => count_Stage;

    /// <summary>列数, 供 UI_Panel_Map 建图时读取.</summary>
    public int ColumnCount => column_Count;

    private RectTransform Body
    {
        get
        {
            if (body == null) body = (RectTransform)transform;
            return body;
        }
    }

    /// <summary>取已生成的节点表现, 不存在返回 null.</summary>
    public MapNodeItem GetItem(int id)
    {
        return items.TryGetValue(id, out MapNodeItem item) ? item : null;
    }

    /// <summary>清空后按 graph 生成全部节点与连线.</summary>
    public void Render(MapGraph graph, Action<int> onNodeClicked)
    {
        Clear();

        if (graph == null) return;

        if (Button_Stage == null)
        {
            Debug.LogError("[StageGenerator] Button_Stage 未指定", this);
            return;
        }

        float width = Body.rect.width;
        float height = Body.rect.height;

        if (width <= 0f || height <= 0f)
        {
            Debug.LogError($"[StageGenerator] 容器尺寸为 {width}x{height}, 无法布局", this);
            return;
        }

        float stepX = graph.ColumnCount > 1
            ? Mathf.Max(0f, width - padding_Side * 2f) / (graph.ColumnCount - 1)
            : 0f;
        float stepY = graph.LayerCount > 1
            ? Mathf.Max(0f, height - padding_Edge * 2f) / (graph.LayerCount - 1)
            : 0f;
        float left = -(width * 0.5f - padding_Side);
        float bottom = -height * 0.5f + padding_Edge;

        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            MapNode node = graph.Nodes[i];

            GameObject go = Instantiate(Button_Stage, Body, false);
            go.name = "Node_" + node.Layer + "_" + node.Col;

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one;
            rt.anchoredPosition = new Vector2(left + node.Col * stepX, bottom + node.Layer * stepY);

            MapNodeItem item = go.AddComponent<MapNodeItem>();
            item.Bind(node, onNodeClicked, show_Label);
            items[node.Id] = item;
        }

        if (container_Paths == null) return;

        for (int i = 0; i < graph.Edges.Count; i++)
        {
            MapEdge edge = graph.Edges[i];
            MapNodeItem from = GetItem(edge.From);
            MapNodeItem to = GetItem(edge.To);
            if (from == null || to == null) continue;

            // 两容器 anchor 与 sizeDelta 一致, 局部坐标可直接互用
            Image line = MapLineUtil.Draw(container_Paths,
                                          from.Rect.anchoredPosition,
                                          to.Rect.anchoredPosition,
                                          MapLineColor.Locked, line_Width);
            if (line == null) continue;

            lines.Add(line);
            lineEdges.Add(edge);
        }
    }

    /// <summary>按进度刷新节点与连线颜色, 不重建对象.</summary>
    public void SetState(MapProgress progress)
    {
        if (progress == null) return;

        foreach (KeyValuePair<int, MapNodeItem> pair in items)
        {
            if (pair.Value != null) pair.Value.SetState(progress.StateOf(pair.Key));
        }

        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i] == null) continue;

            MapEdge edge = lineEdges[i];
            lines[i].color = EdgeColor(progress, edge.From, edge.To);
        }
    }

    /// <summary>清空节点与连线, 播放时延迟销毁, 编辑时立即销毁.</summary>
    public void Clear()
    {
        items.Clear();
        lines.Clear();
        lineEdges.Clear();

        ClearChildren(Body);

        if (container_Paths != null) ClearChildren(container_Paths);
    }

    private static Color EdgeColor(MapProgress progress, int from, int to)
    {
        MapNodeState a = progress.StateOf(from);
        MapNodeState b = progress.StateOf(to);

        bool fromDone = a == MapNodeState.Current || a == MapNodeState.Visited;
        bool toDone = b == MapNodeState.Current || b == MapNodeState.Visited;

        if (fromDone && toDone) return MapLineColor.Passed;
        if (a == MapNodeState.Current && b == MapNodeState.Available) return MapLineColor.Open;

        return MapLineColor.Locked;
    }

    private static void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false);

            if (Application.isPlaying) UnityEngine.Object.Destroy(child);
            else UnityEngine.Object.DestroyImmediate(child);
        }
    }
}
