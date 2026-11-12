using System;
using UnityEngine;

/// <summary>事件节点的一条选项: 文案 + 结算函数(返回结果文案).</summary>
public sealed class MapEventChoice
{
    public string label;

    public Func<WorldCharacterSave, string> apply;
}

/// <summary>事件节点的一个事件: 标题, 正文与两个选项.</summary>
public sealed class MapEvent
{
    public string title;

    public string body;

    public MapEventChoice a;

    public MapEventChoice b;
}

/// <summary>事件表: 同 seed 同节点必得同一事件, 具体结果由选择时再掷.</summary>
public static class MapEventTable
{
    /// <summary>草药 id 范围.</summary>
    private const int HerbMinId = 1;
    private const int HerbMaxId = 5;

    /// <summary>全部材料 id 范围.</summary>
    private const int MaterialMinId = 1;
    private const int MaterialMaxId = 25;

    // 与敌人/奖励各用独立随机流, 调事件不改地图与敌人分布
    private const int EventSalt = 0x7E4E27;

    private static MapEvent[] events;

    /// <summary>按节点 id 与地图 seed 取一个事件; 表为空返回 null.</summary>
    public static MapEvent Roll(int nodeId, int seed)
    {
        MapEvent[] all = All();
        if (all.Length == 0) return null;

        // System.Random 与 UnityEngine.Random 同名, 这里必须写全名
        System.Random rng = new System.Random(unchecked(seed ^ EventSalt ^ (nodeId * 397)));
        return all[rng.Next(all.Length)];
    }

    private static MapEvent[] All()
    {
        if (events != null) return events;

        events = new MapEvent[]
        {
            new MapEvent
            {
                title = "古井",
                body = "井水清冽, 映出的却不是自己的脸.",
                a = new MapEventChoice { label = "饮下", apply = row => Heal(row, 0.25f) },
                b = new MapEventChoice
                {
                    label = "探查",
                    apply = row => UnityEngine.Random.value < 0.5f ? GiveHerb(row, 2) : Hurt(row, 0.10f),
                },
            },
            new MapEvent
            {
                title = "游魂",
                body = "残魂拽住衣角, 久久不肯散去.",
                a = new MapEventChoice { label = "相助", apply = row => GiveMaterial(row, 1) },
                b = new MapEventChoice { label = "驱散", apply = row => Heal(row, 0.10f) },
            },
            new MapEvent
            {
                title = "药圃",
                body = "半枯的药圃里, 还剩下几株能用.",
                a = new MapEventChoice { label = "采摘", apply = row => GiveHerb(row, 2) },
                b = new MapEventChoice { label = "离开", apply = row => Nothing() },
            },
            new MapEvent
            {
                title = "断碑",
                body = "碑面刻着看不懂的五行图, 边角已风化.",
                a = new MapEventChoice
                {
                    label = "参悟",
                    apply = row => UnityEngine.Random.value < 0.5f ? GiveMaterial(row, 1) : Nothing(),
                },
                b = new MapEventChoice { label = "绕行", apply = row => Nothing() },
            },
            new MapEvent
            {
                title = "弃冢",
                body = "新土松动, 露出半截生锈兵刃.",
                a = new MapEventChoice
                {
                    label = "掘开",
                    apply = row => UnityEngine.Random.value < 0.6f ? GiveMaterial(row, 2) : Hurt(row, 0.15f),
                },
                b = new MapEventChoice { label = "掩土", apply = row => Nothing() },
            },
            new MapEvent
            {
                title = "残炉",
                body = "炉膛里还留着余温, 灰烬下有东西.",
                a = new MapEventChoice { label = "烘烤", apply = row => Heal(row, 0.15f) },
                b = new MapEventChoice { label = "翻找", apply = row => GiveMaterial(row, 1) },
            },
            new MapEvent
            {
                title = "迷雾",
                body = "雾里传来脚步声, 忽远忽近.",
                a = new MapEventChoice { label = "屏息", apply = row => Nothing() },
                b = new MapEventChoice
                {
                    label = "迎上",
                    apply = row => UnityEngine.Random.value < 0.7f ? GiveMaterial(row, 1) : Hurt(row, 0.10f),
                },
            },
            new MapEvent
            {
                title = "枯泉",
                body = "泉眼干涸, 只剩一层泛白的污泥.",
                a = new MapEventChoice
                {
                    label = "清理",
                    apply = row => UnityEngine.Random.value < 0.5f ? GiveMaterial(row, 1) : Nothing(),
                },
                b = new MapEventChoice { label = "离去", apply = row => Nothing() },
            },
        };

        return events;
    }

    private static string Heal(WorldCharacterSave row, float ratio)
    {
        int n = MapParty.Heal(row, ratio);
        return n > 0 ? $"全队恢复 {(int)(ratio * 100f)}% 气血" : "气血已满, 无事发生";
    }

    private static string Hurt(WorldCharacterSave row, float ratio)
    {
        int n = MapParty.Hurt(row, ratio);
        return n > 0 ? $"全队失去 {(int)(ratio * 100f)}% 气血" : "已是重伤, 再扣不动";
    }

    private static string GiveHerb(WorldCharacterSave row, int count)
    {
        int id = UnityEngine.Random.Range(HerbMinId, HerbMaxId + 1);
        return MapParty.GiveMaterial(row, id, count)
            ? $"采得 {MapParty.ItemName(id)}×{count}"
            : "一无所获";
    }

    private static string GiveMaterial(WorldCharacterSave row, int count)
    {
        int id = UnityEngine.Random.Range(MaterialMinId, MaterialMaxId + 1);
        return MapParty.GiveMaterial(row, id, count)
            ? $"拾得 {MapParty.ItemName(id)}×{count}"
            : "一无所获";
    }

    private static string Nothing()
    {
        return "四下无声, 什么也没发生";
    }
}
