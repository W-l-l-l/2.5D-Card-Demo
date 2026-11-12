using System.Collections.Generic;

/// <summary>地图节点四态.</summary>
public enum MapNodeState
{
    Locked = 0,
    Available = 1,
    Visited = 2,
    Current = 3
}

/// <summary>单局地图进度: 当前节点, 已访问集合与可达集合.</summary>
public sealed class MapProgress
{
    private readonly MapGraph graph;
    private readonly HashSet<int> visited = new HashSet<int>();
    private readonly HashSet<int> available = new HashSet<int>();

    public MapGraph Graph => graph;

    /// <summary>已访问节点快照, 不含当前节点.</summary>
    public IReadOnlyCollection<int> Visited => visited;

    /// <summary>当前所在节点 id, 无图时为 -1.</summary>
    public int Current { get; private set; }

    /// <summary>是否已站上终点节点.</summary>
    public bool IsFinished
    {
        get
        {
            MapNode node = graph == null ? null : graph.GetNode(Current);
            return node != null && node.Type == MapNodeType.End;
        }
    }

    public MapProgress(MapGraph graph)
    {
        this.graph = graph;
        Reset();
    }

    /// <summary>用跨场景进度恢复: visitedIds 为已访问集合, current 为当前节点.</summary>
    public MapProgress(MapGraph graph, IReadOnlyCollection<int> visitedIds, int current)
    {
        this.graph = graph;

        visited.Clear();
        available.Clear();

        if (visitedIds != null)
        {
            foreach (int id in visitedIds)
            {
                if (graph == null || graph.GetNode(id) == null) continue;
                visited.Add(id);
            }
        }

        if (graph != null && graph.GetNode(current) != null)
        {
            Current = current;
        }
        else
        {
            Current = graph != null && graph.StartNodes.Count > 0 ? graph.StartNodes[0] : -1;
        }

        visited.Remove(Current);
        Rebuild();
    }

    /// <summary>回到起点, 清空访问记录.</summary>
    public void Reset()
    {
        visited.Clear();
        available.Clear();

        Current = graph != null && graph.StartNodes.Count > 0 ? graph.StartNodes[0] : -1;
        Rebuild();
    }

    /// <summary>取节点当前状态.</summary>
    public MapNodeState StateOf(int id)
    {
        if (id == Current) return MapNodeState.Current;
        if (visited.Contains(id)) return MapNodeState.Visited;
        if (available.Contains(id)) return MapNodeState.Available;
        return MapNodeState.Locked;
    }

    /// <summary>该节点是否可从当前节点直接前往.</summary>
    public bool CanMove(int id)
    {
        return available.Contains(id);
    }

    /// <summary>前进一步, 成功返回 true.</summary>
    public bool TryMove(int id)
    {
        if (!CanMove(id)) return false;

        if (Current >= 0) visited.Add(Current);
        Current = id;
        Rebuild();
        return true;
    }

    private void Rebuild()
    {
        available.Clear();

        MapNode node = graph == null ? null : graph.GetNode(Current);
        if (node == null) return;

        IReadOnlyList<int> next = node.Next;
        for (int i = 0; i < next.Count; i++)
        {
            if (!visited.Contains(next[i])) available.Add(next[i]);
        }
    }
}
