using System.Collections.Generic;
using UnityEngine;

/// <summary>地图节点模板库: 运行时唯一入口, 列表顺序即抽取顺序, 由编辑器脚本自动维护.</summary>
[CreateAssetMenu(fileName = "MapNodeTemplateLibrary", menuName = "沧澜界/地图节点模板库", order = 22)]
public class MapNodeTemplateLibrarySO : ScriptableObject
{
    [Tooltip("由数据工坊自动维护, 顺序即抽取顺序, 勿手改")]
    public List<MapNodeTemplateSO> templates = new List<MapNodeTemplateSO>();

    /// <summary>模板份数.</summary>
    public int Count => templates == null ? 0 : templates.Count;

    /// <summary>按下标取模板, 越界返回 null.</summary>
    public MapNodeTemplateSO At(int index)
    {
        if (templates == null || index < 0 || index >= templates.Count) return null;
        return templates[index];
    }
}
