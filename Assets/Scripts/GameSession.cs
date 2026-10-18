using System.Collections.Generic;
using UnityEngine;

public static class GameSession
{
    public static List<GameObject> PlayerTeam;
    public static List<GameObject> EnemyTeam;

    public static List<GameObject> CurrentPlayers;   // 本场阵容快照，重试要用
    public static List<GameObject> CurrentEnemys;
    public static string WorldSceneName;             // 从哪个世界场景进来的
    public static int PendingEnemyId;                // 碰到的那个敌人
    public static List<ItemEntrySave> PendingLoot;   // 本场战斗的战利品，进战斗前拷进来
    public static bool LootClaimed;                  // 本场战利品已发放，防连点与重试重复发
    private static readonly HashSet<int> defeated = new();
    public static void MarkDefeated(int id) => defeated.Add(id);
    public static bool IsDefeated(int id) => defeated.Contains(id);

    public static void SetTeams(List<GameObject> players, List<GameObject> enemys)
    {
        PlayerTeam = players;
        EnemyTeam = enemys;
    }

    /// <summary>存本场战利品。整表拷贝一份，世界场景的 Enemy 停用后引用也不会失效。</summary>
    public static void SetPendingLoot(List<ItemEntrySave> loots)
    {
        PendingLoot = null;
        LootClaimed = false;
        if (loots == null) return;

        PendingLoot = new List<ItemEntrySave>(loots.Count);
        for (int i = 0; i < loots.Count; i++)
        {
            ItemEntrySave e = loots[i];
            if (e == null) continue;
            PendingLoot.Add(new ItemEntrySave { id = e.id, count = e.count });
        }
    }

    public static void ClearTeams()
    {
        PlayerTeam = null;
        EnemyTeam = null;
    }
}
