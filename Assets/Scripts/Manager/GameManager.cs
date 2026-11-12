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

    [Tooltip("全局物品池：Id 与 ItemSO 的唯一索引。BagRepository 启动时依赖它。")]
    [SerializeField] private ItemLibrarySO itemLibrary;

    [Tooltip("首次播种用的物品种子表（独立资产，不挂 prefab）。")]
    [SerializeField] private ItemSeedSO itemSeed;

    [Tooltip("首次播种用的属性种子表（独立资产，不挂 prefab）。")]
    [SerializeField] private StatSeedSO statSeed;

    [Tooltip("世界角色索引：kindId 与 characterId 到 prefab 的翻译口。")]
    [SerializeField] private WorldCharacterLibrarySO worldLibrary;

    [Tooltip("新游戏的出生表（独立资产，不挂 prefab）。")]
    [SerializeField] private WorldSeedSO worldSeed;

    /// <summary>有界面占着时为 true，由 pauseRefCount 决定。</summary>
    public static bool IsPaused => pauseRefCount > 0;

    // 暂停引用计数：多个界面同时暂停时，最后一个关闭才恢复时间
    private static int pauseRefCount;

    // 是否主实例。base.Awake 会销毁重复实例，但销毁等帧末，期间回调仍会进来
    private bool primary;

    protected override void Awake()
    {
        base.Awake();

        primary = MonoSingleton<GameManager>.instance == this;
        if (!primary) return;

        DontDestroyOnLoad(this);

        mGameInputManager ??= new GameInputManager();
        mGameSceneManager ??= new GameSceneManager();

        // 顺序不能倒：先把各库绑好，再统一读档（ReadSave 要靠 _library 翻译 id）。
        // 临时档由开始界面准备好（新游戏清空 / 读档复制正式档），这里只负责灌内存。
        DeckRepository.Initialize(cardLibrary, deckSeed);
        BagRepository.Initialize(itemLibrary, itemSeed);
        StatRepository.Initialize(statSeed);
        WorldCharacterRepository.Initialize(worldLibrary, worldSeed);
        GameSaveManager.LoadAll();
    }
    private void OnEnable()
    {
        if (!primary) return;

        Input.Enable();
    }
    private void OnDisable()
    {
        if (!primary) return;

        Input.Disable();
    }
    private void Start()
    {
        if (!primary) return;

        InitAll();
    }
    private void Update()
    {
        if (!primary) return;

        Input.OnUpdate();
    }
    /// <summary>暂停一次；与 Resume 成对使用，可叠加。</summary>
    public static void Pause()
    {
        pauseRefCount++;
        ApplyPause();
    }
    /// <summary>恢复一次；计数归零才真正恢复时间。</summary>
    public static void Resume()
    {
        if (pauseRefCount > 0) pauseRefCount--;
        ApplyPause();
    }
    /// <summary>绝对值暂停，供 UI_Stack 同步。</summary>
    public static void SetPaused(bool paused)
    {
        pauseRefCount = paused ? 1 : 0;
        ApplyPause();
    }
    /// <summary>切场景强制清空，避免计数残留把新场景卡住。</summary>
    public static void ResetPause()
    {
        pauseRefCount = 0;
        ApplyPause();
    }
    private static void ApplyPause()
    {
        bool paused = pauseRefCount > 0;
        Time.timeScale = paused ? 0f : 1f;

        if (paused) Input.input.Player.Disable();
        else        Input.input.Player.Enable();
    }

    /// <summary>初始化当前场景里的角色；场景没有角色管理器时什么也不做。</summary>
    private void InitAll()
    {
        GameCharacterManager mgr = FindFirstObjectByType<GameCharacterManager>();
        if (mgr == null) return;

        mgr.Init();
    }
}
