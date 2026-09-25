using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class CardItem_Hand : CardItem, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private HandCardItemContainer handContainer;

    private CharacterContainer playerCharacter;
    private CharacterContainer enemyCharacter;

    private bool isDragging;
    public bool isExiting;
    private bool isAuto;

    [Header("跟随时动画")]
    [Range(0.1f, 1f)]
    [SerializeField] private float smallScale;
    [Range(1f, 1.5f)]
    [SerializeField] private float bigScale;
    [SerializeField] private float dividerY;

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
        else if (isAuto)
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
    private void FollowMouse()
    {
        Vector2 screenMouse = GameInputManager.instance.MouseScreenPos;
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

    public override void Init(CardRuntime cardRuntime, int index = 0)
    {
        base.Init(cardRuntime, index);

        playerCharacter = handContainer.playerCharacter;
        enemyCharacter = handContainer.enemyCharacter;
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
    private void BackToHand()
    {
        isDragging = false;
        handContainer.isDragging = false;
        tween.SetTargetScale(1f);
        tween.SetTargetPosition(originalPos);
    }
    public void CardEffected(Character receiver)
    {
        handContainer.RemoveCard(this);
        if (handContainer != null) handContainer.ResetAllCard();
        isDragging = false;
        handContainer.isDragging = false;

        BattleManager.instance.singleToSingle(handContainer.owner, receiver, cardRuntime);
    }
    public IEnumerator TryToUseCard_Enemy(Character receiver)
    {
        if (isExiting) yield break;

        RectTransform parent = (RectTransform)rect.parent;
        Vector2 target = UIRectHelper.GetAnchoredPosToReach(rect, receiver.rect, parent);

        tween.SetTargetPosition(target);
        isAuto = true;

        while (Vector2.Distance(rect.anchoredPosition, target) > 0.5f) yield return null;
        isAuto = false;
        TryToUseCard(receiver);     
    }
    public bool TryToUseCard(Character picked = null)
    {
        if (isExiting) return false;

        Character applier = handContainer.owner;
        if (applier == null) return false;

        // ① 灵力闸（双方共用）
        if (applier.mana.currentMana < cardRuntime.RuntimeCost)
        {
            BackToHand();
            Debug.LogWarning($"[Card] {applier.CharacterName} 灵力不足，{cardItemSO.cardName} 未打出");
            return false;
        }

        // ② 阵营由 isPlayer 反推（不再硬编码）
        CharacterContainer allies = applier.isPlayer ? handContainer.playerCharacter : handContainer.enemyCharacter;
        CharacterContainer foes = applier.isPlayer ? handContainer.enemyCharacter : handContainer.playerCharacter;

        // ③ 目标解析 —— 全函数唯一的分叉点
        List<Character> targets = ResolveTargets(cardItemSO.cardTarget, allies, foes, picked);
        if (targets.Count == 0)
        {
            BackToHand();            // ← 修掉"未命中粘鼠标"
            return false;
        }

        // ④ 先收集后结算（CardEffected 内部会 Destroy 自己）
        for (int i = 0; i < targets.Count; i++) CardEffected(targets[i]);

        applier.CostMana(cardRuntime.RuntimeCost);
        return true;
    }

    private List<Character> ResolveTargets(TargetType type, CharacterContainer allies,
                                           CharacterContainer foes, Character picked)
    {
        var result = new List<Character>();
        bool byAI = picked != null;

        switch (type)
        {
            case TargetType.SingleAlly:
                if (byAI) { if (allies.characters.Contains(picked) && !picked.isDeaded) result.Add(picked); }
                else { FirstOverlapHit(allies, result); }
                break;

            case TargetType.SingleEnemy:
                if (byAI) { if (foes.characters.Contains(picked) && !picked.isDeaded) result.Add(picked); }
                else { FirstOverlapHit(foes, result); }
                break;

            case TargetType.AllAllies:
                if (!byAI && !UIRectHelper.IsRectOverlap(rect, allies.rect)) break;  // 玩家需拖入阵营区
                AddAllAlive(allies, result);
                break;

            case TargetType.AllEnemies:
                if (!byAI && !UIRectHelper.IsRectOverlap(rect, foes.rect)) break;
                AddAllAlive(foes, result);
                break;
        }
        return result;
    }

    private void FirstOverlapHit(CharacterContainer side, List<Character> result)
    {
        for (int i = 0; i < side.rectTransforms.Count; i++)
        {
            if (side.characters[i].isDeaded) continue;
            if (UIRectHelper.IsRectOverlap(rect, side.rectTransforms[i]))
            {
                result.Add(side.characters[i]);
                return;
            }
        }
    }

    private void AddAllAlive(CharacterContainer side, List<Character> result)
    {
        for (int i = 0; i < side.characters.Count; i++)
            if (!side.characters[i].isDeaded) result.Add(side.characters[i]);
    }
}
