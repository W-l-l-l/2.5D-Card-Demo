using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem_Hand : CardItem, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private HandCardItemContainer handContainer;

    private bool isDragging;
    public bool isExiting;
    private bool isAutoFlying;

    [Header("跟随时动画")]
    [Range(0.1f, 1f)]
    [SerializeField] private float smallScale;
    [Range(1f, 1.5f)]
    [SerializeField] private float bigScale;
    [SerializeField] private float dividerY;

    private readonly List<Character_Battle> highlighted = new List<Character_Battle>();


    protected override void Awake()
    {
        base.Awake();
        handContainer = GetComponentInParent<HandCardItemContainer>();
    }
    private void Start()
    {
    }
    private void Update()
    {
        if (isDragging)
        {
            FollowMouse();
        }
        else if (isAutoFlying)
        {
            SetSacleByPos(transform.position);
        }
    }
    public void ExitHand()
    {
        //离场动画
        isExiting = true;
        Destroy(gameObject);
    }
    private void ShowTarget()
    {
        Character_Battle applier = handContainer.owner;
        if (applier == null) return;

        List<Character_Battle> candidates = CardTargetRules.GetCandidates(
            cardItemSO.cardTarget, applier, handContainer.playerCharacter, handContainer.enemyCharacter);

        if (SameSet(candidates, highlighted)) return;

        ClearTargetHighlight();
        for (int i = 0; i < candidates.Count; i++)
        {
            candidates[i].BeChoosen();
            highlighted.Add(candidates[i]);
        }
    }
    private void ClearTargetHighlight()
    {
        for (int i = 0; i < highlighted.Count; i++)
            if (highlighted[i] != null) highlighted[i].UnBeChoosen();
        highlighted.Clear();
    }

    private static bool SameSet(List<Character_Battle> a, List<Character_Battle> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
        return true;
    }
    private void FollowMouse()
    {
        Vector2 screenMouse = GameManager.Input.MouseScreenPos;
        RectTransform cardRect = GetComponent<RectTransform>();
        Rect parentRect = handContainer.GetComponent<RectTransform>().rect;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            handContainer.GetComponent<RectTransform>(),
            screenMouse,
            handContainer.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : handContainer.canvas.worldCamera,
            out Vector2 localMousePos
        );
        tween.SetTargetPosition(localMousePos, tween.dragging_MoveSpeed);

        SetSacleByPos(localMousePos);
    }
    private void SetSacleByPos(Vector2 pos)
    {
        if (pos.y < dividerY)
            tween.SetTargetScale(bigScale);
        else if (pos.y > dividerY)
            tween.SetTargetScale(smallScale);

    }

    public void Refresh(Vector2 Pos, int index)
    {
        originalPos = Pos;
        this.index = index;

        view.RefreshAllView();
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isExiting) return;
        if (handContainer.isDragging == false)
        {
            if (handContainer != null) handContainer.SomeItemBeChoosen(index);

            tween.Card_BeChoosen_Tween();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isExiting) return;
        if (handContainer.isDragging == false)
        {
            if (handContainer != null) handContainer.ResetAllCard();
            tween.Card_UnBeChoosen_Tween();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isExiting) return;
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (handContainer.isDragging == false)
            {
                isDragging = true;
                handContainer.isDragging = true;
                tween.SetTargetScale(1.5f);
                UnshowTooltip();
                ShowTarget();
            }
        }
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (handContainer.isDragging == true)
            {
                BackToHand();
            }
        }
    }
    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        TryToUseCard();
    }
    public void BackToHand()
    {
        ClearTargetHighlight();
        isDragging = false;
        handContainer.isDragging = false;
        tween.SetTargetScale(1f);
        tween.SetTargetPosition(originalPos);
        handContainer.ResetAllCard();   // 恢复拖动前被 SomeItemBeChoosen 压小的其余卡牌
    }
    /// <summary>外部强制取消拖拽（如切换自动模式时）：仅对正在拖动的卡生效，避免高亮残留。</summary>
    public void CancelDrag()
    {
        if (!isDragging) return;
        BackToHand();
    }
    public void CardEffected(Character_Battle receiver)
    {
        ClearTargetHighlight();
        handContainer.RemoveCard(this);
        if (handContainer != null) handContainer.ResetAllCard();
        isDragging = false;
        handContainer.isDragging = false;

        BattleManager.instance.singleToSingle(handContainer.owner, receiver, cardRuntime);
    }
    /// <summary>
    /// 自动出牌（玩家与敌方共用）。受体取自卡牌自身 cardTarget 决定的候选池第一位：
    /// SingleAlly / AllAllies / Self -> 己方；SingleEnemy / AllEnemies -> 对方。
    /// </summary>
    public IEnumerator TryToUseCard_Auto()
    {
        if (isExiting) yield break;

        Character_Battle applier = handContainer.owner;
        if (applier == null) yield break;

        List<Character_Battle> pool = CardTargetRules.GetCandidates(
            cardItemSO.cardTarget, applier, handContainer.playerCharacter, handContainer.enemyCharacter);

        if (pool.Count == 0) yield break;                       // 无合法目标：不飞、不弹回

        Character_Battle receiver = pool[0];

        RectTransform parent = (RectTransform)rect.parent;
        Vector2 target = UIRectHelper.GetAnchoredPosToReach(rect, receiver.rect, parent);

        tween.SetTargetPosition(target);
        isAutoFlying = true;

        int guard = 0;
        while (true)
        {
            if (rect == null) { isAutoFlying = false; yield break; }  // 卡牌被中途销毁
            if (Vector2.Distance(rect.anchoredPosition, target) <= 0.5f) break;
            if (++guard > 300) break;                               // 约 5 秒兜底
            yield return null;
        }

        isAutoFlying = false;
        TryToUseCard(receiver);
    }
    public bool TryToUseCard(Character_Battle picked = null)
    {
        if (isExiting) return false;

        Character_Battle applier = handContainer.owner;
        if (applier == null) return false;

        // 眩晕（0028）：抽卡与回灵照常，任何出牌尝试都被拦截，且不扣灵力
        if (applier.buff != null && applier.buff.HasStatus(StatusId.Stun))
        {
            BackToHand();
            Debug.Log($"[Card] {applier.CharacterName} 眩晕中，{cardItemSO.cardName} 无法打出");
            return false;
        }

        if (applier.mana.currentMana < cardRuntime.RuntimeCost)
        {
            BackToHand();
            Debug.LogWarning($"[Card] {applier.CharacterName} 灵力不足，{cardItemSO.cardName} 未打出");
            return false;
        }

        List<Character_Battle> targets = CardTargetRules.Resolve(
            rect, cardItemSO.cardTarget, applier,
            handContainer.playerCharacter, handContainer.enemyCharacter, picked);

        if (targets.Count == 0)
        {
            BackToHand();
            return false;
        }

        for (int i = 0; i < targets.Count; i++) CardEffected(targets[i]);

        applier.CostMana(cardRuntime.RuntimeCost);
        return true;
    }

    private void OnDestroy()
    {
        ClearTargetHighlight();
    }
}
