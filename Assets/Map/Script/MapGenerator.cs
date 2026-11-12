using System;
using System.Collections.Generic;

/// <summary>分层分支地图生成器: 同 seed 必得同图.</summary>
public static class MapGenerator
{
    /// <summary>节点总数下限.</summary>
    public const int MinNodes = 25;

    /// <summary>节点总数上限.</summary>
    public const int MaxNodes = 35;

    /// <summary>单层节点数上限.</summary>
    public const int MaxNodesPerLayer = 3;

    /// <summary>按层数与列数生成地图, layerCount 含起点层, Boss 层与终点层.</summary>
    /// <summary>不带模板库生成: 拓扑与内容都走默认规则.</summary>
    public static MapGraph Build(int layerCount, int columnCount, int seed)
    {
        return Build(layerCount, columnCount, seed, null);
    }

    /// <summary>带模板库生成: 拓扑随 seed, 节点外观与敌人按模板抽取.</summary>
    public static MapGraph Build(int layerCount, int columnCount, int seed,
                                 MapNodeTemplateLibrarySO templateLibrary)
    {
        if (layerCount < 4)
        {
            throw new ArgumentOutOfRangeException(nameof(layerCount), "layerCount 至少为 4");
        }

        if (columnCount < 3)
        {
            throw new ArgumentOutOfRangeException(nameof(columnCount), "columnCount 至少为 3");
        }

        Random rng = new Random(seed);
        MapGraph best = null;

        // 列窗口被夹时单次可能凑不满 25 个, 换一组随机数重建
        for (int attempt = 0; attempt < 8; attempt++)
        {
            MapGraph graph = BuildOnce(layerCount, columnCount, seed, rng, templateLibrary);
            best = graph;

            if (graph.Nodes.Count >= MinNodes && graph.Nodes.Count <= MaxNodes) return graph;
        }

        return best;
    }

    private static MapGraph BuildOnce(int layerCount, int columnCount, int seed, Random rng,
                                      MapNodeTemplateLibrarySO templateLibrary)
    {
        MapGraph graph = new MapGraph(layerCount, columnCount, seed);
        int mid = columnCount / 2;
        int middleLayers = layerCount - 3;   // 去掉起点层, Boss 层与终点层

        // 每层期望节点数: 先随机总节点数, 再反推需要额外分配几个
        int[] want = new int[layerCount];
        for (int i = 0; i < layerCount; i++) want[i] = 1;

        int extra = rng.Next(MinNodes, MaxNodes + 1) - layerCount;
        extra = Math.Min(extra, middleLayers * (MaxNodesPerLayer - 1));

        int guard = 0;
        while (extra > 0 && guard++ < 4096)
        {
            int layer = 1 + rng.Next(middleLayers);
            if (want[layer] >= MaxNodesPerLayer) continue;
            want[layer]++;
            extra--;
        }

        graph.AddNode(0, mid, MapNodeType.Start);
        graph.AddStart(0);

        List<int> prevCols = new List<int> { mid };
        for (int layer = 1; layer <= layerCount - 3; layer++)
        {
            prevCols = BuildLayer(graph, layer, prevCols, want[layer], columnCount, rng);
        }

        MapNode boss = graph.AddNode(layerCount - 2, mid, MapNodeType.Boss);
        for (int i = 0; i < prevCols.Count; i++)
        {
            graph.AddEdge(graph.GetId(layerCount - 3, prevCols[i]), boss.Id);
        }

        MapNode end = graph.AddNode(layerCount - 1, mid, MapNodeType.End);
        graph.AddEdge(boss.Id, end.Id);

        AssignTypes(graph, rng);
        MapNodeFiller.Fill(graph, seed, templateLibrary);
        graph.Finish();
        return graph;
    }

    /// <summary>生成一层节点与入边, 返回本层占用的列.</summary>
    private static List<int> BuildLayer(MapGraph graph, int layer, List<int> prevCols,
                                        int wantCount, int columnCount, Random rng)
    {
        // 候选列: 上层节点相邻列的并集, 保证任一候选都能从某上层节点一步走到
        List<int> pool = new List<int>();

        for (int i = 0; i < prevCols.Count; i++)
        {
            for (int d = -1; d <= 1; d++)
            {
                int col = prevCols[i] + d;
                if (col < 0 || col >= columnCount) continue;
                if (!pool.Contains(col)) pool.Add(col);
            }
        }

        pool.Sort();

        // 覆盖列: 到所有上层节点的最大距离最小的那一列
        int cover = pool[0];
        int bestWorst = int.MaxValue;

        for (int i = 0; i < pool.Count; i++)
        {
            int worst = 0;

            for (int j = 0; j < prevCols.Count; j++)
            {
                int delta = Math.Abs(pool[i] - prevCols[j]);
                if (delta > worst) worst = delta;
            }

            if (worst < bestWorst)
            {
                bestWorst = worst;
                cover = pool[i];
            }
        }

        int count = Math.Min(Math.Max(wantCount, 1), Math.Min(MaxNodesPerLayer, pool.Count));

        List<int> targets = new List<int>(count);
        targets.Add(cover);

        int guard = 0;
        while (targets.Count < count && guard++ < 64)
        {
            int col = pool[rng.Next(pool.Count)];
            if (!targets.Contains(col)) targets.Add(col);
        }

        targets.Sort();

        for (int i = 0; i < targets.Count; i++)
        {
            graph.AddNode(layer, targets[i], MapNodeType.Monster);
        }

        // 区间划分: 每个上层节点只连自己管辖区间内的目标, 区间两两不重叠 ⇒ 同层对内任意两条边不交叉
        for (int i = 0; i < prevCols.Count; i++)
        {
            int pc = prevCols[i];
            int fromId = graph.GetId(layer - 1, pc);

            // 管辖边界取与相邻上层节点的中点, 左开右闭保证相邻区间不抢同一个目标
            float lo = i == 0 ? float.MinValue : (prevCols[i - 1] + pc) * 0.5f;
            float hi = i == prevCols.Count - 1 ? float.MaxValue : (pc + prevCols[i + 1]) * 0.5f;

            int added = 0;

            for (int t = 0; t < targets.Count; t++)
            {
                if (targets[t] <= lo || targets[t] > hi) continue;
                graph.AddEdge(fromId, graph.GetId(layer, targets[t]));
                added++;
            }

            // 区间内没有目标时取离边界最近的邻居目标, 相邻节点必已连它 ⇒ 共享端点, 仍不交叉
            if (added == 0)
            {
                int pick = -1;
                float bestGap = float.MaxValue;

                for (int t = 0; t < targets.Count; t++)
                {
                    float gap = targets[t] <= lo ? lo - targets[t] : targets[t] - hi;
                    if (gap < bestGap)
                    {
                        bestGap = gap;
                        pick = targets[t];
                    }
                }

                if (pick >= 0) graph.AddEdge(fromId, graph.GetId(layer, pick));
            }
        }

        return targets;
    }

    /// <summary>按层规则与权重分配节点类型, 本步不显示.</summary>
    private static void AssignTypes(MapGraph graph, Random rng)
    {
        int last = graph.LayerCount - 1;
        int boss = last - 1;
        int midLayer = graph.LayerCount / 2;
        bool restPrev = false;

        for (int layer = 0; layer <= last; layer++)
        {
            IReadOnlyList<MapNode> nodes = graph.Layer(layer);
            bool restHere = false;

            for (int i = 0; i < nodes.Count; i++)
            {
                MapNode node = nodes[i];

                if (layer == 0) node.Type = MapNodeType.Start;
                else if (layer == last) node.Type = MapNodeType.End;
                else if (layer == boss) node.Type = MapNodeType.Boss;
                else if (layer == boss - 1) node.Type = MapNodeType.Rest;
                else if (layer == midLayer) node.Type = MapNodeType.Treasure;
                else if (layer <= 2) node.Type = MapNodeType.Monster;
                else node.Type = RollType(rng, layer, restPrev);

                if (node.Type == MapNodeType.Rest) restHere = true;
            }

            restPrev = restHere;
        }
    }

    private static MapNodeType RollType(Random rng, int layer, bool restPrev)
    {
        int value = rng.Next(0, 100);

        if (value < 55) return MapNodeType.Monster;
        if (value < 75) return MapNodeType.Event;
        if (value < 87) return layer >= 5 && !restPrev ? MapNodeType.Elite : MapNodeType.Monster;
        if (value < 95) return restPrev ? MapNodeType.Event : MapNodeType.Rest;
        return MapNodeType.Merchant;
    }
}
