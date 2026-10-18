
using UnityEngine;


public class Enemy : Character
{
    public int id;
    public Character_Patrol patrol {  get; private set; }

    [SerializeField] private Character_Loot loot;

    /// <summary>本敌人的战利品。Player 在进战斗前取走并拷进 GameSession。</summary>
    public Character_Loot Loot => loot;

    public Enemy_IdleState idleState {  get; private set; }
    public Enemy_PatrolState patrolState { get; private set; }

    protected override void Awake()
    {
        if (GameSession.IsDefeated(id)) 
        {
            // Destroy 帧末才生效，本帧 Physics2D.Overlap* 仍会返回它的 Collider2D，
            // 会导致返回世界后立刻又触发战斗；必须改用 SetActive(false) 立即摘掉碰撞体
            gameObject.SetActive(false);
            return; 
        }

        base.Awake();

        patrol = GetComponent<Character_Patrol>();
        if (loot == null) loot = new Character_Loot();   // 有值就用 Inspector 配的，不能 new 覆盖

        idleState = new Enemy_IdleState(this, stateMachine, "Idle");
        patrolState = new Enemy_PatrolState(this, stateMachine, "Move");
    }
    protected override void OnEnable()
    {
        base.OnEnable();
    }
    protected override void OnDisable()
    {
        base.OnDisable();
    }
    protected override void Start()
    {
        base.Start();

        stateMachine.Initalize(idleState);
    }
    protected override void Update()
    {
        base.Update();
    }
}
