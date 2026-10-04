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
    }
    public void Disable()
    {
        input.Disable();
    }
    public void OnUpdate()
    {
        playerMovement = input.Player.Move.ReadValue<Vector2>();
    }
}
