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
        if (patrol.patrolPoint.Count != 0)
        {
            patrol.patrolIndex = (patrol.patrolIndex + 1) % patrol.patrolPoint.Count;
        }

        enemy.movement.MoveToTarget(patrol.patrolPoint[patrol.patrolIndex].position, enemy.moveSpeed);
    }

    public override void Exit()
    {
        base.Exit();
    }

    public override void Update()
    {
        base.Update();

        movement.CheckForArrived(patrol.patrolPoint[patrol.patrolIndex].position);

        if (movement.isArrived)
        {
            stateMachine.ChangeState(enemy.idleState);
        }
    }
}
