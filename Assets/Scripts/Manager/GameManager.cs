using UnityEngine;

public class GameManager : MonoSingleton<GameManager>
{
    public static GameInputManager Input => mGameInputManager ??= new GameInputManager();
    public static GameInputManager mGameInputManager;

    public static GameSceneManager Scene => mGameSceneManager ??= new GameSceneManager();
    public static GameSceneManager mGameSceneManager;

    protected override void Awake()
    {
        base.Awake();

        // 副本：base.Awake() 已把自己 Destroy，绝不能再往下覆盖静态字段
        // 否则静态 Input/Scene 会被换成"从未 Enable、且随副本一起销毁"的新实例
        if (MonoSingleton<GameManager>.instance != this) return;

        DontDestroyOnLoad(this);

        mGameInputManager ??= new GameInputManager();
        mGameSceneManager ??= new GameSceneManager();
    }
    private void OnEnable()
    {
        Input.Enable();
    }
    private void OnDisable()
    {
        // 副本销毁时不得关闭全局输入，否则返回世界后 Input 一直是禁用状态（角色无法移动）
        if (MonoSingleton<GameManager>.instance != this) return;

        Input.Disable();
    }
    private void Update()
    {
        Input.OnUpdate();
    }
}
