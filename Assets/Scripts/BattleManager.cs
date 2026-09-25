using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BattleManager : Singleton<BattleManager>
{
    public List<GameObject> players = new List<GameObject>();
    public List<GameObject> enemys = new List<GameObject>();

    [SerializeField] private CharacterContainer playerContainer;
    [SerializeField] private CharacterContainer enemyContainer;

    [SerializeField] private TurnOrderItemContainer turnOrderItemContainer;
    [SerializeField] private HandCardItemContainer handCardItemContainer;

    public Character character_ThisTurn;

    [SerializeField] public UI_Canvas_Info_All Canvas_Info;

    [SerializeField] private GameObject Button_NextTurn;

    private bool enemyActing;

    protected override void Awake()
    {
        base.Awake();
    }
    private void Start()
    {
        Init();
    }
    public void Init()
    {
        playerContainer.Init(players,true);
        enemyContainer.Init(enemys,false);

        turnOrderItemContainer.Init(playerContainer.characters,enemyContainer.characters);
        character_ThisTurn = turnOrderItemContainer.GetFirstCharacter();

        StartTurnOfOwner(character_ThisTurn);
    }
    public void StartTurnOfOwner(Character owner)
    {
        EventCenter.CallChangeCharacterEvent(owner);

        handCardItemContainer.DrawCards(5);

        owner.buff.TickAllStatus(true);
        turnOrderItemContainer.Refresh_view();

        if (TryEndBattle()) return;

        handCardItemContainer.SetInputEnabled(owner.isPlayer);
        if (!owner.isPlayer) StartCoroutine(EnemyTurnRoutine(owner));
    }
    public void NextTurn()
    {
        if (enemyActing) return;

        character_ThisTurn.buff.TickAllStatus(false);
        turnOrderItemContainer.Refresh_view();

        if (TryEndBattle()) return;

        turnOrderItemContainer.Refresh_NextTurn();
        character_ThisTurn = turnOrderItemContainer.GetFirstCharacter();

        StartTurnOfOwner(character_ThisTurn);
    }
    private IEnumerator EnemyTurnRoutine(Character enemy)
    {
        enemyActing = true;
        Button_NextTurn.SetActive(false);
        yield return new WaitForSeconds(0.6f);

        Character target = playerContainer.characters.FirstOrDefault(c => !c.isDeaded);
        if (target == null) { EndEnemyAction(); yield break; }

        // 阶段 1：手写策略 —— 只打第一张付得起的牌（阶段 2 换成 chooseAction）
        CardItem_Hand card = handCardItemContainer.handCards
            .FirstOrDefault(c => c != null
                              && c.cardRuntime.RuntimeCost <= enemy.mana.currentMana);

        if (card != null)
        {
            yield return card.TryToUseCard_Enemy(target); 
            yield return new WaitForSeconds(0.5f); 
        }

        EndEnemyAction();
    }

    private void EndEnemyAction()
    {
        enemyActing = false;
        handCardItemContainer.owner.cardBag.HandToDiscard();  // 数据：手牌进弃牌区
        handCardItemContainer.ClearHandCard();                // 表现：清空手牌 UI
        handCardItemContainer.SetInputEnabled(true);          // 交还输入权
        Button_NextTurn.SetActive(true);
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
        if (result == BattleResult.PlayerWin)
        {
            Debug.Log("玩家胜利！");
        }
        else if (result == BattleResult.EnemyWin)
        {
            Debug.Log("敌人胜利！");
        }
    }
    public void singleToSingle(Character applier,Character receiver,CardRuntime cardRuntime)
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
                        receiver.TakeDamageByCard(applier, cardRuntime);
                        continue;
                    }
                case EffectType.DamageToSelf:
                    {
                        applier.TakeDamage(effectData.value);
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
                        receiver.HealHp(effectData.value);
                        continue;
                    }
                case EffectType.HealToSelf:
                    {
                        applier.HealHp(effectData.value);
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
