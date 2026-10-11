using UnityEngine;
using static UnityEngine.InputSystem.InputAction;

public class UI_Canvas_Info_All : UI_Canvas
{
    [SerializeField] private Character owner;

    private Character_Battle owner_Battle;

    [SerializeField] private Inventory inventory;
    [Header("卡组")]
    [SerializeField] private DeckContent deckContent;
    [SerializeField] private UI_Panel_Deck panelDeck;
    [Space]
    [SerializeField] private UI_Panel_PlayerInfo playerInfo;
    [SerializeField] private UI_Container_Button_Avatar avaters;
    [SerializeField] private UI_Popup popup;

    private InputAction_System input;

    private void OnEnable()
    {
        EventCenter.ChangeCharacterEvent += OnCharacterChanged;

        input = GameManager.Input.input;
        if (input != null) input.UI.Info.performed += OnInfoPerformed;
        if (input != null) input.UI.ESC.performed += OnEscPerformed;

    }
    private void OnDisable()
    {
        EventCenter.ChangeCharacterEvent -= OnCharacterChanged;

        if (input != null) input.UI.Info.performed -= OnInfoPerformed;
        if (input != null) input.UI.ESC.performed -= OnEscPerformed;
    }

    public override void Canvas_SetActive(bool active)
    {
        base.Canvas_SetActive(active);
        if (active)
        {
            if (panelDeck != null) panelDeck.ExitEditMode();
            GameManager.Pause();
        }
        else
        {
            if (panelDeck != null) panelDeck.ExitEditMode();
            GameManager.Resume();
        }
    }
    protected override void Start()
    {
        base.Start();
        if(owner != null) 
            Init(owner);

        avaters.BeChoosenAvatar = avaters.GetFirstAvatarButton();

    }
    private void OnInfoPerformed(CallbackContext ctx)
    {
        if (popup != null && popup.isActive) return;
        SwitchActive_Owner();
    }

    private void OnEscPerformed(CallbackContext ctx)
    {
        if (popup != null && popup.isActive) return;   // popup on top: let it handle ESC
        if (!isActive) return;                         // panel closed: ignore
        SwitchActive_Owner();                          // close panel -> Resume()
    }

    public void Init(Character owner)
    {
        this.owner = owner;
        avaters.Init(owner);
        OnCharacterChanged(owner.team.members[0].GetComponent<Character_Battle>());
    }
    public void SwitchActive_Owner()
    {
        // 正在关闭，且编辑中有未保存改动：先弹确认，不立即关闭
        if (isActive && panelDeck != null && panelDeck.HasUnsavedChanges)
        {
            popup.Show("退出编辑", "有未保存的改动，退出将丢失。",
                new UI_Popup_Button("取消", null),
                new UI_Popup_Button("退出", () =>
                {
                    panelDeck.ExitEditMode();
                    DoSwitch();
                }));
            return;
        }
        DoSwitch();
    }
    /// <summary>真正执行开关面板（含首次打开的 Init）。</summary>
    private void DoSwitch()
    {
        if (isActive == false && owner_Battle != null)
        {
            inventory.Init(owner_Battle);
            deckContent.Init(owner_Battle);
            if (panelDeck != null) panelDeck.Init(owner_Battle);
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
        if (panelDeck != null) panelDeck.Init(owner_Battle);
    }
}
