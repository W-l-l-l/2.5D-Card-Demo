using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// 伤害数字池. 挂在角色 Prefab 上, 每个角色一个池, 生成物作为该角色的子物体.
/// 刻意不继承 Singleton: 多角色各持一个池, 单例会导致后者把前者 Destroy.
/// </summary>
public class DamageNumberPool : MonoBehaviour
{
    [SerializeField] private DamageNumber damageNumberPrefab;

    [Header("出生点")]
    [SerializeField] private float headOffset = 40f;

    [Header("同目标连续跳字时的错位")]
    [SerializeField] private float stackInterval = 0.25f;
    [SerializeField] private float stackOffsetY = 34f;
    [SerializeField] private int maxStackIndex = 4;

    private ObjectPool<DamageNumber> pool;
    private float lastSpawnTime = -99f;
    private int stackIndex;

    private void Awake()
    {
        if (damageNumberPrefab == null)
        {
            Debug.LogError("DamageNumberPool: damageNumberPrefab 未配置, 无法生成伤害数字");
            return;
        }

        // 生成物挂到角色的父级(角色容器)而不是角色自身:
        // 角色被选中时 Character_Tween 会改 localScale(1 <-> 1.2) 和 CanvasGroup.alpha(0.6 <-> 1),
        // 挂在角色下会让同一段伤害数字在不同角色身上大小、亮度不一致.
        Transform poolParent = transform.parent != null ? transform.parent : transform;

        pool = new ObjectPool<DamageNumber>(
            createFunc: () => Instantiate(damageNumberPrefab, poolParent),
            actionOnGet: d => d.gameObject.SetActive(true),
            actionOnRelease: d => d.gameObject.SetActive(false),
            actionOnDestroy: d => { if (d != null) Destroy(d.gameObject); },
            collectionCheck: true, defaultCapacity: 8, maxSize: 32);
    }

    /// <summary>
    /// target 传受伤角色自身的 RectTransform, 数字会生成在它头顶上方.
    /// </summary>
    public void Pop(RectTransform target, string content, Color color, float scale = 1f)
    {
        if (pool == null || target == null) return;

        Vector3 world = target.TransformPoint(new Vector3(0f, target.rect.height * 0.5f + headOffset, 0f));
        world += (Vector3)ResolveStackOffset();

        DamageNumber number = pool.Get();
        if (number == null) return;     // 对象被外部销毁时, 池内会留下伪 null

        number.Init(world, content, color, scale, () => pool.Release(number));
    }

    // 同一目标在极短时间内连续跳字时, 依次向上错开, 避免完全重叠
    private Vector2 ResolveStackOffset()
    {
        float now = Time.unscaledTime;
        if (now - lastSpawnTime <= stackInterval)
        {
            stackIndex = Mathf.Min(stackIndex + 1, maxStackIndex);
        }
        else
        {
            stackIndex = 0;
        }
        lastSpawnTime = now;

        if (stackIndex == 0) return Vector2.zero;
        return new Vector2(Random.Range(-18f, 18f), stackOffsetY * stackIndex);
    }

    private void OnDestroy()
    {
        if (pool != null) pool.Clear();
    }
}
