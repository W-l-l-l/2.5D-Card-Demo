using System.Collections;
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

    [Header("清空卡组")]
    [Tooltip("清空时每张卡的出发间隔（秒）。0 = 同帧全部出发；大于单张飞行时长即为严格串行。")]
    [SerializeField] private float clearStagger = 0.08f;

    [Header("卡牌飞行")]
    [Tooltip("跨面板飞行的时长（秒）。到位时刻固定，与距离无关。建议 0.15 ~ 0.5。")]
    [SerializeField] private float flyDuration = 0.3f;

    /// <summary>清空进行中：防止重复点「清空」起第二条协程。</summary>
    private bool clearing;
    private Coroutine clearCo;

    /// <summary>是否正在逐张清空卡组。</summary>
    public bool IsClearing => clearing;

    [Tooltip("该面板当前展示的角色，由外部（Info_All）注入。")]
    [SerializeField] private Character_Battle owner;

    [Tooltip("卡牌详情层：非编辑模式点卡时打开")]
    [SerializeField] private UI_Panel_CardDetail cardDetail;

    public void Init(Character_Battle character)
    {
        owner = character;
        BindContents();
    }

    /// <summary>绑定两侧卡牌面板：注入回调、互相引用（counterpart）、各自 Init。</summary>
    private void BindContents()
    {
        if (allDeckContent != null)
        {
            allDeckContent.OnDeckChanged = OnCardToggled;
            allDeckContent.OnCardClickedNotify = OnCardClickedNotify;
            allDeckContent.OnBattleCountChanged = RefreshCardNumber;
            allDeckContent.OnCardInspect = OnCardInspectCard;
        }
        if (battleDeckContent != null)
        {
            battleDeckContent.OnDeckChanged = OnCardToggled;
            battleDeckContent.OnCardClickedNotify = OnCardClickedNotify;
            battleDeckContent.OnBattleCountChanged = RefreshCardNumber;
            battleDeckContent.OnCardInspect = OnCardInspectCard;
        }
        // 两侧互相引用：点卡时把卡搬到对侧
        if (battleDeckContent != null) battleDeckContent.counterpart = allDeckContent;
        if (allDeckContent != null) allDeckContent.counterpart = battleDeckContent;

        // 飞行层 = transform.parent（Panel_Info_All）：不在 Mask 子树内，且排在面板之后。
        Transform fly = transform.parent != null ? transform.parent : transform;
        if (battleDeckContent != null) battleDeckContent.flyLayer = fly;
        if (allDeckContent != null) allDeckContent.flyLayer = fly;

        // 飞行时长走同一条注入路径：面板上留唯一可见参数，避免两处序列化不一致。
        if (battleDeckContent != null) battleDeckContent.flyDuration = flyDuration;
        if (allDeckContent != null) allDeckContent.flyDuration = flyDuration;

        if (battleDeckContent != null) battleDeckContent.Init(owner);
        if (allDeckContent != null) allDeckContent.Init(owner);
    }
    public override void EnterCanvas()
    {
        if (owner != null) BindContents();

        Button_Edit.EnterWindow();
        Button_ExitEdit.ExitWindow();
        Button_Clear.ExitWindow();
        Button_Save.ExitWindow();

        if (cardDetail != null) cardDetail.Close();     // 防止上次残留

        base.EnterCanvas();
    }
    public override void ExitCanvas()
    {
        StopClearing();     // 停止清空协程，避免往隐藏面板里飞
        ExitEditMode();
        if (cardDetail != null) cardDetail.Close();     // 离页关掉详情

        base.ExitCanvas();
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

    /// <summary>退出编辑；commit=false 时回滚到进入编辑时的快照。</summary>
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

    /// <summary>非编辑模式点卡：把这张卡交给详情层放大显示。</summary>
    private void OnCardInspectCard(CardItem_Bag_World item)
    {
        if (cardDetail == null || item == null) return;

        CardItemSO so = item.entry != null ? item.entry.so : item.cardItemSO;
        cardDetail.Open(so, item.index);
    }

    /// <summary>刷新「出战数 / 上限」文本；两个面板的通知都接到这里。</summary>
    private void RefreshCardNumber()
    {
        if (battleDeckContent is BattleDeckContent battle) battle.UpdateText_CardNumber();
    }

    /// <summary>点“退出编辑”按钮：有改动先弹确认，无改动直接退出。</summary>
    /// <summary>取弹窗；Map 场景未复制 Canvas_Popup 时返回 null，调用方需降级。</summary>
    private UI_Popup ResolvePopup()
    {
        if (popup != null) return popup;

        // 跨场景复制会丢引用，这里兜底找一次并缓存；找不到交给调用方降级
        popup = FindFirstObjectByType<UI_Popup>(FindObjectsInactive.Include);
        return popup;
    }

    public void OnExitEditButtonClick()
    {
        if (!editMode) return;
        if (!dirty)
        {
            ExitEditMode();
            return;
        }
        UI_Popup tip = ResolvePopup();
        if (tip == null)
        {
            // 场景里没有弹窗：直接退出，不阻断流程
            ExitEditMode();
            return;
        }

        tip.Show("退出编辑", "有未保存的改动，退出将丢失。",
            new UI_Popup_Button("取消", null),
            new UI_Popup_Button("退出", () => ExitEditMode()));
    }

    public void TryToSaveBattleDeck()
    {
        UI_Popup tip = ResolvePopup();
        if (tip == null)
        {
            // 场景里没有弹窗：跳过确认直接保存，保住主功能
            OnSaveConfirmed();
            return;
        }

        tip.Show("保存", "是否保存卡组？",
            new UI_Popup_Button("取消", null),
            new UI_Popup_Button("确定", OnSaveConfirmed));
    }
    /// <summary>保存确认：写盘成功则清 dirty 并自动退出编辑（不弹窗）。</summary>
    private void OnSaveConfirmed()
    {
        if (GameSaveManager.SaveAll())
        {
            dirty = false;
            ExitEditMode(true);   // 已保存：不回滚，丢弃快照
        }
    }
    public void OnSaveButtonClick()
    {
        TryToSaveBattleDeck();
    }

    /// <summary>点「清空」：出战卡逐张飞回牌库（无二次确认，点击瞬间先收尾在飞的卡）。</summary>
    public void OnClearButtonClick()
    {
        if (!editMode || battleDeckContent == null) return;
        if (clearing) return;                       // 已在清空

        // 点击瞬间：把两侧在飞的卡直接传送到目标位置，避免清空流程中把它们销毁。
        battleDeckContent.FinishAllFlights();
        if (allDeckContent != null) allDeckContent.FinishAllFlights();

        if (battleDeckContent.CardCount == 0) return;

        SetCardClicksLocked(true);                  // 清空期间忽略用户点卡
        clearCo = StartCoroutine(CoClearBattleDeck());
    }

    private IEnumerator CoClearBattleDeck()
    {
        clearing = true;

        while (battleDeckContent != null && battleDeckContent.CardCount > 0)
        {
            CardItem_Bag_World card = battleDeckContent.GetCardAt(0);
            if (card == null) break;                        // 防御：不该发生

            // 用清空专用入口：绕过点击锁（用户在清空期间点卡无效），其余链路与点卡一致。
            battleDeckContent.MoveCardForClear(card);

            if (battleDeckContent.GetCardAt(0) == card) break;   // 没能搬走 -> 停，防死循环

            // timeScale 在 Info_All 打开时为 0，必须用 Realtime 版本，否则永不 tick。
            if (clearStagger > 0f) yield return new WaitForSecondsRealtime(clearStagger);
            else yield return null;
        }

        SetCardClicksLocked(false);                 // 解锁点卡
        clearing = false;
        clearCo = null;
    }

    /// <summary>捏断清空协程并复位标志（面板关闭 / 手动中止时调用）。</summary>
    private void StopClearing()
    {
        if (clearCo != null) { StopCoroutine(clearCo); clearCo = null; }
        SetCardClicksLocked(false);                 // 关面板时协程走不到尾部，靠这里解锁
        clearing = false;
    }

    /// <summary>清空期间锁住两侧面板的点卡（忽略用户点击）。</summary>
    private void SetCardClicksLocked(bool locked)
    {
        if (battleDeckContent != null) battleDeckContent.clickLocked = locked;
        if (allDeckContent != null) allDeckContent.clickLocked = locked;
    }
}
