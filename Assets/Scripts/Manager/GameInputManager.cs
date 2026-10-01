using UnityEngine;
using UnityEngine.InputSystem;

public class GameInputManager : Singleton<GameInputManager>
{
    private InputAction_System _input;
    public InputAction_System input => _input ??= new InputAction_System();
    public Vector2 MouseScreenPos => input.UI.Point.ReadValue<Vector2>();

    public Vector2 playerMovement;

    public void Enable()
    {
        input.Enable();
        input.UI.Info.performed += OnInfoPerformed;
    }
    public void Disable()
    {
        input.UI.Info.performed -= OnInfoPerformed;
        input.Disable();
    }
    public void OnUpdate()
    {
        playerMovement = input.Player.Move.ReadValue<Vector2>();
    }
    private void OnInfoPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        BattleManager.instance.Canvas_Info.SwitchActive_Owner();
    }
}
