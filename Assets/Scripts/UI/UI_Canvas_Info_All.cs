using UnityEngine;
using static UnityEngine.InputSystem.InputAction;

public class UI_Canvas_Info_All : UI_Canvas
{
    [SerializeField] private Character_Battle owner;

    [SerializeField] private Inventory inventory;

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
    private void OnInfoPerformed(CallbackContext ctx) => SwitchActive_Owner();

    public void Init(Character_Battle owner)
    {
        this.owner = owner;
        inventory.Init(owner);
    }
    public void SwitchActive_Owner()
    {
        if (isActive == false)
            inventory.Init(owner);
        base.SwitchActive();
    }
    private void OnCharacterChanged(Character_Battle c)
    {
        owner = c;
        if(isActive)
        {
            Init(owner);
        }
    }
}
