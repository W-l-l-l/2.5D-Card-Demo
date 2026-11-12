using UnityEngine;

public class Enemy_IdleState : EnemyState
{
    private Character_Patrol patrol;
    public Enemy_IdleState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
        patrol = enemy.patrol;
    }

    public override void Enter()
    {
        base.Enter();
        movement.SetVelocity(Vector2.zero);

        if(patrol.startPatrol == true)
        {
            stateTimer = patrol.patrolTime;

            movement.isArrived = false;
        }
    }

    public override void Exit()
    {
        base.Exit();
    }

    public override void Update()
    {
        base.Update();
        if (!patrol.startPatrol) return;   // 没有巡逻路线就停在原地
        if(stateTimer < 0)
        {
            stateMachine.ChangeState(enemy.patrolState);
        }
    }
}
