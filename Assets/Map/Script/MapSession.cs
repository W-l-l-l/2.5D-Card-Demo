using System.Collections.Generic;

/// <summary>跨场景地图进度: 种子, 当前节点与已访问集合. 战斗往返靠它复原同一张图.</summary>
public static class MapSession
{
    private static readonly List<int> visited = new List<int>();

    /// <summary>本局地图种子, 0 表示还没有开局.</summary>
    public static int Seed { get; private set; }

    /// <summary>当前节点 id, -1 表示还没落点.</summary>
    public static int Current { get; private set; } = -1;

    /// <summary>已访问节点快照, 不含当前节点.</summary>
    public static IReadOnlyList<int> Visited => visited;

    /// <summary>是否有正在进行的秘境.</summary>
    public static bool Active => Seed != 0;

    /// <summary>开新局: 记种子并清空进度.</summary>
    public static void Begin(int seed)
    {
        Seed = seed;
        Current = -1;
        visited.Clear();
    }

    /// <summary>记录当前节点与已访问集合.</summary>
    public static void Record(int current, IReadOnlyCollection<int> visitedIds)
    {
        Current = current;
        visited.Clear();

        if (visitedIds == null) return;
        foreach (int id in visitedIds) visited.Add(id);
    }

    /// <summary>清空: 退出秘境或重开时用.</summary>
    public static void Clear()
    {
        Seed = 0;
        Current = -1;
        visited.Clear();
    }
}
