using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>休息节点面板: 调息或采药, 二选一后自动关闭.</summary>
public sealed class UI_Panel_Rest : UI_Canvas
{
    [SerializeField] private Button restButton;

    [SerializeField] private Button gatherButton;

    [SerializeField] private UI_Container_Rest_Team team;

    [Tooltip("结算后停留多久, 让血条动画播完")]
    [SerializeField] private float closeDelay = 0.8f;

    private bool resolving;

    // 按钮改名会让按名字查找静默失效, 这里给候选名并留排除法兜底
    private static readonly string[] RestButtonNames = { "Button_Rest", "Button_TiaoXi" };

    private static readonly string[] GatherButtonNames = { "Button_Herb", "Button_Gather", "Button_Heavy" };

    protected override void Awake()
    {
        base.Awake();

        // 场景里 CanvasGroup 初始 alpha 是 1, 不压住会盖掉首帧地图
        CanvasGroup group = GetComponent<CanvasGroup>();
        if (group != null) group.alpha = 0f;

        if (team == null) team = GetComponentInChildren<UI_Container_Rest_Team>(true);

        ResolveButtons();

        if (restButton != null) restButton.onClick.AddListener(OnRestClicked);
        if (gatherButton != null) gatherButton.onClick.AddListener(OnGatherClicked);

        Debug.Log($"[UI_Panel_Rest] rest={Describe(restButton)} gather={Describe(gatherButton)} team={team != null}", this);
    }

    /// <summary>打开面板并刷新队伍血量; 节点已消耗, 必须选一项.</summary>
    public void Open()
    {
        WorldCharacterSave row = MapRestNode.TeamRow();
        if (row == null)
        {
            LogPool.Show("角色数据丢失, 无法休息");
            return;
        }

        resolving = false;
        SetInteractable(true);

        if (team != null) team.Populate(row.teamMembers);

        Canvas_SetActive(true);
    }

    private void OnRestClicked()
    {
        StartCoroutine(Resolve(MapRestNode.RestHealRatio, false));
    }

    private void OnGatherClicked()
    {
        StartCoroutine(Resolve(MapRestNode.GatherHealRatio, true));
    }

    /// <summary>先写库再刷血条, 等动画播完才关面板.</summary>
    private IEnumerator Resolve(float ratio, bool gather)
    {
        if (resolving) yield break;

        resolving = true;
        SetInteractable(false);

        WorldCharacterSave row = MapRestNode.TeamRow();
        if (row == null)
        {
            Canvas_SetActive(false);
            yield break;
        }

        int healed = MapRestNode.Heal(row, ratio);
        if (team != null) team.RefreshHealth();

        if (gather)
        {
            LogPool.Show(healed > 0 ? MapRestNode.HealText(ratio) : "气血已满, 只采到草药");
            LogPool.Show(MapRestNode.GatherHerbs(row));
        }
        else
        {
            LogPool.Show(healed > 0 ? MapRestNode.HealText(ratio) : "气血已满, 无需调息");
        }

        yield return new WaitForSecondsRealtime(closeDelay);
        Canvas_SetActive(false);
    }

    private void SetInteractable(bool value)
    {
        if (restButton != null) restButton.interactable = value;
        if (gatherButton != null) gatherButton.interactable = value;
    }

    /// <summary>Inspector 没拖时解析两个按钮: 先按候选名, 再退化为"另一个按钮".</summary>
    private void ResolveButtons()
    {
        Button[] all = GetComponentsInChildren<Button>(true);

        if (restButton == null) restButton = PickByName(all, RestButtonNames);
        if (gatherButton == null) gatherButton = PickByName(all, GatherButtonNames);

        if (restButton == null)
        {
            restButton = PickFirstOther(all, null);

            if (restButton != null)
                Debug.LogWarning($"[UI_Panel_Rest] 调息按钮按名字未命中, 已取第一个按钮 {restButton.name}", this);
        }

        if (gatherButton == null)
        {
            gatherButton = PickFirstOther(all, restButton);

            if (gatherButton != null)
                Debug.LogWarning($"[UI_Panel_Rest] 采药按钮按名字未命中, 已取另一个按钮 {gatherButton.name}", this);
        }

        if (restButton == null || gatherButton == null)
            Debug.LogError($"[UI_Panel_Rest] 按钮没找齐: rest={restButton != null} gather={gatherButton != null}", this);
    }

    private static Button PickByName(Button[] all, string[] names)
    {
        for (int n = 0; n < names.Length; n++)
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == names[n]) return all[i];
            }
        }

        return null;
    }

    /// <summary>取第一个不是 exclude 的按钮; exclude 为空时取第一个.</summary>
    private static Button PickFirstOther(Button[] all, Button exclude)
    {
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;
            if (ReferenceEquals(all[i], exclude)) continue;
            return all[i];
        }

        return null;
    }

    private static string Describe(Button button)
    {
        return button == null ? "null" : button.name;
    }
}
