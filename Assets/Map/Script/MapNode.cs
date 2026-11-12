using System.Collections.Generic;

/// <summary>地图节点类型, 决定节点字符与配色.</summary>
public enum MapNodeType
{
    Monster = 0,
    Elite = 1,
    Rest = 2,
    Merchant = 3,
    Treasure = 4,
    Event = 5,
    Boss = 6,
    Start = 7,
    End = 8
}

/// <summary>地图节点: 层号, 列号, 类型与后继节点 id.</summary>
public sealed class MapNode
{
    private readonly List<int> next = new List<int>();
    private readonly List<int> enemyIds = new List<int>();
    private readonly List<ItemEntrySave> loot = new List<ItemEntrySave>();

    /// <summary>全局唯一 id, 按生成顺序从 0 递增.</summary>
    public int Id { get; }

    /// <summary>层号, 0 为起点层.</summary>
    public int Layer { get; }

    /// <summary>列号, 0 在最左.</summary>
    public int Col { get; }

    /// <summary>节点类型, 由 MapGenerator 分配.</summary>
    public MapNodeType Type { get; internal set; }

    /// <summary>后继节点 id, 已按升序排序.</summary>
    public IReadOnlyList<int> Next => next;

    /// <summary>战斗节点的敌人 characterId 列表, 非战斗节点为空.</summary>
    public IReadOnlyList<int> EnemyCharacterIds => enemyIds;

    /// <summary>战斗节点的奖励材料, 非战斗节点为空.</summary>
    public IReadOnlyList<ItemEntrySave> Loot => loot;

    /// <summary>生成时命中的节点模板, 为空表示沿用类型默认外观.</summary>
    public MapNodeTemplateSO Template { get; private set; }

    /// <summary>是否需要进入战斗.</summary>
    public bool IsBattleNode =>
        Type == MapNodeType.Monster || Type == MapNodeType.Elite || Type == MapNodeType.Boss;

    /// <summary>入边计数, 仅生成期使用.</summary>
    internal int Incoming { get; set; }

    internal MapNode(int id, int layer, int col, MapNodeType type)
    {
        Id = id;
        Layer = layer;
        Col = col;
        Type = type;
    }

    internal bool HasNext(int id)
    {
        return next.Contains(id);
    }

    internal void AddNext(int id)
    {
        next.Add(id);
    }

    internal void SortNext()
    {
        next.Sort();
    }

    /// <summary>写敌人列表; 传 null 视为清空.</summary>
    internal void SetEnemies(List<int> ids)
    {
        enemyIds.Clear();
        if (ids == null) return;
        for (int i = 0; i < ids.Count; i++) enemyIds.Add(ids[i]);
    }

    /// <summary>写奖励材料; 逐条拷贝, 不与配置共用引用.</summary>
    internal void SetLoot(List<ItemEntrySave> items)
    {
        loot.Clear();
        if (items == null) return;
        for (int i = 0; i < items.Count; i++)
        {
            ItemEntrySave e = items[i];
            if (e == null) continue;
            loot.Add(new ItemEntrySave { id = e.id, count = e.count });
        }
    }

    /// <summary>写命中的模板; 传 null 视为无模板.</summary>
    internal void SetTemplate(MapNodeTemplateSO template)
    {
        Template = template;
    }
}
