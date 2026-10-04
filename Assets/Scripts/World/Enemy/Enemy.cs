
using UnityEngine;


public class Enemy : Character
{
    public int id;
    public Character_Patrol patrol {  get; private set; }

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
