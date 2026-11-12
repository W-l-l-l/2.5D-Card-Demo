using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>宝箱节点面板: 显示文案, 点「打开」发放节点奖励后关闭.</summary>
public sealed class UI_Panel_Treasure : UI_Canvas
{
    [SerializeField] private TMP_Text titleText;

    [SerializeField] private TMP_Text descText;

    [SerializeField] private Button openButton;

    [SerializeField] private TMP_Text openLabel;

    [Tooltip("开箱后停留多久再关闭, 让日志播完")]
    [SerializeField] private float closeDelay = 0.6f;

    private readonly List<ItemEntrySave> loot = new List<ItemEntrySave>();

    private bool resolving;

    protected override void Awake()
    {
        base.Awake();

        // 场景里 CanvasGroup 初始 alpha 是 1, 不压住会盖掉首帧地图
        CanvasGroup group = GetComponent<CanvasGroup>();
        if (group != null) group.alpha = 0f;

        ResolveRefs();

        if (openButton != null) openButton.onClick.AddListener(OnOpenClicked);

        Debug.Log($"[UI_Panel_Treasure] title={titleText != null} desc={descText != null} " +
                  $"button={openButton != null} label={openLabel != null}", this);
    }

    /// <summary>用节点上的奖励打开面板; 点「打开」才发放, 奖励已在生成时定好.</summary>
    public void Open(MapNode node)
    {
        if (node == null)
        {
            LogPool.Show("宝箱数据丢失");
            return;
        }

        loot.Clear();

        for (int i = 0; i < node.Loot.Count; i++)
        {
            ItemEntrySave e = node.Loot[i];
            if (e == null || e.count <= 0) continue;
            loot.Add(new ItemEntrySave { id = e.id, count = e.count });
        }

        if (loot.Count == 0)
        {
            LogPool.Show("宝箱是空的");
            return;
        }

        resolving = false;
        SetInteractable(true);

        if (titleText != null) titleText.text = "宝箱";
        if (descText != null) descText.text = "箱中似有微光, 看不出里面有什么";
        if (openLabel != null) openLabel.text = "打开";

        Canvas_SetActive(true);
    }

    private void OnOpenClicked()
    {
        StartCoroutine(OpenAll());
    }

    /// <summary>逐条进背包 -> 播日志 -> 等一会儿 -> 关闭.</summary>
    private IEnumerator OpenAll()
    {
        if (resolving) yield break;

        resolving = true;
        SetInteractable(false);

        WorldCharacterSave row = MapParty.TeamRow();
        if (row == null)
        {
            Canvas_SetActive(false);
            yield break;
        }

        List<string> parts = new List<string>();

        for (int i = 0; i < loot.Count; i++)
        {
            ItemEntrySave e = loot[i];

            if (!MapParty.GiveMaterial(row, e.id, e.count))
            {
                Debug.LogWarning($"[Treasure] 材料 id={e.id} 加入背包失败");
                continue;
            }

            parts.Add($"{MapParty.ItemName(e.id)}×{e.count}");
        }

        LogPool.Show(parts.Count == 0 ? "宝箱是空的" : "开启宝箱: " + string.Join(", ", parts));

        yield return new WaitForSecondsRealtime(closeDelay);

        loot.Clear();
        Canvas_SetActive(false);
    }

    private void SetInteractable(bool value)
    {
        if (openButton != null) openButton.interactable = value;
    }

    /// <summary>Inspector 没拖时按名字兜底.</summary>
    private void ResolveRefs()
    {
        if (titleText == null) titleText = FindText("Title");
        if (descText == null) descText = FindText("Desc");
        if (openButton == null) openButton = FindButton("Button_A");

        // 按钮文案取按钮下的第一个文本
        if (openLabel == null && openButton != null) openLabel = openButton.GetComponentInChildren<TMP_Text>(true);
    }

    private TMP_Text FindText(string nodeName)
    {
        TMP_Text[] all = GetComponentsInChildren<TMP_Text>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == nodeName) return all[i];
        }

        return null;
    }

    private Button FindButton(string nodeName)
    {
        Button[] all = GetComponentsInChildren<Button>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == nodeName) return all[i];
        }

        return null;
    }
}
