using System;
using UnityEngine;

public class Character_InputReader
{
    private Character owner;
    public GameInputManager input => GameManager.Input;
    public Vector2 moveDir;

    public event Action OnClickEvent;

    public Character_InputReader(Character owner)
    {
        this.owner = owner;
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
