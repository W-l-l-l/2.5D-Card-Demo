using UnityEngine;

public class GameInputManager : MonoBehaviour
{
    public static GameInputManager instance;

    private InputAction_System input;

    public Vector2 MouseScreenPos;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        input = new InputAction_System();
    }
    private void OnEnable()
    {
        input.Enable();
    }
    private void OnDisable()
    {
        input.Disable();
    }
    private void Update()
    {
        MouseScreenPos = input.UI.Point.ReadValue<Vector2>();
    }
}
