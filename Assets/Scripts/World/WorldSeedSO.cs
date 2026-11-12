using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 新游戏出生表：玩家 id = 0，敌人 id > 0。
///
/// 这是【独立资产】，不挂在任何 prefab / 场景上。
/// 世界数据为空时按它播种，之后一切以 WorldCharacterRepository 为准。
/// </summary>
[CreateAssetMenu(fileName = "WorldSeed_", menuName = "沧澜界/世界出生表", order = 8)]
public class WorldSeedSO : ScriptableObject
{
    [Tooltip("新游戏的出生行。id 必须唯一，0 只能出现一次（玩家）。")]
    public List<WorldCharacterSave> rows = new List<WorldCharacterSave>();
}
