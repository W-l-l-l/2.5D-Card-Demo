using System;
using System.Collections.Generic;

/// <summary>一条有向边: 下层节点到上层节点.</summary>
public readonly struct MapEdge
{
    public readonly int From;
    public readonly int To;

    public MapEdge(int from, int to)
    {
        From = from;
        To = to;
    }
}

/// <summary>地图图数据: 节点表, 边, 分层索引与起点.</summary>
public sealed class MapGraph
{
    private static readonly List<MapNode> EmptyLayer = new List<MapNode>();

    private readonly List<MapNode> nodes = new List<MapNode>();
    private readonly Dictionary<int, MapNode> byId = new Dictionary<int, MapNode>();
    private readonly Dictionary<int, int> byCell = new Dictionary<int, int>();
    private readonly List<MapEdge> edges = new List<MapEdge>();
    private readonly List<MapNode>[] layers;
    private readonly List<int> starts = new List<int>();

    /// <summary>生成用随机种子, 便于日志复现.</summary>
    public int Seed { get; }

    public int LayerCount { get; }

    public int ColumnCount { get; }

    public IReadOnlyList<MapNode> Nodes => nodes;

    public IReadOnlyList<MapEdge> Edges => edges;

    public IReadOnlyList<int> StartNodes => starts;

    internal MapGraph(int layerCount, int columnCount, int seed)
    {
        LayerCount = layerCount;
        ColumnCount = columnCount;
        Seed = seed;
        layers = new List<MapNode>[layerCount];

        for (int i = 0; i < layerCount; i++)
        {
            layers[i] = new List<MapNode>();
        }
    }

    /// <summary>取某一层节点, 越界返回空表.</summary>
    public IReadOnlyList<MapNode> Layer(int layer)
    {
        if (layer < 0 || layer >= LayerCount) return EmptyLayer;
        return layers[layer];
    }

    /// <summary>按 id 取节点, 不存在返回 null.</summary>
    public MapNode GetNode(int id)
    {
        return byId.TryGetValue(id, out MapNode node) ? node : null;
    }

    /// <summary>取某层某列的节点 id, 该格无节点时返回 -1.</summary>
    public int GetId(int layer, int col)
    {
        return byCell.TryGetValue(layer * ColumnCount + col, out int id) ? id : -1;
    }

    internal MapNode AddNode(int layer, int col, MapNodeType type)
    {
        MapNode node = new MapNode(nodes.Count, layer, col, type);
        nodes.Add(node);
        byId.Add(node.Id, node);
        byCell.Add(layer * ColumnCount + col, node.Id);
        layers[layer].Add(node);
        return node;
    }

    internal void AddStart(int id)
    {
        starts.Add(id);
    }

    internal void AddEdge(int from, int to)
    {
        MapNode a = GetNode(from);
        MapNode b = GetNode(to);
        if (a == null || b == null) return;
        if (a.HasNext(to)) return;

        a.AddNext(to);
        b.Incoming++;
        edges.Add(new MapEdge(from, to));
    }

    internal void Finish()
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            nodes[i].SortNext();
        }

        edges.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : a.To.CompareTo(b.To));
    }

    /// <summary>校验层规模与出入边完整性, 失败时通过 error 返回原因.</summary>
    public bool Validate(out string error)
    {
        error = null;

        if (starts.Count != 1)
        {
            error = "起点数量为 " + starts.Count + ", 应为 1";
            return false;
        }

        for (int layer = 0; layer < LayerCount; layer++)
        {
            List<MapNode> list = layers[layer];

            if (list.Count < 1 || list.Count > 3)
            {
                error = "第 " + layer + " 层节点数为 " + list.Count;
                return false;
            }

            for (int i = 0; i < list.Count; i++)
            {
                MapNode node = list[i];

                if (layer < LayerCount - 1 && node.Next.Count == 0)
                {
                    error = "节点 " + node.Id + " 无出边";
                    return false;
                }

                if (layer > 0 && node.Incoming == 0)
                {
                    error = "节点 " + node.Id + " 无入边";
                    return false;
                }

                for (int n = 0; n < node.Next.Count; n++)
                {
                    MapNode to = GetNode(node.Next[n]);
                    if (to == null || to.Layer != layer + 1)
                    {
                        error = "边 " + node.Id + "->" + node.Next[n] + " 跨层非法";
                        return false;
                    }
                }
            }
        }

        if (layers[LayerCount - 1].Count != 1)
        {
            error = "终点层节点数不为 1";
            return false;
        }

        if (layers[LayerCount - 1][0].Type != MapNodeType.End)
        {
            error = "最后一层节点不是终点";
            return false;
        }

        if (layers[LayerCount - 2].Count != 1)
        {
            error = "Boss 层节点数不为 1";
            return false;
        }

        if (layers[LayerCount - 2][0].Type != MapNodeType.Boss)
        {
            error = "倒数第二层节点不是 Boss";
            return false;
        }

        return true;
    }

    /// <summary>检测同一层对内的端点排序反转, 返回首个出错层号, 无交叉返回 -1.</summary>
    public int FindCrossingLayer()
    {
        for (int layer = 0; layer + 1 < LayerCount; layer++)
        {
            List<MapEdge> pair = new List<MapEdge>();

            for (int e = 0; e < edges.Count; e++)
            {
                MapNode from = GetNode(edges[e].From);
                if (from != null && from.Layer == layer) pair.Add(edges[e]);
            }

            for (int i = 0; i < pair.Count; i++)
            {
                MapNode f1 = GetNode(pair[i].From);
                MapNode t1 = GetNode(pair[i].To);

                for (int j = i + 1; j < pair.Count; j++)
                {
                    MapNode f2 = GetNode(pair[j].From);
                    MapNode t2 = GetNode(pair[j].To);

                    // 共端点(同一出发节点或同一目标)不算交叉
                    if (f1.Col == f2.Col || t1.Col == t2.Col) continue;
                    if ((f1.Col < f2.Col) != (t1.Col < t2.Col)) return layer;
                }
            }
        }

        return -1;
    }
}
