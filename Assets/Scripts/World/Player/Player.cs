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

        if (trigger != null) trigger.OnTargetEnter += OnTargetEnter;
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
    private void OnTargetEnter(GameObject go)
    {
        Enemy enemy = go.GetComponent<Enemy>();
        if (enemy == null) return;

        GameSession.PendingEnemyId = enemy.id;
        GameSession.SetPendingLoot(enemy.Loot != null ? enemy.Loot.GetAllLoot() : null);

        GameSession.SetTeams(
            team != null ? team.members : null,
            enemy.team != null ? enemy.team.members : null);

        GameManager.Scene.ChangeToBattleScene();
    }

    private void OnDrawGizmos()
    {
    }
}
