using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Popup : UI_Canvas
{
    [Header("内容引用")]
    [SerializeField] private TMP_Text text_Title;
    [SerializeField] private TMP_Text text_Message;

    [Header("按钮槽位（ButtonRoot 下 4 个 Button）")]
    [SerializeField] private Button[] buttons;

    [Header("遮罩（Popup 的兄弟节点 Mask）")]
    [SerializeField] private Button maskButton;

    private RectTweenBase tween;

    protected override void Awake()
    {
        base.Awake();
        tween = GetComponentInChildren<RectTweenBase>();
        if (maskButton != null) maskButton.onClick.AddListener(Hide);
    }

    public void Show(string title, string message, params UI_Popup_Button[] items)
    {
        if (text_Title != null) text_Title.text = title;
        if (text_Message != null) text_Message.text = message;

        SetupButtons(items);
        Canvas_SetActive(true);
    }

    public void Hide() => Canvas_SetActive(false);

    private void SetupButtons(UI_Popup_Button[] items)
    {
        if (buttons == null) return;
        int need = items?.Length ?? 0;

        for (int i = 0; i < buttons.Length; i++)
        {
            var btn = buttons[i];
            if (btn == null) continue;

            if (i < need)
            {
                btn.gameObject.SetActive(true);
                btn.onClick.RemoveAllListeners();

                var item = items[i];
                btn.onClick.AddListener(() =>
                {
                    item.onClick?.Invoke();
                    if (item.closeOnClick) Hide();
                });

                var label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = item.label;
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
        }
    }
}
