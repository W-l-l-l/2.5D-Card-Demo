using UnityEngine;

public class Enemy_PatrolState : EnemyState
{
    private Character_Patrol patrol;
    public Enemy_PatrolState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
        patrol = enemy.patrol;
    }

    public override void Enter()
    {
        base.Enter();
        if (!HasRoute()) return;

        patrol.patrolIndex = (patrol.patrolIndex + 1) % patrol.patrolPoint.Count;

        Transform target = CurrentPoint();
        if (target == null) return;

        enemy.movement.MoveToTarget(target.position, enemy.moveSpeed);
    }

    public override void Exit()
    {
        base.Exit();
    }

    public override void Update()
    {
        base.Update();

        Transform target = CurrentPoint();
        if (target == null) return;

        movement.CheckForArrived(target.position);

        if (movement.isArrived)
        {
            stateMachine.ChangeState(enemy.idleState);
        }
    }

    /// <summary>路线为空时返回 false。</summary>
    private bool HasRoute()
    {
        return patrol != null && patrol.patrolPoint != null && patrol.patrolPoint.Count > 0;
    }

    /// <summary>当前巡逻点；越界或未配置返回 null。</summary>
    private Transform CurrentPoint()
    {
        if (!HasRoute()) return null;

        int index = Mathf.Clamp(patrol.patrolIndex, 0, patrol.patrolPoint.Count - 1);
        return patrol.patrolPoint[index];
    }
}
