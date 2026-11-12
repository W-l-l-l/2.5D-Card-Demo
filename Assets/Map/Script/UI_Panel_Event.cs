using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>事件节点面板: 标题 + 正文 + 两个必选项, 选完即结算并关闭.</summary>
public sealed class UI_Panel_Event : UI_Canvas
{
    [SerializeField] private TMP_Text titleText;

    [SerializeField] private TMP_Text descText;

    [SerializeField] private Button buttonA;

    [SerializeField] private Button buttonB;

    [SerializeField] private TMP_Text labelA;

    [SerializeField] private TMP_Text labelB;

    [Tooltip("结算后停留多久再关闭, 让日志与血条播完")]
    [SerializeField] private float closeDelay = 0.6f;

    private MapEvent current;

    private bool resolving;

    protected override void Awake()
    {
        base.Awake();

        // 场景里 CanvasGroup 初始 alpha 是 1, 不压住会盖掉首帧地图
        CanvasGroup group = GetComponent<CanvasGroup>();
        if (group != null) group.alpha = 0f;

        ResolveRefs();

        if (buttonA != null) buttonA.onClick.AddListener(OnAClicked);
        if (buttonB != null) buttonB.onClick.AddListener(OnBClicked);

        Debug.Log($"[UI_Panel_Event] title={titleText != null} desc={descText != null} " +
                  $"a={buttonA != null} b={buttonB != null}", this);
    }

    /// <summary>用一条事件打开面板; 强制二选一, 没有关闭入口.</summary>
    public void Open(MapEvent evt)
    {
        if (evt == null)
        {
            LogPool.Show("该节点没有事件可触发");
            return;
        }

        current = evt;
        resolving = false;
        SetInteractable(true);

        if (titleText != null) titleText.text = evt.title;
        if (descText != null) descText.text = evt.body;
        if (labelA != null) labelA.text = evt.a != null ? evt.a.label : string.Empty;
        if (labelB != null) labelB.text = evt.b != null ? evt.b.label : string.Empty;

        // 只有一项时另一个按钮直接隐藏, 避免留个空按钮
        if (buttonA != null) buttonA.gameObject.SetActive(evt.a != null);
        if (buttonB != null) buttonB.gameObject.SetActive(evt.b != null);

        Canvas_SetActive(true);
    }

    private void OnAClicked()
    {
        StartCoroutine(Resolve(current != null ? current.a : null));
    }

    private void OnBClicked()
    {
        StartCoroutine(Resolve(current != null ? current.b : null));
    }

    /// <summary>结算选定项 -> 播日志 -> 等一会儿 -> 关闭.</summary>
    private IEnumerator Resolve(MapEventChoice choice)
    {
        if (resolving) yield break;

        resolving = true;
        SetInteractable(false);

        WorldCharacterSave row = MapParty.TeamRow();
        string result = choice == null || choice.apply == null || row == null
            ? "什么都没有发生"
            : choice.apply(row);

        LogPool.Show(result);

        yield return new WaitForSecondsRealtime(closeDelay);

        current = null;
        Canvas_SetActive(false);
    }

    private void SetInteractable(bool value)
    {
        if (buttonA != null) buttonA.interactable = value;
        if (buttonB != null) buttonB.interactable = value;
    }

    /// <summary>Inspector 没拖时按名字兜底.</summary>
    private void ResolveRefs()
    {
        if (titleText == null) titleText = FindText("Title");
        if (descText == null) descText = FindText("Desc");
        if (buttonA == null) buttonA = FindButton("Button_A");
        if (buttonB == null) buttonB = FindButton("Button_B");

        // 按钮文案取按钮下的第一个文本; 场景里两处初始名都叫 Text (TMP)
        if (labelA == null && buttonA != null) labelA = buttonA.GetComponentInChildren<TMP_Text>(true);
        if (labelB == null && buttonB != null) labelB = buttonB.GetComponentInChildren<TMP_Text>(true);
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
