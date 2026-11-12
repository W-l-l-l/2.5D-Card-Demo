using UnityEngine;
using static UnityEngine.InputSystem.InputAction;

/// <summary>
/// 读档 / 保存界面：列出十个槽，点一次选中，再点同一个才确认。
/// 读取模式下空槽不可点；保存模式下空槽也能存。右键或 ESC 关闭。
/// </summary>
public class UI_Canvas_ReadData : UI_Canvas
{
    [SerializeField] private Container_DataSlot container;

    /// <summary>true 保存模式，false 读取模式。</summary>
    private bool saveMode;

    private int selectedSlot = -1;

    private InputAction_System actions;
    private bool escHooked, rightHooked;

    protected override void Start()
    {
        base.Start();

        if (container == null)
        {
            Debug.LogError("[ReadData] container 未赋值，存档列表不会响应点击", this);
            return;
        }
        container.SlotClicked += OnSlotClicked;
    }

    private void OnDisable()
    {
        // 对象被禁用或销毁时必须摘钩，否则回调打到已销毁对象
        HookEsc(false);
        HookRight(false);
    }

    /// <summary>读取模式打开，空槽置灰。</summary>
    public void OpenForRead()
    {
        saveMode = false;
        Open();
    }

    /// <summary>保存模式打开，空槽也可选。</summary>
    public void OpenForSave()
    {
        saveMode = true;
        Open();
    }

    public void Close()
    {
        HookEsc(false);
        HookRight(false);
        Canvas_SetActive(false);
    }

    private void Open()
    {
        selectedSlot = -1;
        Canvas_SetActive(true);
        HookEsc(true);
        HookRight(true);
        Rebuild();
    }

    private void HookEsc(bool on)
    {
        if (escHooked == on) return;

        actions ??= GameManager.Input.input;   // 就是 GameManager.OnEnable 里 Enable 过的那个实例
        escHooked = on;

        if (on) actions.UI.ESC.performed += OnEscPerformed;
        else    actions.UI.ESC.performed -= OnEscPerformed;
    }

    private void HookRight(bool on)
    {
        if (rightHooked == on) return;

        actions ??= GameManager.Input.input;
        rightHooked = on;

        if (on) actions.UI.OnRightClick.performed += OnRightClickPerformed;
        else    actions.UI.OnRightClick.performed -= OnRightClickPerformed;
    }

    private void OnEscPerformed(CallbackContext ctx)
    {
        if (!isActive) return;
        if (!UI_Stack.IsTop(this)) return;
        Close();
    }

    private void OnRightClickPerformed(CallbackContext ctx)
    {
        if (!isActive) return;
        if (!UI_Stack.IsTop(this)) return;
        Close();
    }

    private void Rebuild()
    {
        if (container == null) return;
        container.Build(GameSaveManager.MaxSlots, saveMode);
        container.SetSelected(selectedSlot);
    }

    /// <summary>第一次点只选中，再点同一个槽才执行读档或保存。</summary>
    private void OnSlotClicked(int slot)
    {
        if (!saveMode && !GameSaveManager.HasSlotSave(slot)) return;

        if (selectedSlot != slot)
        {
            selectedSlot = slot;
            container.SetSelected(slot);
            return;
        }

        Confirm(slot);
    }

    private void Confirm(int slot)
    {
        if (saveMode)
        {
            if (!GameSaveManager.CommitToSlot(slot)) return;
            Debug.Log($"[ReadData] 已保存到 Save{slot}");
            selectedSlot = -1;
            Rebuild();
            LogPool.Show($"已保存到存档{slot}");
            return;
        }

        if (!GameSaveManager.BeginSessionFrom(slot)) return;

        // GameManager 是 DontDestroyOnLoad，二次进游戏不会重跑 Awake，这里补一次读档
        if (MonoSingleton<GameManager>.instance != null) GameSaveManager.LoadAll();

        Close();
        GameManager.Scene.ChangeScene("SampleScene");
    }
}
