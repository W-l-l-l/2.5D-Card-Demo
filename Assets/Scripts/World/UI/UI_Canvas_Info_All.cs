using UnityEngine;
using static UnityEngine.InputSystem.InputAction;

public class UI_Canvas_Info_All : UI_Canvas
{
    [SerializeField] private Character owner;

    private Character_Battle owner_Battle;

    private StateMachine stateMachine;

    private Panel_BagState bagState;
    private Panel_DeckState deckState;
    private Panel_CultivateState cultivateState;
    private Panel_RefineState refineState;

    [Header("背包")]
    [SerializeField] private Inventory inventory;
    [SerializeField] private UI_Panel_Bag panel_Bag;
    [Header("卡组")]
    [SerializeField] private DeckContent deckContent;
    [SerializeField] private UI_Panel_Deck panel_Deck;
    [Header("修炼")]
    [SerializeField] private UI_Panel_Cultivate panel_Cultivate;
    [Header("炼卡")]
    [SerializeField] private UI_Panel_Refine panel_Refine;
    [Space]
    [SerializeField] private UI_Panel_PlayerInfo playerInfo;
    [SerializeField] private UI_Container_Button_Avatar avaters;
    [SerializeField] private UI_Popup popup;

    private InputAction_System input;

    private bool escHooked, infoHooked, rightHooked;

    protected override void Awake()
    {
        base.Awake();
        stateMachine = new StateMachine();

        bagState = new Panel_BagState(stateMachine, panel_Bag);
        deckState = new Panel_DeckState(stateMachine, panel_Deck);
        cultivateState = new Panel_CultivateState(stateMachine, panel_Cultivate);
        refineState = new Panel_RefineState(stateMachine, panel_Refine);
    }

    private void OnEnable()
    {
        EventCenter.ChangeCharacterEvent += OnCharacterChanged;

        input = GameManager.Input.input;

    }
    private void OnDisable()
    {
        EventCenter.ChangeCharacterEvent -= OnCharacterChanged;

        HookEsc(false);      // 对象被禁用或销毁时必须摘钩，否则回调打到已销毁对象
        HookInfo(false);
        HookRight(false);
    }

    // 帧末同步订阅：此时本次按键的所有回调都已发完，避免同一帧被两个界面重复处理
    private void LateUpdate()
    {
        SyncHooks();
    }

    private void SyncHooks()
    {
        if (input == null) { input = GameManager.Input.input; if (input == null) return; }
        HookEsc(isActive);                           // 只在信息界面接管 ESC（世界界面归 Setting）
        HookInfo(!GameManager.IsPaused || isActive); // 世界界面也要听 I
        HookRight(isActive);
    }
    private void HookEsc(bool on)
    {
        if (input == null || escHooked == on) return;
        escHooked = on;
        if (on) input.UI.ESC.performed += OnEscPerformed;
        else    input.UI.ESC.performed -= OnEscPerformed;
    }
    private void HookInfo(bool on)
    {
        if (input == null || infoHooked == on) return;
        infoHooked = on;
        if (on) input.UI.Info.performed += OnInfoPerformed;
        else    input.UI.Info.performed -= OnInfoPerformed;
    }
    private void HookRight(bool on)
    {
        if (input == null || rightHooked == on) return;
        rightHooked = on;
        if (on) input.UI.OnRightClick.performed += OnRightClickPerformed;
        else    input.UI.OnRightClick.performed -= OnRightClickPerformed;
    }
    protected override void Start()
    {
        base.Start();
        if(owner != null) 
            Init(owner);

        avaters.BeChoosenAvatar = avaters.GetFirstAvatarButton();

        stateMachine.Initalize(bagState);

        SyncHooks();
    }
    
    public override void Canvas_SetActive(bool active)
    {
        base.Canvas_SetActive(active);
        if (panel_Deck != null) panel_Deck.ExitEditMode();
    }
    private void OnInfoPerformed(CallbackContext ctx)
    {
        if (UI_Stack.IsBlocked(this)) return;
        SwitchActive_Owner();
    }

    private void OnEscPerformed(CallbackContext ctx)
    {
        if (!UI_Stack.IsTop(this)) return;   // popup on top: let it handle ESC
        SwitchActive_Owner();                          // only hooked while info panel is open
    }

    /// <summary>右键：在加材料模式里退出该模式（设置界面的右键由 UI_Canvas_Setting 自己处理）。</summary>
    private void OnRightClickPerformed(CallbackContext ctx)
    {
        if (!UI_Stack.IsTop(this)) return;

        if (panel_Cultivate != null && panel_Cultivate.AddMaterialMode)
            panel_Cultivate.ExitAddMaterialMode();

        if (panel_Refine != null && (panel_Refine.AddMaterialMode || panel_Refine.AddCardMode))
            panel_Refine.ExitAllModes();
    }

    public void Init(Character owner)
    {
        this.owner = owner;
        avaters.Init(owner);

        // 已由 ChangeCharacterEvent 绑过活实例就不覆盖（Start 可能晚于战斗开场）
        if (owner_Battle != null) return;

        if (owner.team == null || owner.team.members.Count == 0) return;
        GameObject member = owner.team.members[0];
        if (member == null) return;

        Character_Battle cb = member.GetComponent<Character_Battle>();
        if (cb == null) return;

        // team.members 上挂的可能是工程里的预制体资产而非场上实例：先按它绑，
        // 战斗开场后 ChangeCharacterEvent 会换成活实例
        if (!cb.gameObject.scene.IsValid())
            Debug.LogWarning("[Info] owner.team.members[0] 是预制体资产而非场上实例，暂按它绑定");

        OnCharacterChanged(cb);
    }
    /// <summary>取弹窗；Map 场景未复制 Canvas_Popup 时返回 null，调用方需降级。</summary>
    private UI_Popup ResolvePopup()
    {
        if (popup != null) return popup;

        // 跨场景复制会丢引用，这里兜底找一次并缓存；找不到交给调用方降级
        popup = FindFirstObjectByType<UI_Popup>(FindObjectsInactive.Include);
        return popup;
    }

    public void SwitchActive_Owner()
    {
        UI_Popup tip = ResolvePopup();

        // 正在关闭，且编辑中有未保存改动：先弹确认，不立即关闭
        if (tip != null && isActive && panel_Deck != null && panel_Deck.HasUnsavedChanges)
        {
            tip.Show("退出编辑", "有未保存的改动，退出将丢失。",
                new UI_Popup_Button("取消", null),
                new UI_Popup_Button("退出", () =>
                {
                    panel_Deck.ExitEditMode();
                    DoSwitch();
                }));
            return;
        }
        DoSwitch();
    }

    public void TryChangeOwner(Character_Battle c, UI_Button_Avatar source = null)
    {
        UI_Popup tip = ResolvePopup();

        if (c == null) return;

        if (c == owner_Battle)
        {
            // 同一角色：数据无需重建；只把高亮同步过来
            // （BattleManager 等外部广播切人时不会刷左侧高亮）
            if (source != null) source.BeChoosen();
            return;
        }

        if (tip != null && isActive && panel_Deck != null && panel_Deck.HasUnsavedChanges)
        {
            tip.Show("退出编辑", "有未保存的改动，退出将丢失。",
                new UI_Popup_Button("取消", null),
                new UI_Popup_Button("退出", () =>
                {
                    panel_Deck.ExitEditMode();                    // 先用旧 owner 回滚
                    if (source != null) source.BeChoosen();
                    EventCenter.CallChangeCharacterEvent(c);
                }));
            return;
        }

        if (source != null) source.BeChoosen();
        EventCenter.CallChangeCharacterEvent(c);
    }

    /// <summary>真正执行开关面板（含首次打开的 Init）。</summary>
    private void DoSwitch()
    {
        if (isActive == false && owner_Battle != null)
        {
            inventory.Init(owner_Battle);
            deckContent.Init(owner_Battle);
            if (panel_Deck != null) panel_Deck.Init(owner_Battle);
        }
        base.SwitchActive();
    }
    private void OnCharacterChanged(Character_Battle c)
    {
        owner_Battle = c;
        ChangeOwner();

    }
    public void ChangeOwner()
    {
        if (owner_Battle == null) return;
        playerInfo.Init(owner_Battle);
        deckContent.Init(owner_Battle);
        inventory.Init(owner_Battle);
        if (panel_Cultivate != null) panel_Cultivate.Init(owner_Battle);
        if (panel_Refine != null) panel_Refine.Init(owner_Battle);
        if (panel_Deck != null) panel_Deck.Init(owner_Battle);
    }
    public void SwitchToBagPanel()       => SwitchTo(bagState);
    public void SwitchToDeckPanel()      => SwitchTo(deckState);
    public void SwitchToCultivatePanel() => SwitchTo(cultivateState);
    public void SwtichToRefinePanel()    => SwitchTo(refineState);   // 场景绑定的就是这个拼写，勿改

    /// <summary>切页入口：闸门必须先于 ChangeState，确认后重入。</summary>
    private void SwitchTo(PanelState target)
    {
        UI_Popup tip = ResolvePopup();

        if (target is null || ReferenceEquals(target, stateMachine.currentState)) return;

        if (tip != null && stateMachine.currentState is PanelState cur && !cur.CanExit())
        {
            tip.Show("退出编辑", "有未保存的改动，退出将丢失。",
                new UI_Popup_Button("取消", null),
                new UI_Popup_Button("退出", () =>
                {
                    if (panel_Deck != null) panel_Deck.ExitEditMode();   // 落定，让 CanExit() 变 true
                    SwitchTo(target);                                   // 重入，第二次不再阻塞
                }));
            return;
        }

        stateMachine.ChangeState(target);
    }
}

