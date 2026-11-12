using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 地图节点模板: 一种节点变体一份资产, 由关卡生成时按权重随机引用.
/// 只描述"这一类节点长什么样, 带什么敌人与掉落", 不描述层列与连线.
/// </summary>
[CreateAssetMenu(fileName = "Node_", menuName = "沧澜界/地图节点模板", order = 20)]
public class MapNodeTemplateSO : ScriptableObject
{
    [Tooltip("节点类型, 关卡生成时按它分组, 同组内按权重随机挑一个变体")]
    public MapNodeType nodeType = MapNodeType.Monster;

    [Tooltip("变体名, 同一类型可以有多个变体")]
    public string variantName;

    [Tooltip("节点上显示的字符, 初值可用 MapNodeStyle.LabelOf 生成")]
    public string label;

    [Tooltip("基准色, 初值可用 MapNodeStyle.BaseColorOf 生成")]
    public Color baseColor = Color.white;

    [Tooltip("同类型内的抽取权重, 必须大于 0 才会被抽中")]
    public int weight = 100;

    [Tooltip("允许出现的最小层号, 含")]
    public int minLayer;

    [Tooltip("允许出现的最大层号, 含")]
    public int maxLayer = 99;

    [Tooltip("敌人池, 非空时覆盖生成器默认的敌人配置")]
    public List<int> enemyCharacterIds = new List<int>();

    [Tooltip("掉落池, 非空时覆盖生成器默认的掉落配置")]
    public List<ItemEntrySave> loot = new List<ItemEntrySave>();
}
