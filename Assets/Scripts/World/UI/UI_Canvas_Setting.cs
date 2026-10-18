using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.InputSystem.InputAction;

// ESC / 右键按状态动态订阅：世界界面听 ESC 开设置，设置开着时 ESC 与右键都关设置
public class UI_Canvas_Setting : UI_Canvas
{
    private InputAction_System input;

    // 名字必须保持 saveButton —— 场景里已按此名接线（Canvas_Setting 下 Button_Save）
    [SerializeField] private Button saveButton;

    private bool escHooked, rightHooked;

    protected override void Awake()
    {
        base.Awake();

        if (GetComponent<CanvasGroup>() == null)
            Debug.LogError("[Setting] Canvas_Setting 上缺 CanvasGroup，UI_Canvas 会空引用");

        if (saveButton == null)
            Debug.LogError("[Setting] saveButton 未在 Inspector 拖入，保存按钮点了没用");
        else
            saveButton.onClick.AddListener(OnSaveButtonClick);
    }

    private void OnEnable()
    {
        input = GameManager.Input.input;
    }
    private void OnDisable()
    {
        HookEsc(false);      // 对象被禁用或销毁时必须摘钩，否则回调打到已销毁对象
        HookRight(false);
    }
    protected override void Start()
    {
        base.Start();
        SyncHooks();
    }

    // 帧末同步订阅：此时本次按键的所有回调都已发完，避免同一帧被两个界面重复处理
    private void LateUpdate()
    {
        SyncHooks();
    }

    private void SyncHooks()
    {
        if (input == null) { input = GameManager.Input.input; if (input == null) return; }
        HookEsc(!GameManager.IsPaused || isActive);   // 世界界面，或我自己开着
        HookRight(isActive);                          // 只有设置界面开着才听右键
    }
    private void HookEsc(bool on)
    {
        if (input == null || escHooked == on) return;
        escHooked = on;
        if (on) input.UI.ESC.performed += OnEscPerformed;
        else    input.UI.ESC.performed -= OnEscPerformed;
    }
    private void HookRight(bool on)
    {
        if (input == null || rightHooked == on) return;
        rightHooked = on;
        if (on) input.UI.OnRightClick.performed += OnRightClickPerformed;
        else    input.UI.OnRightClick.performed -= OnRightClickPerformed;
    }

    private void OnEscPerformed(CallbackContext ctx)
    {
        if (isActive) Close();
        else Open();
    }
    private void OnRightClickPerformed(CallbackContext ctx)
    {
        if (isActive) Close();
    }

    /// <summary>打开并暂停；已有更高优先级界面占用时让位。</summary>
    public void Open()
    {
        if (isActive) return;
        if (GameManager.IsPaused) return;   // 别的界面占着，让位；也是「暂停不叠加」的唯一保证
        Canvas_SetActive(true);
        GameManager.Pause();
    }

    /// <summary>关闭并恢复时间流动。</summary>
    public void Close()
    {
        if (!isActive) return;
        Canvas_SetActive(false);
        GameManager.Resume();
    }

    /// <summary>保存按钮：把本局数据提交为长期档（全项目唯一写长期档的口）。</summary>
    public void OnSaveButtonClick()
    {
        if (GameSaveManager.CommitToLongTerm()) Debug.Log("[Setting] 已提交为长期档");
        else Debug.LogError("[Setting] 长期档提交失败");
    }
}
