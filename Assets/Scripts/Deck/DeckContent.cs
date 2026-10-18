using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>卡库 / 出战卡组面板的公共基类：取数据、建卡、点击回调、面板间搬运（细节见 MEMORY.md）。</summary>
public class DeckContent : MonoBehaviour
{
    public Character_Battle owner;

    [SerializeField] protected Util_Content Util_Content;

    [SerializeField] protected Transform cardContainer;
    [SerializeField] private GameObject cardItemPrefab;

    /// <summary>对侧面板。由 UI_Panel_Deck 在 Init 时互相注入；未注入时退化为全量刷新。</summary>
    [System.NonSerialized] public DeckContent counterpart;

    /// <summary>飞行层：卡牌飞行期临时挂载点（= Panel_Info_All）。约束见 MEMORY.md。</summary>
    [System.NonSerialized] public Transform flyLayer;

    /// <summary>清空进行中：忽略用户点卡。</summary>
    [System.NonSerialized] public bool clickLocked;

    /// <summary>跨面板飞行时长（秒）；<= 0 退回渐近 Lerp。</summary>
    [System.NonSerialized] public float flyDuration = 0.3f;

    /// <summary>编辑模式：仅在编辑模式下点击卡牌会切换出战状态。</summary>
    private bool editable;

    /// <summary>true = 显示全部卡牌（含出战）；默认 false = 只显示未出战。</summary>
    [SerializeField] private bool showAllCards;

    /// <summary>是否允许悬停弹卡牌 tooltip；炼卡页由 UI_Panel_Refine_CardBag 关掉。</summary>
    [System.NonSerialized] public bool hoverTooltip = true;

    protected readonly List<CardItem> spawned = new List<CardItem>();
    protected readonly List<RectTransform> spawnedRects = new List<RectTransform>();
    /// <summary>与 spawned / spawnedRects 平行，保存每张卡对应的数据条目。</summary>
    protected readonly List<CardEntry> spawnedEntries = new List<CardEntry>();

    /// <summary>角点缓存，复用同一个数组，避免逐帧判定产生 GC。仅 CardFullyInside 使用。</summary>
    private readonly Vector3[] _corners = new Vector3[4];

    /// <summary>一次跨面板飞行的目标信息（供「立即传送到位」使用）。</summary>
    private struct FlightTarget
    {
        public DeckContent dst;
        public Vector3 world;
    }

    /// <summary>在飞的卡 -> 目标面板 + 目标世界坐标；本表非空 = 本面板有卡在飞。</summary>
    private readonly Dictionary<CardItem, FlightTarget> _flights = new Dictionary<CardItem, FlightTarget>();

    /// <summary>本面板对应的角色数据。未 Init 或未播种时返回 null。</summary>
    protected CharacterDeckData Data =>
        owner == null ? null : DeckRepository.Get(owner.characterId);

    /// <summary>本面板要显示的条目列表（基类 = 未出战）。</summary>
    protected virtual IReadOnlyList<CardEntry> GetSource()
    {
        CharacterDeckData d = Data;
        if (d == null) return null;

        if (showAllCards) return d.cards;      // 全部卡牌，不筛 inBattle

        List<CardEntry> list = new List<CardEntry>(d.cards.Count);
        for (int i = 0; i < d.cards.Count; i++)
        {
            CardEntry e = d.cards[i];
            if (e == null) continue;
            if (!e.inBattle) list.Add(e);
        }
        return list;
    }

    /// <summary>设置是否可编辑（仅编辑模式下点击卡牌才生效）。</summary>
    public virtual void SetEditable(bool value)
    {
        editable = value;
    }

    public bool Editable => editable;

    /// <summary>开关悬停 tooltip。必须在 Init / RefreshDeck 之前调用，AddCard 时才读得到。</summary>
    public void SetHoverTooltip(bool value)
    {
        hoverTooltip = value;
    }

    public void Init(Character_Battle character)
    {
        owner = character;

        // 播种：仅当该 characterId 还没有数据时才播种（种子来自 DeckSeedSO）
        if (character != null)
            DeckRepository.GetOrCreate(character.characterId);

        RefreshDeck();
    }

    public void RefreshDeck()
    {
        ClearCards();

        // 出战数可能已变（回滚 / 切角色 / 读档）：先通知，且在早退之前。
        if (OnBattleCountChanged != null) OnBattleCountChanged();

        IReadOnlyList<CardEntry> list = GetSource();
        if (list == null) return;

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == null) continue;
            AddCard(list[i], i);
        }

        if (Util_Content != null) Util_Content.Refresh(spawnedRects);
    }

    /// <summary>非编辑模式点卡：请求查看卡牌详情。由 UI_Panel_Deck 绑定。</summary>
    public System.Action<CardItem_Bag_World> OnCardInspect;

    /// <summary>用户点击一张卡：编辑模式切出战，非编辑模式请求查看详情；clickLocked 期间忽略。</summary>
    public virtual void OnCardClicked(CardItem_Bag_World item)
    {
        if (clickLocked) return;                     // 清空进行中：忽略用户点击

        if (!editable)
        {
            if (OnCardInspect != null) OnCardInspect(item);   // 非编辑模式：看详情
            return;
        }

        HandleCardMove(item);
    }

    /// <summary>清空协程专用入口：绕过点击锁，走与用户点击完全相同的链路。</summary>
    public void MoveCardForClear(CardItem_Bag_World item)
    {
        if (!editable) return;
        HandleCardMove(item);
    }

    /// <summary>「点了一张卡」的实际处理：置 dirty → 翻出战位 → 跨面板搬运。</summary>
    private void HandleCardMove(CardItem_Bag_World item)
    {
        if (item == null || item.entry == null) return;

        // 只要点了卡（编辑模式下）就算有改动，与改前改后是否相同无关
        if (OnCardClickedNotify != null) OnCardClickedNotify();

        CharacterDeckData d = Data;
        if (d == null) return;

        bool changed = d.ToggleBattle(item.entry);
        if (!changed) return;                        // 出战已满等：不移动

        // 增量搬移不走 RefreshDeck，出战数变化必须在这里单独通知。
        if (OnBattleCountChanged != null) OnBattleCountChanged();

        // 增量：该卡搬到对侧；未注入 counterpart 时退化为全量刷新。
        if (counterpart == null)
        {
            if (OnDeckChanged != null) OnDeckChanged();
            return;
        }
        MoveToCounterpart(item);
    }

    // ------------------------------------------------------------------
    // 面板间搬运（路线 Y：就地移动 + 补位滑动）
    // ------------------------------------------------------------------
    /// <summary>把本面板的一张卡搬到对侧面板（流程与约束见 MEMORY.md）。</summary>
    protected void MoveToCounterpart(CardItem_Bag_World item)
    {
        DeckContent dst = counterpart;
        if (dst == null || dst.cardContainer == null) return;

        int i = spawned.IndexOf(item);
        if (i < 0)
        {
            // 正常流程不该走到这里：说明点击回调落在了"非持有该卡"的面板上
            Debug.LogWarning($"[DeckContent] MoveToCounterpart: 卡不在本面板列表中，已忽略（item={item.name}）");
            return;
        }

        RectTransform rt = item.transform as RectTransform;
        if (rt == null) return;

        CardEntry entry = item.entry;

        // 1) 记录移动前的屏幕位置（世界坐标跨父级不变）
        Vector3 worldStart = rt.position;

        // 1b) 停掉该卡仍在跑的补位协程，否则会覆盖 rect、把世界坐标飞行拽歪。
        if (item.tween != null) item.tween.StopMove();

        // 2) 从本面板列表移除
        spawned.RemoveAt(i);
        spawnedRects.RemoveAt(i);
        spawnedEntries.RemoveAt(i);

        // 3) 追加到对侧列表末尾；只登记数据，换父在第 7 步。
        int insertAt = dst.spawned.Count;
        dst.InsertAt(insertAt, item, rt, entry);

        // 4) 先算位置：PrepareLayout 只设 anchor/pivot/scale，不写 anchoredPosition。
        List<Vector2> srcPos = Util_Content != null ? Util_Content.PrepareLayout(spawnedRects) : null;
        List<Vector2> dstPos = dst.Util_Content != null ? dst.Util_Content.PrepareLayout(dst.spawnedRects) : null;

        // 5) 同帧挂进 dst 实测目标世界坐标（手算 TransformPoint 会差一个锚点偏移）。
        Vector3 worldTarget = worldStart;
        int at = dst.spawned.IndexOf(item);
        if (dstPos != null && at >= 0 && at < dstPos.Count)
        {
            rt.SetParent(dst.cardContainer, true);
            rt.anchoredPosition = dstPos[at];
            rt.SetSiblingIndex(at);
            worldTarget = rt.position;          // 权威值，对 anchor / pivot / rect 一律免疫
        }
        // 登记本次飞行：位移结束（或被 FinishAllFlights 强制收尾）时销号。
        _flights[item] = new FlightTarget { dst = dst, world = worldTarget };

        // 6) 两侧其余卡平滑补位；dst 侧跳过入场卡（其位置由第 8 步接管）。
        if (srcPos != null) ApplyPositionsByTween(spawned, spawnedRects, srcPos, null);
        if (dstPos != null) dst.ApplyPositionsByTween(dst.spawned, dst.spawnedRects, dstPos, item);

        // 7) 入场卡转入飞行层：脱离两侧 Mask 的子树，才能横跨两面板之间的空白区。
        Transform fly = flyLayer != null ? flyLayer : dst.cardContainer;
        rt.SetParent(fly, true);                // worldPositionStays=true，视觉不跳
        rt.SetAsLastSibling();                  // 排在两个面板之后 -> 盖在最上
        item.RebindContentNow();                // 重取父级容器（飞行层下为 null，安全）
        item.SetClickHandler(null);             // 飞行期间禁点，防重入
        rt.position = worldStart;               // 倒带回起点

        // 8) 世界坐标飞行；无 tween 时直接落位。
        if (item.tween != null)
        {
            item.tween.OnMoveWorldArrived = () => LandOnDestination(item, dst, rt, worldTarget);
            item.tween.SetTargetWorldPosition(worldTarget, flyDuration);

            // 8b) 飞行途中一旦完全进入目标视口就换回 dst.cardContainer。
            if (isActiveAndEnabled) StartCoroutine(ReparentWhenInsideView(rt, dst, item));
        }
        else
        {
            LandOnDestination(item, dst, rt, worldTarget);
        }

        // 9) 两侧序号重排（卡面显示的编号 = 面板内下标 + 1）
        ReorderIndexes();
        dst.ReorderIndexes();
    }

    /// <summary>飞行结束：把卡挂回目标面板并按当前列表落位。</summary>
    private void LandOnDestination(CardItem_Bag_World item, DeckContent dst, RectTransform rt, Vector3 worldTarget, bool relayout = true)
    {
        if (item == null || dst == null || rt == null) return;

        _flights.Remove(item);                      // 飞行结束销号

        rt.SetParent(dst.cardContainer, true);
        rt.position = worldTarget;                  // 双保险：先落回飞行终点

        int at = dst.spawned.IndexOf(item);
        if (at >= 0) rt.SetSiblingIndex(at);        // 对齐列表下标（Refresh 无参按 transform 顺序排版）

        item.RebindContentNow();                    // 重取 Util_Content / baseScale
        item.SetClickHandler(dst.OnCardClicked);    // 恢复点击，并改绑到新宿主面板

        if (item.tween != null) item.tween.OnMoveWorldArrived = null;

        // 按当前列表重排：飞行途中目标面板若被点走卡，入场卡下标会前移。
        List<Vector2> dstPos = relayout && dst.Util_Content != null ? dst.Util_Content.PrepareLayout(dst.spawnedRects) : null;
        if (dstPos != null) dst.ApplyPositionsByTween(dst.spawned, dst.spawnedRects, dstPos, null);
        // 未重排时退化为按 worldTarget 落位（SetParent(true) 已把卡留在飞行终点）。

        ReorderIndexes();
        dst.ReorderIndexes();
    }

    /// <summary>把所有在飞的卡立即传送到目标位置（不销毁）。</summary>
    public void FinishAllFlights(bool relayout = false)
    {
        if (_flights.Count == 0) return;

        // 先拷贝 key：LandOnDestination 内部会 _flights.Remove，直接遍历 Keys 会抛「集合被修改」。
        List<CardItem> keys = new List<CardItem>(_flights.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            CardItem key = keys[i];
            FlightTarget f;
            if (!_flights.TryGetValue(key, out f)) continue;

            CardItem_Bag_World w = key as CardItem_Bag_World;
            RectTransform rt = key != null ? key.transform as RectTransform : null;
            if (w == null || rt == null)
            {
                _flights.Remove(key);
                continue;
            }

            if (w.tween != null)
            {
                w.tween.StopWorldMove();
                w.tween.OnMoveWorldArrived = null;
            }
            LandOnDestination(w, f.dst, rt, f.world, relayout);
        }
        _flights.Clear();
    }

    /// <summary>把一张卡从本面板列表摘掉（不销毁 GameObject），剩余卡补位。</summary>
    public bool DetachCard(CardItem_Bag_World item)
    {
        if (item == null) return false;

        int i = spawned.IndexOf(item);
        if (i < 0) return false;

        spawned.RemoveAt(i);
        spawnedRects.RemoveAt(i);
        spawnedEntries.RemoveAt(i);

        if (Util_Content != null) Util_Content.Refresh(spawnedRects);   // 剩余卡重排
        ReorderIndexes();
        return true;
    }

    /// <summary>把一张已摘掉的卡放回列表（父级改回 cardContainer），按 entry 在原数据里的位置插入。</summary>
    public void RestoreCard(CardItem_Bag_World item)
    {
        if (item == null || cardContainer == null) return;
        if (spawned.Contains(item)) return;

        RectTransform rt = item.transform as RectTransform;
        if (rt == null) return;

        IReadOnlyList<CardEntry> src = GetSource();
        int at = spawned.Count;
        if (src != null && item.entry != null)
        {
            for (int i = 0; i < src.Count; i++)
            {
                if (!ReferenceEquals(src[i], item.entry)) continue;
                at = i;
                break;
            }
        }

        rt.SetParent(cardContainer, false);
        InsertAt(at, item, rt, item.entry);
        rt.SetSiblingIndex(Mathf.Clamp(at, 0, Mathf.Max(0, cardContainer.childCount - 1)));

        item.RebindContentNow();
        item.SetClickHandler(OnCardClicked);
        item.enabled = true;                       // 恢复悬停 / 点击
        if (item.view != null) item.view.SetIndexVisible(true);   // 回列表恢复编号

        if (Util_Content != null) Util_Content.Refresh(spawnedRects);   // 恢复原缩放 + 重排

        // Refresh 只写 rect，不写 tween 的目标值：残留的缩放/位移协程或 TeleportToTarget
        // 会把刚恢复的位置、缩放拽回槽里的旧值，这里同步一次并停掉协程。
        if (item.tween != null) item.tween.ResetTo(rt.anchoredPosition, 1f, rt.localScale.x);

        ReorderIndexes();
    }

    /// <summary>本面板当前持有的卡数（含正在飞行的卡）。</summary>
    public int CardCount => spawned.Count;

    /// <summary>取本面板第 i 张卡（越界返回 null）。</summary>
    public CardItem_Bag_World GetCardAt(int i)
    {
        if (i < 0 || i >= spawned.Count) return null;
        return spawned[i] as CardItem_Bag_World;
    }

    /// <summary>本面板是否有卡正在跨面板飞行（O(1)，按登记表判定）。</summary>
    public bool HasMovingCard => _flights.Count > 0;

    /// <summary>按列表下标重设每张卡的序号并刷新卡面。</summary>
    protected void ReorderIndexes()
    {
        for (int k = 0; k < spawned.Count; k++)
        {
            CardItem it = spawned[k];
            if (it == null) continue;
            it.index = k;
            // 只刷序号：RefreshAllView 会重置禁用/高亮状态（编辑界面不该被战斗语义影响）
            if (it.view != null) it.view.RefreshIndexText();
        }
    }

    /// <summary>把算好的位置交给各自 tween；skip 与飞行中的卡自动跳过。</summary>
    private void ApplyPositionsByTween(List<CardItem> items, List<RectTransform> rects, List<Vector2> positions, CardItem skip)
    {
        int n = Mathf.Min(Mathf.Min(items.Count, rects.Count), positions.Count);
        for (int k = 0; k < n; k++)
        {
            CardItem it = items[k];
            if (it == null || it == skip) continue;
            // 飞行中的卡一律跳过：两条位置协程同帧抢 rect 会让世界坐标协程永不收敛。
            if (it.tween != null && it.tween.IsWorldMoving) continue;
            if (it.tween != null)
            {
                it.tween.SetTargetPosition(positions[k]);
            }
            else if (rects[k] != null)
            {
                rects[k].anchoredPosition = positions[k];
            }
        }
    }

    /// <summary>飞行中完全进入目标视口后立刻换父回 dst.cardContainer。</summary>
    private IEnumerator ReparentWhenInsideView(RectTransform rt, DeckContent dst, CardItem_Bag_World item)
    {
        RectTransform view = dst.cardContainer != null ? dst.cardContainer.parent as RectTransform : null;
        if (view == null) yield break;      // 取不到视口：退化为“全程留在飞行层”

        while (rt != null && item != null && item.tween != null && item.tween.IsWorldMoving)
        {
            if (CardFullyInside(rt, view))
            {
                rt.SetParent(dst.cardContainer, true);  // 世界位置不变，视觉不跳
                int at = dst.spawned.IndexOf(item);
                if (at >= 0) rt.SetSiblingIndex(at);    // 与列表下标对齐
                item.RebindContentNow();                // 重取 content / baseScale，悬停放大基准才对
                yield break;
            }
            yield return null;
        }
    }

    /// <summary>卡牌 4 个世界角点是否完全落在 area 内（含 0.5px 内缩）。</summary>
    private bool CardFullyInside(RectTransform card, RectTransform area)
    {
        card.GetWorldCorners(_corners);

        float xMin = float.MaxValue, xMax = float.MinValue;
        float yMin = float.MaxValue, yMax = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = area.InverseTransformPoint(_corners[i]);
            if (p.x < xMin) xMin = p.x;
            if (p.x > xMax) xMax = p.x;
            if (p.y < yMin) yMin = p.y;
            if (p.y > yMax) yMax = p.y;
        }

        Rect r = area.rect;
        const float eps = 0.5f;
        return xMin >= r.xMin + eps && xMax <= r.xMax - eps
            && yMin >= r.yMin + eps && yMax <= r.yMax - eps;
    }

    protected void InsertAt(int idx, CardItem_Bag_World item, RectTransform rt, CardEntry entry)
    {
        idx = Mathf.Clamp(idx, 0, spawned.Count);
        spawned.Insert(idx, item);
        spawnedRects.Insert(idx, rt);
        spawnedEntries.Insert(idx, entry);
    }

    /// <summary>出战变动回调。UI_Panel_Deck 注入，用于同时刷新左右两个面板。</summary>
    public System.Action OnDeckChanged;

    /// <summary>卡牌被点击的通知（编辑模式下，无论结果如何都会触发）。UI_Panel_Deck 用它置 dirty。</summary>
    public System.Action OnCardClickedNotify;

    /// <summary>出战数变化时触发（UI_Panel_Deck 注入）。</summary>
    public System.Action OnBattleCountChanged;

    private void AddCard(CardEntry entry, int index)
    {
        if (cardItemPrefab == null || cardContainer == null) return;
        if (entry == null || entry.so == null) return;

        GameObject go = Instantiate(cardItemPrefab, cardContainer);
        if (go == null) return;

        CardItem item = go.GetComponent<CardItem>();
        if (item == null)
        {
            Debug.LogError("[DeckContent] cardItemPrefab 上没有 CardItem 组件，已销毁并跳过");
            Destroy(go);
            return;
        }

        item.Init(new CardRuntime(entry.so), index);

        // 绑定条目 + 点击回调（必须在 Init 之后，BindCard 会重刷 view）
        CardItem_Bag_World world = item as CardItem_Bag_World;
        if (world != null)
        {
            world.entry = entry;
            world.SetClickHandler(this.OnCardClicked);
            world.tooltipEnabled = hoverTooltip;
        }

        if (item.view != null)
        {
            item.view.SetDisable(false);
            item.view.SetHighlight(false);
        }

        spawned.Add(item);
        spawnedRects.Add(go.transform as RectTransform);
        spawnedEntries.Add(entry);
    }

    private void ClearCards()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] == null) continue;
            spawned[i].gameObject.SetActive(false);
            spawned[i].transform.SetParent(null);
            Destroy(spawned[i].gameObject);
        }
        spawned.Clear();
        spawnedRects.Clear();
        spawnedEntries.Clear();
    }
}
