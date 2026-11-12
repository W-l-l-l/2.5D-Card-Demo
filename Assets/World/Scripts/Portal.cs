using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>传送门: 角色进入范围后切换场景, 切换前记录角色位置.</summary>
public class Portal : MonoBehaviour
{
    [SerializeField] private string targetScene = "Scene_Map1";

    [SerializeField] private float rearmRadius = 1.2f;

    // 返回世界时的落点偏移, 相对传送门; Y 至少 -1.3 才能离开检测框
    [SerializeField] private Vector2 returnOffset = new Vector2(0f, -2f);

    // 传送后必须离远一次才能再触发: static 跨场景保留, 防止回来后站在门上被立刻送走
    private static bool blocked;

    private Player player;

    /// <summary>由 Player 的碰撞触发器调用.</summary>
    public void Enter()
    {
        if (blocked) return;

        if (string.IsNullOrEmpty(targetScene))
        {
            Debug.LogError("[Portal] 目标场景名为空", this);
            return;
        }

        blocked = true;

        WorldCharacterRepository.CaptureAll();

        // 落点写进门下方的偏移点: 必须在 CaptureAll 之后覆盖才有效
        WorldCharacterSave row = WorldCharacterRepository.Get(WorldCharacterRepository.PlayerId);
        if (row != null) row.position = transform.position + (Vector3)returnOffset;

        string current = SceneManager.GetActiveScene().name;
        GameSession.SecretEntryScene = current;
        GameSession.WorldSceneName = current;

        // 每次进门都开新局, 秘境进度不跨次继承
        MapSession.Clear();

        // 入门快照: 失败回滚到这一刻, 通关时删除
        GameSaveManager.SaveSecretSnapshot();

        GameManager.Scene.ChangeScene(targetScene);
    }

    private void Update()
    {
        if (!blocked) return;

        if (player == null)
        {
            player = FindFirstObjectByType<Player>();
            if (player == null) return;
        }

        Vector2 delta = (Vector2)player.transform.position - (Vector2)transform.position;

        if (delta.sqrMagnitude > rearmRadius * rearmRadius) blocked = false;
    }
}
