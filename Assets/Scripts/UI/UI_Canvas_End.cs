using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_Canvas_End : UI_Canvas
{
    [Header("面板")]
    [SerializeField] private GameObject panel_Win;
    [SerializeField] private GameObject panel_Defeat;

    [Header("战利品")]
    [SerializeField] private UI_Panel_Loot lootPanel;
    [SerializeField] private int rewardCharacterId = 1;   // 战利品发给谁（当前只有 1 号角色）

    private BattleResult lastResult;

    private void OnEnable() => EventCenter.BattleEndedEvent += Show;
    private void OnDisable() => EventCenter.BattleEndedEvent -= Show;
    public void Show(BattleResult result)
    {
        lastResult = result;
        bool win = result == BattleResult.PlayerWin;
        if (panel_Win != null) panel_Win.SetActive(win);
        if (panel_Defeat != null) panel_Defeat.SetActive(!win);

        if (lootPanel != null)
        {
            if (win) lootPanel.Show(GameSession.PendingLoot);
            else lootPanel.Clear();
        }

        Canvas_SetActive(true);
    }
    public void Hide() => Canvas_SetActive(false);

    /// <summary>把本场战利品发给 rewardCharacterId。只发一次，连点与重试都不会重复。</summary>
    private void GrantLoot()
    {
        if (lastResult != BattleResult.PlayerWin) return;
        if (GameSession.LootClaimed) return;

        GameSession.LootClaimed = true;

        List<ItemEntrySave> loots = GameSession.PendingLoot;
        if (loots == null) return;

        for (int i = 0; i < loots.Count; i++)
        {
            ItemEntrySave e = loots[i];
            if (e == null || e.count <= 0) continue;

            if (!BagRepository.AddById(rewardCharacterId, e.id, e.count))
                Debug.LogWarning($"[Loot] 物品 id={e.id} 发放失败（物品池里没有）");
        }
    }

    public void OnReturnWorldClicked()
    {
        GrantLoot();
        GameSession.MarkDefeated(GameSession.PendingEnemyId);
        Hide();
        GameManager.Scene.ChangeToPreviousScene();
    }
    public void OnRetryClicked()
    {
        GameSession.LootClaimed = false;   // 重试后再赢一次要能再发
        GameSession.PlayerTeam = GameSession.CurrentPlayers;
        GameSession.EnemyTeam = GameSession.CurrentEnemys;
        Hide();
        GameManager.Scene.ChangeScene("CardBattleScene");
    }
    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
