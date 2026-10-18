using UnityEngine;

public class GameManager : MonoSingleton<GameManager>
{
    public static GameInputManager Input => mGameInputManager ??= new GameInputManager();
    public static GameInputManager mGameInputManager;

    public static GameSceneManager Scene => mGameSceneManager ??= new GameSceneManager();
    public static GameSceneManager mGameSceneManager;

    public static GameSaveManager Save     => mGameSaveManager ??= new GameSaveManager();
    public static GameSaveManager mGameSaveManager;

    public static GameCharacterManager character => mGameCharacterManager ??= new GameCharacterManager();
    public static GameCharacterManager mGameCharacterManager;

    [Tooltip("全局卡池：id 与 CardItemSO 的唯一索引。DeckRepository 启动时依赖它。")]
    [SerializeField] private CardLibrarySO cardLibrary;

    [Tooltip("首次播种用的卡组种子表（独立资产，不挂 prefab）。")]
    [SerializeField] private DeckSeedSO deckSeed;

    [Tooltip("全局物品池：Id 与 ItemSO 的唯一索引。BagRepository 启动时依赖它。")]
    [SerializeField] private ItemLibrarySO itemLibrary;

    [Tooltip("首次播种用的物品种子表（独立资产，不挂 prefab）。")]
    [SerializeField] private ItemSeedSO itemSeed;

    public static bool IsPaused { get; private set; }

    protected override void Awake()
    {
        base.Awake();

        if (MonoSingleton<GameManager>.instance != this) return;

        DontDestroyOnLoad(this);

        mGameInputManager ??= new GameInputManager();
        mGameSceneManager ??= new GameSceneManager();

        // 顺序不能倒：先把各库绑好，再用长期档重建会话档，最后统一读档
        //（ReadSave 要靠 _library 翻译 id）。
        DeckRepository.Initialize(cardLibrary, deckSeed);
        BagRepository.Initialize(itemLibrary, itemSeed);
        GameSaveManager.BeginSession();
        GameSaveManager.LoadAll();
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
    private void Start()
    {
        InitAll();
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

    private void InitAll()
    {
        character.Init();
    }
}
