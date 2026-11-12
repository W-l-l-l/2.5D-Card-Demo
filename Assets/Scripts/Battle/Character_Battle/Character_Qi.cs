using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Qi
{
    /// <summary>五行气的初始上限。首次建表与脏值兜底都用它。</summary>
    public const float DefaultMaxValue = 1f;

    public ElementType elementType;
    public float maxValue;
    public float currentValue = 0;

    public Qi(ElementType elementType, float maxValue)
    {
        this.elementType = elementType;
        this.maxValue = maxValue;
    }

    /// <summary>加值。气满（currentValue &gt;= maxValue）就进位：扣掉一个上限，上限翻倍。
    /// 返回本次进位的次数（翻了几倍），0 表示没满。</summary>
    public int AddValue(float value)
    {
        if (value <= 0f) return 0;

        // 上限为 0 会让下面的循环减 0 后死循环，先兜住
        if (maxValue <= 0f)
        {
            Debug.LogError($"[Qi] {elementType} 的 maxValue 非法（{maxValue}），已重置为 {DefaultMaxValue}");
            maxValue = DefaultMaxValue;
        }

        currentValue += value;

        int carry = 0;
        while (currentValue >= maxValue)
        {
            currentValue -= maxValue;
            maxValue *= 2f;
            carry++;
        }
        return carry;
    }

    /// <summary>复位到初始状态（上限回初始值、当前值归零）。</summary>
    public void Reset()
    {
        maxValue = DefaultMaxValue;
        currentValue = 0f;
    }
}

/// <summary>
/// 一个角色的五行气。数值真相住在 QiRepository（跨场景、可落盘），本组件只做编排：
/// 加气、把进位换算成基础牌、对外提供读数给气环。
///
/// 本组件住在 prefab 资产上（世界场景 Character_Team.members 直接挂 prefab 资产），
/// 所以[数值绝不放进序列化字段] —— 否则纳一次气就把值烙进 PlayerPrefab.prefab，
/// 而 Play 模式对资产的改动退出后不回滚，值会一局局累积。
/// </summary>
public class Character_Qi : MonoBehaviour
{
    /// <summary>五行基础气卡的卡号区间：《卡池表》0001-0005 依次为 金/木/水/火/土气。</summary>
    private const int BasicElementCardIdFirst = 1;
    private const int BasicElementCardIdLast = 5;

    private Character_Battle owner;

    /// <summary>修炼界面累计生成卡牌次数。运行时数据，不序列化（见类注释的资产污染事故）。</summary>
    [System.NonSerialized] public int cultivateCardCount;

    /// <summary>每张进位卡牌恢复的生命比例（占 maxHp）。</summary>
    private const float CarryHealRatio = 0.1f;

    [Tooltip("五行各一张基础气卡（金/木/水/火/土气）。按卡自身的 elementType 索引，与数组顺序无关")]
    [SerializeField] private CardItemSO[] basicElementCards;

    /// <summary>运行时五行气。只是 QiRepository 那个 List 的引用，不序列化。</summary>
    [SerializeField] private List<Qi> list_Qi;

    private readonly Dictionary<ElementType, Qi> _qiMap = new Dictionary<ElementType, Qi>();
    private readonly Dictionary<ElementType, CardItemSO> _cardMap = new Dictionary<ElementType, CardItemSO>();

    private bool initialized;

    private void Awake()
    {
        owner = GetComponent<Character_Battle>();
    }

    /// <summary>绑角色 + 建索引。可重复调用（幂等）。
    /// 中途失败一律不置 initialized —— 否则索引是空的却记为「已初始化」，
    /// 后面每次加气都只会报一句指错方向的错。</summary>
    public void Init()
    {
        initialized = false;

        if (owner == null) owner = GetComponent<Character_Battle>();

        if (owner == null)
        {
            Debug.LogError("[Qi] 同物体上没有 Character_Battle，气无法绑定到角色");
            return;
        }
        if (owner.characterId == 0)
        {
            Debug.LogError("[Qi] characterId 为 0（未在 Inspector 手填），气会与别的角色串号，请补上");
            return;
        }

        list_Qi = QiRepository.GetOrCreate(owner.characterId);

        if (list_Qi == null || list_Qi.Count == 0)
        {
            Debug.LogError($"[Qi] 角色 {owner.characterId} 从 QiRepository 拿到的是空气表（0 行），五行全部不可用");
            return;
        }

        BuildQiMap();

        if (_qiMap.Count == 0)
        {
            Debug.LogError($"[Qi] 角色 {owner.characterId} 的气索引建出来是空的（源表 {list_Qi.Count} 行），加气会全部失败");
            return;
        }

        BuildCardMap();
        initialized = true;
    }

    /// <summary>取某一行气，没有则返回 null。</summary>
    public Qi GetQi(ElementType elementType)
    {
        EnsureInit();
        return _qiMap.TryGetValue(elementType, out Qi qi) ? qi : null;
    }

    /// <summary>Read-only: the basic card that a carry of this element would grant.
    /// Presentation only -- the grant path never goes through this.</summary>
    public CardItemSO GetElementCard(ElementType elementType)
    {
        EnsureInit();
        return _cardMap.TryGetValue(elementType, out CardItemSO card) ? card : null;
    }

    /// <summary>给某一行气加值；满了就进位，并按进位次数把该元素的基础牌加进[非出战]牌库。</summary>
    public int AddQi(ElementType elementType, float value)
    {
        if (value <= 0f) return 0;

        EnsureInit();

        if (elementType == ElementType.Empty)
        {
            Debug.LogWarning("[Qi] 元素为 Empty，本次加气忽略");
            return 0;
        }
        if (!_qiMap.TryGetValue(elementType, out Qi qi))
        {
            if (_qiMap.Count == 0)
            {
                Debug.LogError($"[Qi] 角色 {owner.characterId} 的气索引是空的（Init 没成功），" +
                               $"{elementType} 加不进去 —— 先看上面有没有别条 [Qi] 报错");
            }
            else
            {
                Debug.LogError($"[Qi] 角色 {owner.characterId} 没有 {elementType} 这一行气" +
                               $"（索引里现有 {_qiMap.Count} 行），本次加气失败");
            }
            return 0;
        }

        // 只算进位；发牌改由表现层在气环「补满」那一拍调 GrantCarryCards，这里不再自动加牌
        return qi.AddValue(value);
    }

    /// <summary>把某行的基础牌发进[非出战]牌库，返回实际发了几张。
    /// ⚠️ 由表现层在气环「补满」那一拍调用；AddQi/NaQi 已不再自动发牌。</summary>
    public int GrantCarryCards(ElementType elementType, int count)
    {
        if (count <= 0) return 0;

        EnsureInit();
        return AddCardByQi(elementType, count);
    }

    /// <summary>纳气：把一份材料里的五行值按份数加进各行的气。
    /// 材料五行全 0 也照常走完（材料消耗由调用方负责），本方法只管加值。</summary>
    public int[] NaQi(ItemSO item, int count)
    {
        if (item == null)
        {
            Debug.LogWarning("[Qi] 纳气材料为空，忽略");
            return new int[5];
        }
        if (count <= 0)
        {
            Debug.LogWarning($"[Qi] 纳气份数 {count} 不合法，忽略");
            return new int[5];
        }

        // 索引 = (int)ElementType - 1（金/木/水/火/土 = 0..4），0 表示该行没进位
        int[] carries = new int[5];
        carries[0] = AddQi(ElementType.Metal, item.element_Metal * count);
        carries[1] = AddQi(ElementType.Wood, item.element_Wood * count);
        carries[2] = AddQi(ElementType.Water, item.element_Water * count);
        carries[3] = AddQi(ElementType.Fire, item.element_Fire * count);
        carries[4] = AddQi(ElementType.Earth, item.element_Earth * count);

        return carries;
    }

    /// <summary>气进位 -> 把该元素的基础牌加进本角色的[非出战]牌库。</summary>
    private int AddCardByQi(ElementType elementType, int count)
    {
        if (count <= 0) return 0;

        if (!_cardMap.TryGetValue(elementType, out CardItemSO card) || card == null)
        {
            Debug.LogError($"[Qi] 角色 {owner.characterId} 没配 {elementType} 的基础气卡，本次 {count} 次进位作废");
            return 0;
        }

        CharacterDeckData data = DeckRepository.GetOrCreate(owner.characterId);
        if (data == null)
        {
            Debug.LogError($"[Qi] 角色 {owner.characterId} 的卡组数据缺失，基础牌加不进牌库");
            return 0;
        }

        for (int i = 0; i < count; i++)
        {
            if (data.AddCard(card) == null) continue;

            cultivateCardCount++;
            HealByCarry();          // 每张牌各回一次 10%
        }

        return count;
    }

    /// <summary>气满生成一张卡牌时恢复 10% 生命。血量真值在 StatRepository，面板读的是组件字段。</summary>
    private void HealByCarry()
    {
        if (owner == null || owner.characterId == 0) return;

        CharacterStatSave stat = StatRepository.GetOrCreate(owner.characterId);
        if (stat == null || stat.maxHp <= 0f) return;

        float maxHp = stat.maxHp;
        float cur = stat.currentHealth <= 0f ? maxHp : stat.currentHealth;   // 0 = 旧档/未播种 = 满血

        StatRepository.SetHealth(owner.characterId, cur + maxHp * CarryHealRatio);

        // 面板 Refresh() 读的是组件字段: 先同步再广播, 否则血条不动
        if (owner.health == null) return;

        owner.health.currentHealth = stat.currentHealth;      // SetHealth 已夹到 [1, maxHp]
        EventCenter.CallCharacterHealthChangedEvent(owner);
    }

    /// <summary>Awake / Character_Battle.Init 未必跑过（世界场景挂的是 prefab 资产），用前自补一次。
    /// 不能只看 initialized 这个闩：QiRepository.ReadSave 会整体换掉 List&lt;Qi&gt; 与里面的 Qi，
    /// 组件若还攥着旧实例，就会「纳气打进孤儿、写盘写的却是新表」而毫无提示。
    /// 所以每次都比对：索引非空 + list_Qi 仍是 Repository 当前持有的那个实例。</summary>
    private void EnsureInit()
    {
        if (initialized
            && _qiMap.Count > 0
            && owner != null
            && ReferenceEquals(list_Qi, QiRepository.Get(owner.characterId)))
        {
            return;
        }

        Init();
    }

    /// <summary>按 elementType 建「元素 -> 气」索引，跳过 Empty 与重复项。</summary>
    private void BuildQiMap()
    {
        _qiMap.Clear();

        if (list_Qi == null)
        {
            Debug.LogError($"[Qi] 角色 {owner.characterId} 的气表为空，五行全部不可用");
            return;
        }

        for (int i = 0; i < list_Qi.Count; i++)
        {
            Qi qi = list_Qi[i];
            if (qi == null)
            {
                Debug.LogWarning($"[Qi] 角色 {owner.characterId} 的气表第 {i} 条为空，已跳过");
                continue;
            }
            if (qi.elementType == ElementType.Empty)
            {
                Debug.LogWarning($"[Qi] 角色 {owner.characterId} 的气表第 {i} 条是 Empty，已跳过");
                continue;
            }
            if (_qiMap.ContainsKey(qi.elementType))
            {
                Debug.LogWarning($"[Qi] 角色 {owner.characterId} 的气表里 {qi.elementType} 重复，保留第一条");
                continue;
            }
            _qiMap.Add(qi.elementType, qi);
        }
    }

    /// <summary>按卡自身的 elementType 建「元素 -> 基础牌」索引，并逐个点名缺失的五行。</summary>
    private void BuildCardMap()
    {
        _cardMap.Clear();

        if (basicElementCards == null || basicElementCards.Length == 0)
        {
            Debug.LogError($"[Qi] 角色 {owner.characterId} 的 basicElementCards 为空，进位不会发牌");
        }
        else
        {
            for (int i = 0; i < basicElementCards.Length; i++)
            {
                CardItemSO so = basicElementCards[i];
                if (so == null)
                {
                    Debug.LogWarning($"[Qi] 角色 {owner.characterId} 的 basicElementCards[{i}] 为空");
                    continue;
                }
                if (so.elementType == ElementType.Empty)
                {
                    Debug.LogError($"[Qi] 角色 {owner.characterId} 的 basicElementCards[{i}]（{so.cardName}）五行是 Empty");
                    continue;
                }
                if (_cardMap.ContainsKey(so.elementType))
                {
                    Debug.LogError($"[Qi] 角色 {owner.characterId} 的 basicElementCards 里 {so.elementType} 重复" +
                                   $"（{so.cardName}），保留第一条");
                    continue;
                }
                _cardMap.Add(so.elementType, so);
            }
        }

        // 五行缺一就会有元素永远发不出牌，这里逐个点名，别让它静默
        foreach (KeyValuePair<ElementType, Qi> kv in _qiMap)
        {
            if (!_cardMap.ContainsKey(kv.Key))
                Debug.LogError($"[Qi] 角色 {owner.characterId} 缺 {kv.Key} 的基础气卡，该元素进位将作废");
        }
    }

    /// <summary>编辑期一键重填：从 CardLibrary.asset 按卡号 0001-0005 取五行基础气卡，按五行顺序摆进槽位。</summary>
    [ContextMenu("Set Basic Element Cards")]
    private void SetBasicElementCards()
    {
#if UNITY_EDITOR
        const string LibraryPath = "Assets/Data/CardLibrary.asset";

        CardLibrarySO library = UnityEditor.AssetDatabase.LoadAssetAtPath<CardLibrarySO>(LibraryPath);
        if (library == null)
        {
            Debug.LogError($"[Qi] 找不到 {LibraryPath}，基础气卡填不了");
            return;
        }

        CardItemSO[] found = new CardItemSO[5];     // 下标 = (int)elementType - 1
        for (int i = 0; i < library.cards.Count; i++)
        {
            CardItemSO so = library.cards[i];
            if (so == null) continue;
            if (so.id < BasicElementCardIdFirst || so.id > BasicElementCardIdLast) continue;

            int index = (int)so.elementType - 1;
            if (index < 0 || index >= found.Length)
            {
                Debug.LogError($"[Qi] 卡号 {so.id}（{so.cardName}）的五行 {so.elementType} 超出气环槽位，已跳过");
                continue;
            }
            if (found[index] != null && found[index].id <= so.id) continue;
            found[index] = so;
        }

        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] == null)
                Debug.LogError($"[Qi] 卡池里找不到卡号 {BasicElementCardIdFirst + i} 的基础气卡，槽位 {i} 留空");
        }

        basicElementCards = found;
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log("[Qi] 基础气卡已按五行重填（金/木/水/火/土），记得保存 prefab");
#endif
    }
}
