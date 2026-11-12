using UnityEngine;

public class UI_Button_StartCanvas : UI_Button
{
    [SerializeField] private Container_Button_BeSelected container_Button_BeSelected;
    [SerializeField] private UI_Canvas_ReadData readDataCanvas;

    protected override void Awake()
    {
        base.Awake();
    }

    public void Selected()
    {
        if (container_Button_BeSelected == null)
        {
            Debug.LogError("[UI_Button_StartCanvas] container_Button_BeSelected 未赋值：" + name, this);
            return;
        }
        // rect.rect.center 是局部坐标，先转世界坐标，避免与高亮条的空间混用
        Vector3 worldCenter = rect.TransformPoint(rect.rect.center);
        container_Button_BeSelected.Animation_Selected_Enter(worldCenter);
    }

    /// <summary>鼠标离开（EventTrigger 的 PointerExit 调用）。</summary>
    public void Deselected()
    {
        if (container_Button_BeSelected == null)
        {
            Debug.LogError("[UI_Button_StartCanvas] container_Button_BeSelected 未赋值：" + name, this);
            return;
        }
        container_Button_BeSelected.Animation_Selected_Exit();
    }

    /// <summary>新游戏：清空临时档后直接进游戏，正式存档不受影响。</summary>
    public void OnNewGameClicked()
    {
        GameSaveManager.BeginNewSession();

        // GameManager 常驻时不会重跑 Awake，这里补一次清空后的重读
        if (MonoSingleton<GameManager>.instance != null) GameSaveManager.LoadAll();

        EnterGame();
    }

    /// <summary>继续游戏：读取最近保存的存档。</summary>
    public void OnContinueGameClicked()
    {
        int slot = GameSaveManager.LastSavedSlot;
        if (slot <= 0 || !GameSaveManager.HasSlotSave(slot))
        {
            Debug.LogWarning("[UI_Button_StartCanvas] 还没有保存过的存档，继续游戏不可用");
            return;
        }

        if (!GameSaveManager.BeginSessionFrom(slot)) return;
        if (MonoSingleton<GameManager>.instance != null) GameSaveManager.LoadAll();

        Debug.Log($"[UI_Button_StartCanvas] 继续 Save{slot}");
        EnterGame();
    }

    /// <summary>读取存档：打开存档列表，选槽后再进游戏。</summary>
    public void OnReadGameDataClicked()
    {
        if (readDataCanvas == null)
        {
            Debug.LogError("[UI_Button_StartCanvas] readDataCanvas 未赋值：" + name, this);
            return;
        }
        readDataCanvas.OpenForRead();
    }

    /// <summary>退出游戏（Button_ExitGame 的点击回调）。</summary>
    public void OnExitGameClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void EnterGame()
    {
        GameManager.Scene.ChangeScene("SampleScene");
    }
}
