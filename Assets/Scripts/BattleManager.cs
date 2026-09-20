using System.Collections.Generic;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    public static BattleManager instance;

    public List<GameObject> players = new List<GameObject>();
    public List<GameObject> enemys = new List<GameObject>();

    [SerializeField] private CharacterContainer playerContainer;
    [SerializeField] private CharacterContainer enemyContainer;

    [SerializeField] private TurnOrderItemContainer turnOrderItemContainer;
    [SerializeField] private HandCardItemContainer handCardItemContainer;

    [SerializeField] private Character character_ThisTurn;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }
    private void Start()
    {
        Init();
    }
    public void Init()
    {
        playerContainer.Init(players);
        enemyContainer.Init(enemys);

        turnOrderItemContainer.Init(playerContainer.characters,enemyContainer.characters);
        character_ThisTurn = turnOrderItemContainer.GetFirstCharacter();

        StartTurnOfOwner(character_ThisTurn);
    }
    public void StartTurnOfOwner(Character owner)
    {
        handCardItemContainer.DrawCards(5);

        owner.buff.TickAllStatus(true);
    }
    public void NextTurn()
    {
        character_ThisTurn.buff.TickAllStatus(false);

        turnOrderItemContainer.Refresh_NextTurn();
        character_ThisTurn = turnOrderItemContainer.GetFirstCharacter();

        StartTurnOfOwner(character_ThisTurn);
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
                        receiver.CostManaByCardEffect(applier, effectData);
                        continue;
                    }
            }

        }
    }
}
