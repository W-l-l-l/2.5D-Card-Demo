using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.InputSystem.InputAction;

// ESC / 右键按状态动态订阅：世界界面听 ESC 开设置，设置开着时 ESC 与右键都关设置
public class UI_Canvas_Setting : UI_Canvas
{
    private InputAction_System input;

    // 名字必须保持 saveButton —— 场景里已按此名接线（Canvas_Setting 下 Button_Save）
    [SerializeField] private Button saveButton;

    // 保存时用来选槽；本场景没有存档列表界面时留空，走「存回最近槽」的退化路径
    [SerializeField] private UI_Canvas_ReadData readDataCanvas;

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

        // 上面还有别的界面时让位，空栈时允许自己打开
        bool blocked = UI_Stack.IsBlocked(this);

        HookEsc(!blocked && (!GameManager.IsPaused || isActive));   // 世界界面，或我自己开着
        HookRight(!blocked && isActive);                            // 只有设置界面开着才听右键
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
    }

    /// <summary>关闭并恢复时间流动。</summary>
    public void Close()
    {
        if (!isActive) return;
        Canvas_SetActive(false);
    }

    /// <summary>保存按钮：打开存档列表选槽；没有列表界面时存回最近槽（没有就找第一个空槽）。</summary>
    public void OnSaveButtonClick()
    {
        if (readDataCanvas != null)
        {
            readDataCanvas.OpenForSave();
            return;
        }

        int slot = GameSaveManager.LastSavedSlot;
        if (slot <= 0) slot = FirstEmptySlot();
        if (slot <= 0)
        {
            Debug.LogError("[Setting] 十个存档槽已满，请先删除一个");
            return;
        }

        if (!GameSaveManager.CommitToSlot(slot))
        {
            Debug.LogError("[Setting] 保存失败");
            return;
        }

        Debug.Log($"[Setting] 已保存到 Save{slot}");
        LogPool.Show($"已保存到存档{slot}");
    }

    private static int FirstEmptySlot()
    {
        for (int i = 1; i <= GameSaveManager.MaxSlots; i++)
            if (!GameSaveManager.HasSlotSave(i)) return i;
        return 0;
    }

    /// <summary>退出游戏按钮：删临时档、关掉设置并回到开始界面，正式档不动。</summary>
    public void OnQuitButtonClick()
    {
        GameSaveManager.DeleteTemp();
        Close();
        GameManager.Scene.ChangeScene("StartScene");
    }
}
