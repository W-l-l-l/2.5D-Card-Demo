using UnityEngine;
using UnityEngine.UI;

public class UI_Button_AutoMode : MonoBehaviour
{
    [SerializeField] private Image backGroundImage;
    [SerializeField] private Color AutoModeClosedColor;
    [SerializeField] private Color AutoModeOpenedColor;

    public bool IsAuto { get; private set; }

    private void Awake()
    {
        if (backGroundImage == null) backGroundImage = GetComponent<Image>();
    }
    private void OnEnable()
    {
        EventCenter.AutoModeChangedEvent += OnAutoModeChanged;
        ApplyColor(false);
    }
    private void OnDisable()
    {
        EventCenter.AutoModeChangedEvent -= OnAutoModeChanged;
    }
    /// <summary>按钮 OnClick 绑定此方法：只发请求，不自改状态。</summary>
    public void SwitchAutoMode()
    {
        EventCenter.CallAutoModeToggleRequestEvent();
    }
    private void OnAutoModeChanged(bool isAuto)
    {
        // 注意：此处绝不再次广播，否则两条事件互推成死循环
        ApplyColor(isAuto);
    }
    private void ApplyColor(bool isAuto)
    {
        IsAuto = isAuto;
        if (backGroundImage == null) return;
        backGroundImage.color = isAuto ? AutoModeOpenedColor : AutoModeClosedColor;
    }
}
