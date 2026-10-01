using System;
using UnityEngine;

public class InputReader
{
    private Character owner;
    public GameInputManager input;
    public Vector2 moveDir;

    public event Action OnClickEvent;

    public InputReader(Character owner)
    {
        this.owner = owner;
        input = GameManager.Input;

    }
    public void Enable()
    {
        input.input.Player.OnClick.performed += OnClickPerformed;
    }
    public void Disable()
    {
        input.input.Player.OnClick.performed -= OnClickPerformed;
    }
    public void OnUpdate()
    {
        moveDir = input.playerMovement;
    }
    private void OnClickPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        OnClickEvent?.Invoke();
    }
}
