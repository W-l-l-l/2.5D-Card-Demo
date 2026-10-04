using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Canvas_End : UI_Canvas
{
    [Header("Ãæ°å")]
    [SerializeField] private GameObject panel_Win;
    [SerializeField] private GameObject panel_Defeat;

    private void OnEnable() => EventCenter.BattleEndedEvent += Show;
    private void OnDisable() => EventCenter.BattleEndedEvent -= Show;
    public void Show(BattleResult result)
    {
        bool win = result == BattleResult.PlayerWin;
        if (panel_Win != null) panel_Win.SetActive(win);
        if (panel_Defeat != null) panel_Defeat.SetActive(!win);
        Canvas_SetActive(true);
    }
    public void Hide() => Canvas_SetActive(false);

    public void OnReturnWorldClicked()
    {
        GameSession.MarkDefeated(GameSession.PendingEnemyId);
        Hide();
        GameManager.Scene.ChangeToPreviousScene();
    }
    public void OnRetryClicked()
    {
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
