using UnityEngine;

public class GameManager : MonoSingleton<GameManager>
{
    public static GameInputManager Input => mGameInputManager ??= new GameInputManager();
    public static GameInputManager mGameInputManager;

    public static GameSceneManager Scene => mGameSceneManager ??= new GameSceneManager();
    public static GameSceneManager mGameSceneManager;

    public static GameSaveManager Save     => mGameSaveManager ??= new GameSaveManager();
    public static GameSaveManager mGameSaveManager;

    [Tooltip("全局卡池：id 与 CardItemSO 的唯一索引。DeckRepository 启动时依赖它。")]
    [SerializeField] private CardLibrarySO cardLibrary;

    [Tooltip("首次播种用的卡组种子表（独立资产，不挂 prefab）。")]
    [SerializeField] private DeckSeedSO deckSeed;

    public static bool IsPaused { get; private set; }

    protected override void Awake()
    {
        base.Awake();

        if (MonoSingleton<GameManager>.instance != this) return;

        DontDestroyOnLoad(this);

        mGameInputManager ??= new GameInputManager();
        mGameSceneManager ??= new GameSceneManager();

        DeckRepository.Initialize(cardLibrary, deckSeed);
    }
    private void OnEnable()
    {
        Input.Enable();
    }
    private void OnDisable()
    {
        if (MonoSingleton<GameManager>.instance != this) return;

        Input.Disable();
    }
    private void Update()
    {
        Input.OnUpdate();
    }
    public static void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        Time.timeScale = 0f;
        Input.input.Player.Disable();
    }
    public static void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = 1f;
        Input.input.Player.Enable();
    }

}
