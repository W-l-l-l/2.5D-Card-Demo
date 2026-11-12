using System.Collections.Generic;
using UnityEngine;

/// <summary>休息节点规则: 调息回血或采药; 队伍操走 MapParty, 阈值只在这里.</summary>
public static class MapRestNode
{
    /// <summary>调息回血比例, 按各角色 maxHp 计.</summary>
    public const float RestHealRatio = 0.5f;

    /// <summary>采药回血比例.</summary>
    public const float GatherHealRatio = 0.15f;

    /// <summary>草药 id 范围, 与地图低层奖励同段.</summary>
    private const int HerbMinId = 1;
    private const int HerbMaxId = 5;

    /// <summary>采药件数范围.</summary>
    private const int HerbMinCount = 1;
    private const int HerbMaxCount = 3;

    /// <summary>取玩家队伍存档行, 没有返回 null.</summary>
    public static WorldCharacterSave TeamRow()
    {
        return MapParty.TeamRow();
    }

    /// <summary>调息文案.</summary>
    public static string HealText(float ratio)
    {
        return $"调息完毕, 全队恢复 {(int)(ratio * 100f)}% 气血";
    }

    /// <summary>全队按比例回血, 返回实际回血人数.</summary>
    public static int Heal(WorldCharacterSave row, float ratio)
    {
        return MapParty.Heal(row, ratio);
    }

    /// <summary>队伍首个成员随机采 1~3 件草药, 返回结果文案.</summary>
    public static string GatherHerbs(WorldCharacterSave row)
    {
        int total = UnityEngine.Random.Range(HerbMinCount, HerbMaxCount + 1);
        Dictionary<int, int> counted = new Dictionary<int, int>();

        for (int i = 0; i < total; i++)
        {
            int id = UnityEngine.Random.Range(HerbMinId, HerbMaxId + 1);
            counted[id] = counted.TryGetValue(id, out int old) ? old + 1 : 1;
        }

        List<string> parts = new List<string>();

        foreach (KeyValuePair<int, int> kv in counted)
        {
            if (!MapParty.GiveMaterial(row, kv.Key, kv.Value))
            {
                Debug.LogWarning($"[MapRestNode] 草药 id={kv.Key} 加入背包失败");
                continue;
            }

            parts.Add($"{MapParty.ItemName(kv.Key)}×{kv.Value}");
        }

        return parts.Count == 0 ? "采药: 一无所获" : "采得 " + string.Join(", ", parts);
    }
}
