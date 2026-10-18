using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BattleManager : MonoSingleton<BattleManager>
{
    public List<GameObject> players = new List<GameObject>();
    public List<GameObject> enemys = new List<GameObject>();

    [SerializeField] private CharacterContainer playerContainer;
    [SerializeField] private CharacterContainer enemyContainer;

    [SerializeField] private TurnOrderItemContainer turnOrderItemContainer;
    [SerializeField] private HandCardItemContainer handCardItemContainer;

    public Character_Battle character_ThisTurn;

    [SerializeField] public UI_Canvas_Info_All Canvas_Info;

    [Header("按钮")]
    [SerializeField] private GameObject Button_NextTurn;
    [SerializeField] private GameObject Button_DrawPile;
    [SerializeField] private GameObject Button_DiscardPile;

    [Header("结算时机")]
    [SerializeField] private float endDelayTimeout = 3f;      // 兜底: 血条动画卡住时最多等这么久
    [SerializeField] private float endDelayAfterBar = 0.25f;  // 血条归零后再停一拍, 别一闪而过

    private Coroutine endAnnounceRoutine;

    private bool autoActing;              // 有自动协程正在运行（重入闸门）
    private bool autoMode;                // 玩家侧是否开启自动模式
    private bool autoCancelRequested;     // 软取消：当前这张牌走完后退出自动
    private Coroutine autoRoutine;

    protected override void Awake()
    {
        base.Awake();
    }
    private void OnEnable()
    {
        EventCenter.AutoModeToggleRequestEvent += OnAutoModeToggleRequest;
    }
    private void OnDisable()
    {
        EventCenter.AutoModeToggleRequestEvent -= OnAutoModeToggleRequest;
    }
    private void Start()
    {
        var p = (GameSession.PlayerTeam != null && GameSession.PlayerTeam.Count > 0)
            ? GameSession.PlayerTeam : players;
        var e = (GameSession.EnemyTeam != null && GameSession.EnemyTeam.Count > 0)
            ? GameSession.EnemyTeam : enemys;

        GameSession.CurrentPlayers = p;
        GameSession.CurrentEnemys = e;
        GameSession.ClearTeams();

        Init(p, e);
    }
    public void Init(List<GameObject> players, List<GameObject> enemys)
    {
        this.players = players;
        this.enemys = enemys;

        playerContainer.Init(players,true);
        enemyContainer.Init(enemys,false);

        turnOrderItemContainer.Init(playerContainer.characters,enemyContainer.characters);
        character_ThisTurn = turnOrderItemContainer.GetFirstCharacter();

        StartTurnOfOwner(character_ThisTurn);
    }
    public void StartTurnOfOwner(Character_Battle owner)
    {
        EventCenter.CallChangeCharacterEvent(owner);

        handCardItemContainer.DrawCards(5);

        owner.buff.TickAllStatus(true);
        turnOrderItemContainer.Refresh_view();

        if (TryEndBattle()) return;

        bool auto = !owner.isPlayer || autoMode;   // 敌方恒自动；玩家看自动开关

        handCardItemContainer.SetInputEnabled(!auto);

        if (auto)
        {
            SwitchButtonState(false);
            StartAutoRoutine(owner);
        }
    }
    public void NextTurn()
    {
        if (autoActing) return;

        character_ThisTurn.buff.TickAllStatus(false);
        turnOrderItemContainer.Refresh_view();

        if (TryEndBattle()) return;

        turnOrderItemContainer.Refresh_NextTurn();
        character_ThisTurn = turnOrderItemContainer.GetFirstCharacter();

        StartTurnOfOwner(character_ThisTurn);
    }
    /// <summary>启动自动出牌。重入闸门：上一个协程还在收尾时拒绝启动，
    /// 避免双协程遍历同一批手牌、把同一张牌飞两次。</summary>
    private void StartAutoRoutine(Character_Battle actor)
    {
        if (autoActing || autoRoutine != null) return;
        autoCancelRequested = false;
        autoRoutine = StartCoroutine(AutoTurnRoutine(actor));
    }

    /// <summary>自动出牌协程（玩家与敌方共用）。暂停采用软取消：
    /// 只在"一张牌开始前"与"攻防间隔期"读标志位，当前这张牌的飞行演出必定完整走完。</summary>
    private IEnumerator AutoTurnRoutine(Character_Battle actor)
    {
        autoActing = true;
        autoCancelRequested = false;
        SwitchButtonState(false);                       // 演出期间按钮不可点
        yield return new WaitForSeconds(0.6f);

        CharacterContainer foes = actor.isPlayer ? enemyContainer : playerContainer;
        List<CardItem_Hand> handOrder = new List<CardItem_Hand>(handCardItemContainer.handCards);

        bool cancelled = false;
        foreach (CardItem_Hand card in handOrder)
        {
            if (autoCancelRequested) { cancelled = true; break; }   // 检查点一：下一张牌开始前
            if (card == null || card.isExiting) continue;
            if (card.cardRuntime.RuntimeCost > actor.mana.currentMana) continue;
            if (foes.characters.All(c => c.isDeaded)) break;        // 对手已全灭：不再出牌

            yield return card.TryToUseCard_Auto();                  // 这张牌完整走完（不可中断段）

            if (autoCancelRequested) { cancelled = true; break; }   // 检查点二：间隔期点了暂停
            yield return new WaitForSeconds(0.5f);

            if (CheckBattleResult() != BattleResult.BattleContinue) break;
        }

        autoActing = false;
        autoRoutine = null;
        autoCancelRequested = false;

        if (cancelled)
        {
            ResumePlayerControl(actor);
            // 收尾期间玩家又把自动打开了：立刻重启，避免"按钮亮着但已退出自动"的不一致
            if (autoMode && actor.isPlayer) TryStartAutoForCurrentTurn();
        }
        else
        {
            EndAutoAction(actor);
        }
    }

    /// <summary>暂停自动：交还输入权，留在当前角色回合（不推进回合）。</summary>
    private void ResumePlayerControl(Character_Battle actor)
    {
        handCardItemContainer.SetInputEnabled(true);
        SwitchButtonState(true);
        Debug.Log($"[Auto] 交还 {actor.CharacterName} 的控制权");
    }

    /// <summary>自动开关请求。状态归 BattleManager，翻转后回推事件给按钮刷显示。</summary>
    private void OnAutoModeToggleRequest()
    {
        autoMode = !autoMode;
        EventCenter.CallAutoModeChangedEvent(autoMode);

        if (autoMode)
        {
            TryStartAutoForCurrentTurn();
        }
        else
        {
            // 软取消：仅当确实有自动协程在跑、且跑的是玩家回合时才请求中断
            autoCancelRequested = autoActing && character_ThisTurn != null && character_ThisTurn.isPlayer;
        }
    }

    private void TryStartAutoForCurrentTurn()
    {
        if (autoActing || autoRoutine != null) return;                          // 上一个还在收尾：拒绝重入
        if (character_ThisTurn == null || !character_ThisTurn.isPlayer) return; // 只在玩家回合接管
        if (CheckBattleResult() != BattleResult.BattleContinue) return;         // 战斗已结束

        handCardItemContainer.CancelDrag();     // 玩家可能正拖着一张牌
        handCardItemContainer.SetInputEnabled(false);
        SwitchButtonState(false);
        StartAutoRoutine(character_ThisTurn);
    }

    private void EndAutoAction(Character_Battle actor)
    {
        handCardItemContainer.owner.cardBag.HandToDiscard();  // 数据：手牌进弃牌区
        handCardItemContainer.ClearHandCard();                // 表现：清空手牌 UI
        handCardItemContainer.SetInputEnabled(true);          // 交还输入权
        SwitchButtonState(true);
        NextTurn();                                           // 自动轮转
    }
    private bool TryEndBattle()
    {
        BattleResult result = CheckBattleResult();
        if (result == BattleResult.BattleContinue) return false;
        OnBattleEnd(result);
        return true;
    }
    private void OnBattleEnd(BattleResult result)
    {
        // 输入与按钮立刻锁死, 等待期间玩家不该还能出牌
        handCardItemContainer.SetInputEnabled(false);
        SwitchButtonState(false);

        // 同一帧可能被多处调用(PlayCardEffect / TryEndBattle), 只宣布一次
        if (endAnnounceRoutine != null) return;
        endAnnounceRoutine = StartCoroutine(AnnounceEndRoutine(result));
    }

    /// <summary>等死亡角色的血条降到 0 的动画播完, 再宣布结算。</summary>
    private IEnumerator AnnounceEndRoutine(BattleResult result)
    {
        yield return WaitDeathBarsIdle();

        if (endDelayAfterBar > 0f)
            yield return new WaitForSecondsRealtime(endDelayAfterBar);

        endAnnounceRoutine = null;
        EventCenter.CallBattleEndedEvent(result);
    }

    /// <summary>轮询等待, 带硬兜底: 动画因任何原因不收敛也不会卡住结算。</summary>
    private IEnumerator WaitDeathBarsIdle()
    {
        float elapsed = 0f;
        while (elapsed < endDelayTimeout && AnyDeathBarAnimating())
        {
            elapsed += Time.unscaledDeltaTime;   // 与 UI_Bar 一致, 不吃 timeScale
            yield return null;
        }
    }

    private bool AnyDeathBarAnimating()
        => AnyDeathBarAnimating(playerContainer) || AnyDeathBarAnimating(enemyContainer);

    private static bool AnyDeathBarAnimating(CharacterContainer container)
    {
        if (container == null) return false;

        List<Character_Battle> list = container.characters;
        for (int i = 0; i < list.Count; i++)
        {
            Character_Battle c = list[i];
            if (c == null || !c.isDeaded) continue;
            if (c.health != null && c.health.IsHealthBarAnimating) return true;
        }
        return false;
    }
    private void SwitchButtonState(bool isActive)
    {
        Button_NextTurn.SetActive(isActive);
        Button_DrawPile.SetActive(isActive);
        Button_DiscardPile.SetActive(isActive);
    }
    public void singleToSingle(Character_Battle applier,Character_Battle receiver,CardRuntime cardRuntime)
    {
        CardItemSO cardItemSO = cardRuntime.cardItemSO;
        List<CardEffectData> cardEffectDatas = cardItemSO.effectDatas;

        for(int i = 0; i < cardEffectDatas.Count; i++)
        {
            CardEffectData effectData = cardEffectDatas[i];
            switch (effectData.effectType) 
            {
                case EffectType.DamageToTarget:
                    {
                        receiver.TakeDamageByCard(applier, effectData);
                        continue;
                    }
                case EffectType.DamageToSelf:
                    {
                        applier.TakeDamageByCard(applier, effectData);
                        continue;
                    }
                case EffectType.ApplyStatusToTarget:
                    {
                        receiver.AddBuff(applier, effectData.buffSO,(int)effectData.AddBuffStackCount);
                        continue;
                    }
                case EffectType.ApplyStatusToSelf:
                    {
                        applier.AddBuff(applier,effectData.buffSO, (int)effectData.AddBuffStackCount);
                        continue;
                    }
                case EffectType.CostManaToTarget:
                    {
                        receiver.CostManaByCardEffect(receiver,effectData);
                        continue;
                    }
                case EffectType.CostManaToSelf:
                    {
                        applier.CostManaByCardEffect(applier, effectData);
                        continue;
                    }
                case EffectType.HealToTarget:
                    {
                        receiver.HealByCard(applier, effectData);
                        continue;
                    }
                case EffectType.HealToSelf:
                    {
                        applier.HealByCard(applier, effectData);
                        continue;
                    }
                case EffectType.DrawCard:
                    {
                        handCardItemContainer.DrawCardsToHand((int)effectData.value);
                        continue;
                    }
                //case EffectType.DiscardCard:
                //    {
                //        applier.cardBag.DiscardCard((int)effectData.value);
                //        continue;
                //    }
                case EffectType.AddCardToHand_Self:
                    {
                        handCardItemContainer.CreateCardToHand(effectData.cardRuntime);
                        continue;
                    }
                case EffectType.AddShieldToTarget:
                    {
                        receiver.ShieldByCard(applier, effectData);
                        continue;
                    }
                case EffectType.AddShieldToSelf:
                    {
                        applier.ShieldByCard(applier, effectData);
                        continue;
                    }
                case EffectType.RemoveShieldToTarget:
                    {
                        receiver.ClearShield();
                        continue;
                    }
                case EffectType.RemoveShieldToSelf:
                    {
                        applier.ClearShield();
                        continue;
                    }
                default:
                    Debug.LogWarning($"[Card] {cardItemSO.cardName} 的效果 {effectData.effectType} 尚无实现");
                    break;
            }
        }
        BattleResult result = CheckBattleResult();
        if (result != BattleResult.BattleContinue)
        {
            OnBattleEnd(result);
            return;
        }
    }
    private BattleResult CheckBattleResult()
    {
        bool allPlayerDead = playerContainer.characters.All(c => c.isDeaded);
        bool allEnemyDead = enemyContainer.characters.All(c => c.isDeaded);

        if (allPlayerDead)
        {
            return BattleResult.EnemyWin;
        }
        if (allEnemyDead)
        {
            return BattleResult.PlayerWin;
        }
        return BattleResult.BattleContinue;
    }
}
public enum BattleResult
{
    BattleContinue,
    PlayerWin,
    EnemyWin
}
