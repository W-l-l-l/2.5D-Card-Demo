using UnityEngine;

public class GameInputManager : Singleton<GameInputManager>
{
    private InputAction_System _input;
    public InputAction_System input => _input ??= new InputAction_System();
    public Vector2 MouseScreenPos;

    protected override void Awake()
    {
        base.Awake();

        //input = new InputAction_System();
    }
    private void OnEnable()
    {
        input.Enable();
        input.UI.Info.performed += OnInfoPerformed;
    }
    private void OnDisable()
    {
        input.UI.Info.performed -= OnInfoPerformed;
        input.Disable();
    }
    private void Update()
    {
        MouseScreenPos = input.UI.Point.ReadValue<Vector2>();
    }
    private void OnInfoPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        BattleManager.instance.Canvas_Info.SwitchActive_Owner();
    }
}
