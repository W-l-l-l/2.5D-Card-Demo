using UnityEngine;
using UnityEngine.UI;

public class UI_Panel_Cultivate : UI_Canvas
{
    public bool AddMaterialMode = false;

    [SerializeField] private UI_Panel_CultivateDetail cultivateDetail;
    [SerializeField] private UI_Panel_MaterialBag materialBag;

    [Tooltip("点它进入加材料模式，一般指向 Panel_CultivateDetail/ItemSlot")]
    [SerializeField] private Button itemSlotButton;

    [Tooltip("纳气：消耗左槽材料，把它的五行值加进当前角色的气")]
    [SerializeField] private Button naQiButton;

    [Tooltip("五行气环，一般指向 Panel_CultivateDetail/Container_Bar_Element")]
    [SerializeField] private UI_Container_Bar_Element qiBar;

    [Header("进位飞卡（纯表现，不参与发牌）")]
    [Tooltip("拖 Assets/Prefab/CardItem_Bag_Flying.prefab")]
    [SerializeField] private CardItem_Flying flyingCardPrefab;
    [Tooltip("终点：自己在场景摆一个空节点拖进来，位置随你调")]
    [SerializeField] private RectTransform flyingCardTarget;
    [Tooltip("起点 = 该 bar 顶端再抬高这么多像素")]
    [SerializeField] private float flyingStartOffsetY = 30f;

    private Character_Battle owner;                 // 材料从谁的背包里扣
    private ItemRuntime pending;                    // 左槽里的待用材料，null = 空槽

    private readonly int[] pendingCards = new int[5];   // 槽位 -> 还没发出去的牌数
    private Coroutine unlockCo;                         // 纳气按钮解锁计时

    protected override void Awake()
    {
        base.Awake();

        if (itemSlotButton == null)
        {
            Debug.LogError("[Cultivate] itemSlotButton 未赋值，点 ItemSlot 没反应");
        }
        else
        {
            itemSlotButton.onClick.AddListener(OnItemSlotClicked);
        }

        if (naQiButton == null)
        {
            Debug.LogError("[Cultivate] naQiButton 未赋值，纳气按钮点了没反应");
        }
        else
        {
            naQiButton.onClick.AddListener(OnNaQiClicked);
        }

        if (qiBar == null)
        {
            Debug.LogError("[Cultivate] qiBar 未赋值，气环不会更新");
        }

        if (materialBag != null) materialBag.MaterialPicked += OnMaterialPicked;
    }

    // 进页/离页都复位，避免带着加材料模式回到页面
    public override void EnterCanvas()
    {
        base.EnterCanvas();
        ExitAddMaterialMode();
        FlushPendingCards();                // 进页＝上一轮的序列已结束，欠的牌先补齐
        RefreshQiBar(true);                 // 进页时按真值直接摆好，不播动画
    }
    public override void ExitCanvas()
    {
        base.ExitCanvas();
        ExitAddMaterialMode();
        ReturnPending();                    // 槽里的材料还回背包，不留悬空状态
        UnlockNaQi();                       // 序列随页面结束，欠的牌补齐
    }

    /// <summary>绑角色：材料背包跟着当前角色走。</summary>
    public void Init(Character_Battle character)
    {
        FlushPendingCards();                // 必须在换 owner 之前结算，否则会发给新角色
        owner = character;
        if (materialBag != null) materialBag.Init(character);
        RefreshQiBar(true);                 // 换角色 / 首次打开时重铺气环
    }

    // 左槽点击：空槽进加材料模式，有材料就整份退回背包
    private void OnItemSlotClicked()
    {
        if (pending != null)
        {
            ReturnPending();
            return;
        }
        EnterAddMaterialMode();
    }

    // 右槽点了材料：同种累加，异种先把旧的整份退回去
    private void OnMaterialPicked(ItemRuntime picked)
    {
        if (picked == null || picked.itemSO == null) return;
        if (owner == null || owner.bag == null)
        {
            Debug.LogError("[Cultivate] 没有当前角色背包，材料移不进来");
            return;
        }

        if (pending != null && pending.itemSO != picked.itemSO) ReturnPending();

        owner.bag.RemoveItems(picked.itemSO, 1);        // 移动成功即扣

        if (pending == null) pending = new ItemRuntime(picked.itemSO, 1);
        else pending.Count += 1;

        RefreshView();
        // 不退出加材料模式：背包留着，方便接着点同种累加 / 换异种
    }

    // 左槽里那份材料整份还回背包
    private void ReturnPending()
    {
        if (pending == null) return;

        if (owner != null && owner.bag != null && pending.itemSO != null)
            owner.bag.AddItems(pending.itemSO, pending.Count);
        else
            Debug.LogError("[Cultivate] 没有当前角色背包，材料退不回去");

        pending = null;
        RefreshView();
    }

    // 左槽显示。右槽材料列表的重排由 Character_Bag.Changed 自动触发，这里不再手动 Refresh。
    private void RefreshView()
    {
        if (cultivateDetail != null) cultivateDetail.SetMaterial(pending);
    }

    public void EnterAddMaterialMode()
    {
        if (AddMaterialMode) return;
        AddMaterialMode = true;
        cultivateDetail.EnterMode();
        materialBag.EnterMode();
    }
    public void ExitAddMaterialMode()
    {
        if (!AddMaterialMode) return;
        AddMaterialMode = false;
        cultivateDetail.ExitMode();
        materialBag.ExitMode();
    }

    /// <summary>气环槽位顺序 ＝ 金/木/水/火/土 ＝ ElementType 1..5，与 barTexts 一致。</summary>
    private const int QiBarSlotCount = 5;

    /// <summary>纳气：把左槽那份材料（含份数）的五行值加进当前角色的气，材料全部消耗。</summary>
    private void OnNaQiClicked()
    {
        FlushPendingCards();                // 上一轮没发完的先补齐，额度重置

        if (pending == null || pending.itemSO == null)
        {
            Debug.LogWarning("[Cultivate] 左槽没有材料，纳气无效");
            return;
        }
        if (owner == null || owner.qi == null)
        {
            Debug.LogError("[Cultivate] 没有当前角色的 Character_Qi，纳气失败");
            return;
        }

        ItemSO material = pending.itemSO;
        int count = pending.Count;

        // 材料在移进左槽时就已经从背包扣掉了，这里只做「全部消耗」：清空左槽，不退回
        pending = null;

        int[] carries = owner.qi.NaQi(material, count);

        for (int i = 0; i < pendingCards.Length; i++)
            pendingCards[i] = (carries != null && i < carries.Length) ? carries[i] : 0;

        RefreshView();
        RefreshQiBar(false, carries);
        LockNaQi();                         // 播完之前不许再纳气

        Debug.Log($"[Cultivate] 纳气 {material.itemName} x{count}");
    }

    /// <summary>把当前角色的五行气写进气环。snap = true 时不插值（进页 / 换角色用）。</summary>
    private void RefreshQiBar(bool snap, int[] carries = null)
    {
        if (qiBar == null) return;

        if (owner == null || owner.qi == null)
        {
            Debug.LogError("[Cultivate] 没有当前角色的 Character_Qi，气环无法更新");
            return;
        }

        for (int i = 0; i < QiBarSlotCount; i++)
        {
            UI_Bar_Element bar = qiBar.GetBar(i);
            if (bar == null)
            {
                Debug.LogWarning($"[Cultivate] 气环缺第 {i} 个 bar，槽位 {i} 不更新");
                continue;
            }

            Qi qi = owner.qi.GetQi((ElementType)(i + 1));
            if (qi == null) continue;

            if (snap) bar.Setup(qi.maxValue, qi.currentValue);
            else if (carries != null && i < carries.Length && carries[i] > 0)
            {
                int slot = i;
                bar.ApplyValueWithCarry(qi.maxValue, qi.currentValue, carries[i],
                                        () => GrantOne(slot));   // 每补满一拍发一张
            }
            else bar.ApplyValue(qi.maxValue, qi.currentValue);
        }
    }

    // ------------------------------------------------------------------
    // 进位发牌：一拍一张 + 兜底结算
    // ------------------------------------------------------------------
    /// <summary>某一拍「补满」时发一张。pendingCards 是额度，发完即止，不会多发。</summary>
    private void GrantOne(int slot)
    {
        if (owner == null || owner.qi == null) return;
        if (slot < 0 || slot >= pendingCards.Length || pendingCards[slot] <= 0) return;

        pendingCards[slot]--;
        int granted = owner.qi.GrantCarryCards((ElementType)(slot + 1), 1);
        if (granted > 0) SpawnFlyingCard(slot);      // 满了这一拍才飞，发不出去就不飞
    }

    /// <summary>从该 bar 正上方飞一张卡到 flyingCardTarget。纯表现，字段没配就静默不飞。</summary>
    private void SpawnFlyingCard(int slot)
    {
        if (flyingCardPrefab == null || flyingCardTarget == null) return;
        if (owner == null || owner.qi == null || qiBar == null) return;

        UI_Bar_Element bar = qiBar.GetBar(slot);
        if (bar == null) return;

        RectTransform barRect = bar.transform as RectTransform;
        if (barRect == null) return;

        CardItemSO so = owner.qi.GetElementCard((ElementType)(slot + 1));
        if (so == null) return;

        // 起点取该 bar 上边缘中点的世界坐标：bob 是实时位移，飞出来不会跟 bar 脱节
        Vector3 start = barRect.TransformPoint(
            new Vector3(barRect.rect.center.x, barRect.rect.yMax + flyingStartOffsetY, 0f));

        CardItem_Flying.Play(flyingCardPrefab, so, start, flyingCardTarget.position, null, -1f);
    }

    /// <summary>把还没发出去的牌一次补齐。连点 / 离页 / 换角色 / 序列被打断时必须调。</summary>
    private void FlushPendingCards()
    {
        if (owner == null || owner.qi == null) return;      // 没有角色就不动账，留着下次补

        for (int i = 0; i < pendingCards.Length; i++)
        {
            if (pendingCards[i] <= 0) continue;

            int n = pendingCards[i];
            pendingCards[i] = 0;
            owner.qi.GrantCarryCards((ElementType)(i + 1), n);
        }
    }

    /// <summary>动画期间锁住纳气按钮，按最长的那一行估算解锁时间。</summary>
    private void LockNaQi()
    {
        if (naQiButton == null || qiBar == null) return;

        float longest = 0f;
        for (int i = 0; i < pendingCards.Length; i++)
        {
            if (pendingCards[i] <= 0) continue;

            UI_Bar_Element bar = qiBar.GetBar(i);
            if (bar != null) longest = Mathf.Max(longest, bar.CarryDuration(pendingCards[i]));
        }
        if (longest <= 0f) return;

        naQiButton.interactable = false;
        if (unlockCo != null) StopCoroutine(unlockCo);
        unlockCo = StartCoroutine(UnlockNaQiCo(longest + 0.05f));
    }

    private System.Collections.IEnumerator UnlockNaQiCo(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        unlockCo = null;
        UnlockNaQi();
    }

    /// <summary>解锁按钮并结算剩余额度。正常播完时额度已清零，这里空转。</summary>
    private void UnlockNaQi()
    {
        if (unlockCo != null) { StopCoroutine(unlockCo); unlockCo = null; }
        if (naQiButton != null) naQiButton.interactable = true;

        FlushPendingCards();
    }

    private void OnDisable()
    {
        UnlockNaQi();
    }

}
