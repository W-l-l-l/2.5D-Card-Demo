using UnityEngine;

public class GameManager : MonoSingleton<GameManager>
{
    public static GameInputManager Input => mGameInputManager;
    public static GameInputManager mGameInputManager;

    public static GameSceneManager Scene => mGameSceneManager;
    public static GameSceneManager mGameSceneManager;

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(this);

        mGameInputManager = new GameInputManager();
        mGameSceneManager = new GameSceneManager();
    }
    private void OnEnable()
    {
        Input.Enable();
    }
    private void OnDisable()
    {
        Input.Disable();
    }
    private void Update()
    {
        Input.OnUpdate();
    }
}
