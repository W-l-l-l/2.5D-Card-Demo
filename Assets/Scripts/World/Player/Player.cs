using UnityEngine;

public class Player : Character
{
    public Character_InputReader input { get; private set; }
    private Character_CollisionTrigger trigger;

    public Player_IdleState idleState { get; private set; }
    public Player_MoveState moveState { get; private set; }


    protected override void Awake()
    {
        base.Awake();

        input = new Character_InputReader(this);
        trigger = GetComponent<Character_CollisionTrigger>();

        idleState = new Player_IdleState(this, stateMachine, "Idle");
        moveState = new Player_MoveState(this, stateMachine, "Move");

        if (trigger != null)
        {
            trigger.OnTargetEnter += OnTargetEnter;
            trigger.OnTargetEnterOne += OnTargetEnterOne;
        }
    }
    protected override void OnEnable()
    {
        base.OnEnable();

        input.Enable();
    }
    protected override void OnDisable()
    {
        base.OnDisable();

        input.Disable();
    }
    protected override void Start()
    {
        base.Start();

        stateMachine.Initalize(idleState);
    }
    protected override void Update()
    {
        input.OnUpdate();

        base.Update();
    }
    /// <summary>单个目标进入范围: 传送门走这里, 敌人仍走上方的 OnTargetEnter.</summary>
    private void OnTargetEnterOne(GameObject go)
    {
        Portal portal = go.GetComponentInParent<Portal>();
        if (portal == null) return;

        portal.Enter();
    }

    private void OnTargetEnter(GameObject go)
    {
        Enemy enemy = go.GetComponent<Enemy>();
        if (enemy == null) return;

        GameSession.PendingEnemyId = enemy.id;
        GameSession.SetPendingLoot(enemy.Loot != null ? enemy.Loot.GetAllLoot() : null);

        GameSession.SetTeams(
            team != null ? team.members : null,
            enemy.team != null ? enemy.team.members : null);

        WorldCharacterRepository.CaptureAll();   // 进战斗前记住位置，回来才在原地
        GameManager.Scene.ChangeToBattleScene();
    }

    private void OnDrawGizmos()
    {
    }
}
