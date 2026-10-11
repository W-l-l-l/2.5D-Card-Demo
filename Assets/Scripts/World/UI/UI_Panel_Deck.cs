using UnityEngine;

public class UI_Panel_Deck : UI_Canvas
{
    public bool editMode;

    /// <summary>编辑模式下点过卡牌即为 true；保存成功或退出编辑时清零。</summary>
    private bool dirty;

    [Header("按钮")]
    [SerializeField] private UI_Button Button_Edit;
    [SerializeField] private UI_Button Button_ExitEdit;
    [SerializeField] private UI_Button Button_Clear;
    [SerializeField] private UI_Button Button_Save;

    [Header("出战面板")]
    [SerializeField] private DeckContent battleDeckContent;
    [Header("卡库")]
    [SerializeField] private DeckContent allDeckContent;

    [SerializeField] private UI_Popup popup;

    [Tooltip("该面板当前展示的角色，由外部（Info_All）注入。")]
    [SerializeField] private Character_Battle owner;

    [Tooltip("背包页面板。切页时由本组件统一控制其显隐。")]
    [SerializeField] private UI_Panel_Bag panelBag;

    public void Init(Character_Battle character)
    {
        owner = character;

        // 出战变动时：两个面板一起全量重刷（出战过滤会变，边框也要跟着变）
        if (allDeckContent != null)
        {
            allDeckContent.OnDeckChanged = OnCardToggled;
            allDeckContent.OnCardClickedNotify = OnCardClickedNotify;
            allDeckContent.Init(owner);
        }
        if (battleDeckContent != null)
        {
            battleDeckContent.OnDeckChanged = OnCardToggled;
            battleDeckContent.OnCardClickedNotify = OnCardClickedNotify;
            battleDeckContent.Init(owner);
        }
    }
    protected override void Awake()
    {
        base.Awake();
    }
    public override void Canvas_SetActive(bool active)
    {
        if (active == true)
        {
            if (owner != null)
            {
                if (battleDeckContent != null) battleDeckContent.Init(owner);
                if (allDeckContent != null) allDeckContent.Init(owner);
            }

            Button_Edit.EnterWindow();
            Button_ExitEdit.ExitWindow();
            Button_Clear.ExitWindow();
            Button_Save.ExitWindow();
        }
        else
        {
            Button_Edit.ExitWindow();
            Button_ExitEdit.ExitWindow();
            Button_Clear.ExitWindow();
            Button_Save.ExitWindow();
        }
        base.Canvas_SetActive(active);
    }
    public void EnterEditMode()
    {
        if (editMode) return;
        editMode = true;
        dirty = false;

        // 进入编辑即拍快照；放弃改动时回滚到这份状态
        if (owner != null) DeckRepository.SnapshotBattle(owner.characterId);

        if (allDeckContent != null) allDeckContent.SetEditable(true);
        if (battleDeckContent != null) battleDeckContent.SetEditable(true);

        Button_Edit.ExitWindow();
        Button_ExitEdit.EnterWindow();
        Button_Clear.EnterWindow();
        Button_Save.EnterWindow();
    }
    /// <summary>退出编辑（默认放弃改动：回滚内存 + 丢弃快照）。</summary>
    public void ExitEditMode() => ExitEditMode(false);

    /// <summary>
    /// 退出编辑。commit=true 表示改动已保存（不回滚）；
    /// commit=false 表示放弃改动（回滚到进入编辑时的快照）。
    /// </summary>
    public void ExitEditMode(bool commit)
    {
        if (!editMode) return;

        bool rolledBack = false;
        if (owner != null)
        {
            if (commit) DeckRepository.ClearSnapshot(owner.characterId);
            else rolledBack = DeckRepository.RollbackBattle(owner.characterId);
            DeckRepository.ClearSnapshot(owner.characterId);   // 无论提交或放弃，快照用完即弃
        }

        editMode = false;
        dirty = false;

        if (allDeckContent != null) allDeckContent.SetEditable(false);
        if (battleDeckContent != null) battleDeckContent.SetEditable(false);

        Button_Edit.EnterWindow();
        Button_ExitEdit.ExitWindow();
        Button_Clear.ExitWindow();
        Button_Save.ExitWindow();

        // 回滚过：面板还开着就立刻重刷，让丢弃的改动从画面上消失
        if (rolledBack) OnCardToggled();
    }
    /// <summary>卡牌出战状态变更后，两个面板都全量刷新（出战过滤会变、边框也会变）。</summary>
    public void OnCardToggled()
    {
        if (allDeckContent != null) allDeckContent.RefreshDeck();
        if (battleDeckContent != null) battleDeckContent.RefreshDeck();
    }
    /// <summary>是否处于编辑模式且有未保存的改动。</summary>
    public bool HasUnsavedChanges => editMode && dirty;

    /// <summary>卡牌点击通知：编辑模式下点过任意一张卡就置 dirty。</summary>
    public void OnCardClickedNotify()
    {
        dirty = true;
    }

    /// <summary>点“退出编辑”按钮：有改动先弹确认，无改动直接退出。</summary>
    public void OnExitEditButtonClick()
    {
        if (!editMode) return;
        if (!dirty)
        {
            ExitEditMode();
            return;
        }
        popup.Show("退出编辑", "有未保存的改动，退出将丢失。",
            new UI_Popup_Button("取消", null),
            new UI_Popup_Button("退出", () => ExitEditMode()));
    }

    public void TryToSaveBattleDeck()
    {
        popup.Show("保存", "是否保存卡组？",
            new UI_Popup_Button("取消", null),
            new UI_Popup_Button("确定", OnSaveConfirmed));
    }
    /// <summary>保存确认：写盘成功则清 dirty 并自动退出编辑（不弹窗）。</summary>
    private void OnSaveConfirmed()
    {
        if (DeckRepository.SaveToDisk())
        {
            dirty = false;
            ExitEditMode(true);   // 已保存：不回滚，丢弃快照
        }
    }
    public void OnSaveButtonClick()
    {
        TryToSaveBattleDeck();
    }

    /// <summary>点 bag 按钮：有未保存改动先弹确认，确定后再切到背包页。</summary>
    public void TrySwitchToBag()
    {
        if (HasUnsavedChanges)
        {
            popup.Show("退出编辑", "有未保存的改动，退出将丢失。",
                new UI_Popup_Button("取消", null),
                new UI_Popup_Button("退出", () =>
                {
                    ExitEditMode();
                    Canvas_SetActive(false);
                    if (panelBag != null) panelBag.Canvas_SetActive(true);
                }));
            return;
        }
        ExitEditMode();
        Canvas_SetActive(false);
        if (panelBag != null) panelBag.Canvas_SetActive(true);
    }

    /// <summary>点 deck 按钮：从背包页切回卡牌页（背包无编辑态，不弹窗）。</summary>
    public void SwitchFromBagToDeck()
    {
        ExitEditMode();
        Canvas_SetActive(true);
        if (panelBag != null) panelBag.Canvas_SetActive(false);
    }
}
