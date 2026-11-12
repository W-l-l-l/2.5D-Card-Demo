using System;
using System.Collections.Generic;

/// <summary>按节点类型与层数分配敌人与奖励, 同 seed 必得同配置.</summary>
public static class MapEnemyTable
{
    /// <summary>骷髅模板: 单只杂兵.</summary>
    public const int Skeleton = 5;

    /// <summary>骷髅剑士: 金火输出.</summary>
    public const int SkeletonBlade = 6;

    /// <summary>骷髅术士: 水木续航.</summary>
    public const int SkeletonCaster = 7;

    // 奖励物品 id 上界: 前段限定五行草药, 中后段放开全部材料
    private const int LootLowMax = 5;
    private const int LootAllMax = 25;

    // 分层: 前段单只, 中段随机, 后段双只
    private const int SoloUntilLayer = 4;
    private const int PairFromLayer = 9;

    // 各档奖励件数
    private const int LootCountSolo = 1;
    private const int LootCountMid = 2;
    private const int LootCountLate = 4;
    private const int LootCountElite = 6;
    private const int LootCountBoss = 8;

    // 宝箱件数固定, 与层数无关
    private const int LootCountTreasure = 3;

    // 敌人与奖励各用一条随机流, 调整奖励数量不会改动敌人分布
    private const int EnemySalt = 0x5EED2B;
    private const int LootSalt = 0x1A07;

    // 宝箱独立一条流: 插 case 不会挪动战斗奖励的消费序列
    private const int TreasureSalt = 0x7B07;

    /// <summary>给整张图填敌人与奖励; 非战斗节点保持为空.</summary>
    public static void Assign(MapGraph graph, int seed)
    {
        if (graph == null) return;

        Random enemyRng = new Random(seed ^ EnemySalt);
        Random lootRng = new Random(seed ^ LootSalt);
        Random treasureRng = new Random(seed ^ TreasureSalt);

        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            MapNode node = graph.Nodes[i];

            switch (node.Type)
            {
                case MapNodeType.Monster:
                    AssignMonster(node, enemyRng, lootRng);
                    break;

                case MapNodeType.Elite:
                    node.SetEnemies(new List<int> { SkeletonCaster, SkeletonCaster, Skeleton });
                    node.SetLoot(RollLoot(lootRng, LootAllMax, LootCountElite));
                    break;

                case MapNodeType.Boss:
                    node.SetEnemies(new List<int> { SkeletonBlade, SkeletonCaster });
                    node.SetLoot(RollLoot(lootRng, LootAllMax, LootCountBoss));
                    break;

                case MapNodeType.Treasure:
                    node.SetLoot(RollLoot(treasureRng, LootAllMax, LootCountTreasure));
                    break;
            }
        }
    }

    /// <summary>战斗节点: 按层数分段决定敌人, 按段决定奖励.</summary>
    private static void AssignMonster(MapNode node, Random enemyRng, Random lootRng)
    {
        if (node.Layer <= SoloUntilLayer)
        {
            node.SetEnemies(new List<int> { Skeleton });
            node.SetLoot(RollLoot(lootRng, LootLowMax, LootCountSolo));
        }
        else if (node.Layer < PairFromLayer)
        {
            node.SetEnemies(enemyRng.Next(2) == 0
                ? new List<int> { Skeleton, Skeleton }
                : new List<int> { SkeletonBlade });

            node.SetLoot(RollLoot(lootRng, LootAllMax, LootCountMid));
        }
        else
        {
            node.SetEnemies(new List<int> { SkeletonBlade, SkeletonCaster });
            node.SetLoot(RollLoot(lootRng, LootAllMax, LootCountLate));
        }
    }

    /// <summary>从 1..maxId 随机抽 count 件, 同 id 合并成一条.</summary>
    private static List<ItemEntrySave> RollLoot(Random rng, int maxId, int count)
    {
        List<ItemEntrySave> result = new List<ItemEntrySave>();
        if (count <= 0 || maxId <= 0) return result;

        Dictionary<int, ItemEntrySave> merged = new Dictionary<int, ItemEntrySave>();

        for (int i = 0; i < count; i++)
        {
            int id = rng.Next(1, maxId + 1);

            if (merged.TryGetValue(id, out ItemEntrySave entry))
            {
                entry.count++;
            }
            else
            {
                entry = new ItemEntrySave { id = id, count = 1 };
                merged.Add(id, entry);
                result.Add(entry);
            }
        }

        return result;
    }
}
