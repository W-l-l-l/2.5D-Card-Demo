using System;
using System.Collections.Generic;

/// <summary>按模板池填充节点外观与敌人: 拓扑随 seed 随机, 内容按类型/层/权重抽取.</summary>
public static class MapNodeFiller
{
    /// <summary>模板抽取独立一条流, 和工具侧 GenerateStage 同一个盐.</summary>
    private const int TemplateSalt = 0x51A6E;

    /// <summary>先用 MapEnemyTable 铺默认, 再按模板覆盖; 模板缺失时保持默认.</summary>
    public static void Fill(MapGraph graph, int seed, MapNodeTemplateLibrarySO library)
    {
        if (graph == null) return;

        // 默认分配必须先跑: 它同时决定了模板缺失时的兜底内容与随机流消费位置
        MapEnemyTable.Assign(graph, seed);

        if (library == null || library.Count == 0) return;

        Random rng = new Random(unchecked(seed ^ TemplateSalt));

        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            MapNode node = graph.Nodes[i];
            MapNodeTemplateSO pick = Pick(library, node.Type, node.Layer, rng);
            if (pick == null) continue;

            node.SetTemplate(pick);

            // 敌人非空才覆盖, 留空沿用 MapEnemyTable 的分配
            if (pick.enemyCharacterIds != null && pick.enemyCharacterIds.Count > 0)
                node.SetEnemies(pick.enemyCharacterIds);

            // 掉落非空才覆盖, 留空保持随机
            if (pick.loot != null && pick.loot.Count > 0)
                node.SetLoot(pick.loot);
        }
    }

    /// <summary>同类型内按层范围过滤后按权重抽一份, 全被层限制挡掉时放宽层限制.</summary>
    private static MapNodeTemplateSO Pick(MapNodeTemplateLibrarySO library, MapNodeType type,
                                          int layer, Random rng)
    {
        List<MapNodeTemplateSO> candidates = new List<MapNodeTemplateSO>();
        int total = 0;

        for (int i = 0; i < library.Count; i++)
        {
            MapNodeTemplateSO t = library.At(i);
            if (t == null || t.nodeType != type || t.weight <= 0) continue;
            if (layer < t.minLayer || layer > t.maxLayer) continue;

            candidates.Add(t);
            total += t.weight;
        }

        // 层限制把所有候选挡掉时, 放宽层限制但保持类型
        if (candidates.Count == 0)
        {
            for (int i = 0; i < library.Count; i++)
            {
                MapNodeTemplateSO t = library.At(i);
                if (t == null || t.nodeType != type || t.weight <= 0) continue;

                candidates.Add(t);
                total += t.weight;
            }
        }

        if (candidates.Count == 0) return null;

        int roll = rng.Next(total);

        for (int i = 0; i < candidates.Count; i++)
        {
            roll -= candidates[i].weight;
            if (roll < 0) return candidates[i];
        }

        return candidates[candidates.Count - 1];
    }
}
