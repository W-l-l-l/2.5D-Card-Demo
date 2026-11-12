using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 关卡里的一个节点实例: 位置, 引用的模板, 后继边与生成时固化的敌人/掉落.
/// 模板是资产引用, 敌人与掉落是快照, 改模板不会改动已生成的关卡.
/// </summary>
[Serializable]
public class MapNodeDef
{
    public int id;
    public int layer;
    public int col;

    [Tooltip("节点类型, 生成器固化下来的结果, 模板为空时仍决定外观与校验")]
    public MapNodeType nodeType;

    [Tooltip("生成时随机引用到的节点模板")]
    public MapNodeTemplateSO template;

    [Tooltip("后继节点 id, 只允许指向下一层")]
    public List<int> nextIds = new List<int>();

    public List<int> enemyCharacterIds = new List<int>();

    public List<ItemEntrySave> loot = new List<ItemEntrySave>();
}

/// <summary>
/// 一张地图关卡: 生成参数, 模板池与生成出来的节点表.
/// 本阶段只是数据资产, UI_Panel_Map 仍走 MapGenerator 随机生成, 尚未接入.
/// </summary>
[CreateAssetMenu(fileName = "Stage_", menuName = "沧澜界/地图关卡", order = 21)]
public class MapStageSO : ScriptableObject
{
    [Tooltip("关卡号, 全项目唯一")]
    public int stageId;

    public string stageName;

    [Tooltip("层数, 对应 StageGenerator.count_Stage")]
    public int layerCount = 15;

    [Tooltip("列数, 对应 StageGenerator.column_Count")]
    public int columnCount = 7;

    [Tooltip("地图种子, 0 表示由工具随机给一个")]
    public int seed;

    [Tooltip("本关可以随机引用的模板池")]
    public List<MapNodeTemplateSO> templates = new List<MapNodeTemplateSO>();

    [Tooltip("生成出来的节点表, 可再手工微调")]
    public List<MapNodeDef> nodes = new List<MapNodeDef>();
}
