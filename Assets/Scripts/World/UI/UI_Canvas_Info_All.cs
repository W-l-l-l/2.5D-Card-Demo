using UnityEngine;
using static UnityEngine.InputSystem.InputAction;

public class UI_Canvas_Info_All : UI_Canvas
{
    [SerializeField] private Character owner;

    private Character_Battle owner_Battle;

    [SerializeField] private Inventory inventory;
    [SerializeField] private DeckContent deckContent;
    [SerializeField] private UI_Panel_PlayerInfo playerInfo;
    [SerializeField] private UI_Container_Button_Avatar avaters;

    private InputAction_System input;

    private void OnEnable()
    {
        EventCenter.ChangeCharacterEvent += OnCharacterChanged;

        input = GameManager.Input.input;
        if (input != null) input.UI.Info.performed += OnInfoPerformed;

    }
    private void OnDisable()
    {
        EventCenter.ChangeCharacterEvent -= OnCharacterChanged;

        if (input != null) input.UI.Info.performed -= OnInfoPerformed;
    }
    protected override void Start()
    {
        base.Start();
        if(owner != null) 
            Init(owner);

        avaters.BeChoosenAvatar = avaters.GetFirstAvatarButton();

    }
    private void OnInfoPerformed(CallbackContext ctx) => SwitchActive_Owner();

    public void Init(Character owner)
    {
        this.owner = owner;
        avaters.Init(owner);
        OnCharacterChanged(owner.team.members[0].GetComponent<Character_Battle>());
    }
    public void SwitchActive_Owner()
    {
        if (isActive == false && owner_Battle != null)
        {
            inventory.Init(owner_Battle);
            deckContent.Init(owner_Battle);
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
    }
}
