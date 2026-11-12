using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>读档界面里的单个存档格子，只负责显示与上报点击。</summary>
public class Slot_Data : MonoBehaviour
{
    [SerializeField] private TMP_Text indexText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private Image background;
    [SerializeField] private Button button;

    private Color normalColor = Color.white;

    public int Slot { get; private set; }

    /// <summary>本格被点击，回调参数是槽号。</summary>
    public event Action<int> Clicked;

    private void Awake()
    {
        if (background != null) normalColor = background.color;
        if (button != null) button.onClick.AddListener(OnButtonClick);
    }

    /// <summary>
    /// used 该槽有正式档；allowEmpty 保存模式下允许点空槽；time 为正式档写入时间。
    /// </summary>
    public void Bind(int slot, bool used, DateTime? time, bool allowEmpty)
    {
        Slot = slot;

        if (indexText != null) indexText.text = "存档" + slot;
        if (stateText != null) stateText.text = used ? "已保存" : "空存档";
        if (timeText != null)
            timeText.text = (used && time.HasValue) ? time.Value.ToString("yyyy-MM-dd HH:mm") : string.Empty;

        if (button != null) button.interactable = used || allowEmpty;

        SetSelected(false);
    }

    /// <summary>选中态：未选中的格子压暗，不依赖 Button 的 ColorTint。</summary>
    public void SetSelected(bool selected)
    {
        if (background == null) return;
        float k = selected ? 1f : 0.65f;
        background.color = new Color(normalColor.r * k, normalColor.g * k, normalColor.b * k, normalColor.a);
    }

    private void OnButtonClick() => Clicked?.Invoke(Slot);
}
