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
    private static readonly HashSet<int> defeated = new();
    public static void MarkDefeated(int id) => defeated.Add(id);
    public static bool IsDefeated(int id) => defeated.Contains(id);

    public static void SetTeams(List<GameObject> players, List<GameObject> enemys)
    {
        PlayerTeam = players;
        EnemyTeam = enemys;
    }

    public static void ClearTeams()
    {
        PlayerTeam = null;
        EnemyTeam = null;
    }
}
