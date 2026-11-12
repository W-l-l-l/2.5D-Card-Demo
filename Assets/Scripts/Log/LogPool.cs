using System.Collections;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Serialization;

public class LogPool : MonoSingleton<LogPool>
{
    private ObjectPool<Log> pool;

    // 该字段原名 LogPrefab. 场景 CardBattleScene 里已存有按字段名索引的引用,
    // 改名后不加 FormerlySerializedAs 会静默丢引用. 迁移后请回 Inspector 确认一次.
    [FormerlySerializedAs("LogPrefab")]
    [SerializeField] private Log logPrefab;

    // 出生点参照物, 场景里指向 SingleLogContainer 自身即可.
    // 参照物留空或指向容器自身时, 出生点取容器原点 (0, 0).
    [SerializeField] private RectTransform birthAnchor;

    protected override void Awake()
    {
        base.Awake();

        if (logPrefab == null)
        {
            Debug.LogError("LogContainer: logPrefab 未配置, 无法生成日志");
            return;
        }

        pool = new ObjectPool<Log>(
            createFunc: () => Instantiate(logPrefab, transform),
            actionOnGet: l => l.gameObject.SetActive(true),
            actionOnRelease: l => l.gameObject.SetActive(false),
            actionOnDestroy: l => { if (l != null) Destroy(l.gameObject); },
            collectionCheck: true, defaultCapacity: 8, maxSize: 32);
    }


    private static LogPool cached;

    /// <summary>安全播报：场景里没有 LogPool 时静默跳过，不走 instance 属性（那会自动建空对象）。</summary>
    public static void Show(string desc)
    {
        if (cached == null) cached = FindFirstObjectByType<LogPool>();
        if (cached == null) return;
        cached.AddLog(desc);
    }

    public void AddLog(string desc)
    {
        if (pool == null) return;

        Log l = pool.Get();
        if (l == null) return;      // 对象被外部销毁时, 池内会留下伪 null

        l.Init(ResolveBirthPos(), desc, () => pool.Release(l));
    }

    // 出生点: 取同父级参照物的 anchoredPosition.
    // 参照物留空或为容器自身时, 取容器原点 (0, 0), 与 SingleLog.prefab 的设计位置一致.
    private Vector2 ResolveBirthPos()
    {
        if (birthAnchor == null || birthAnchor == (RectTransform)transform)
        {
            return Vector2.zero;
        }
        return birthAnchor.anchoredPosition;
    }

    protected override void OnDestroy()
    {
        if (pool != null) pool.Clear();
        base.OnDestroy();
    }
}
