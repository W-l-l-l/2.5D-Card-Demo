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

        handCardItemContainer.DrawCards(5);
    }
    public void NextTurn()
    {
        turnOrderItemContainer.Refresh_NextTurn();
        character_ThisTurn = turnOrderItemContainer.GetFirstCharacter();

        handCardItemContainer.DrawCards(5);
    }
}
