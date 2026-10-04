using UnityEngine;

public class Player_MoveState : PlayerState
{
    public Player_MoveState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
    }

    public override void Exit()
    {
        base.Exit();
    }

    public override void Update()
    {
        base.Update();

        if(input.moveDir == Vector2.zero)
        {
            stateMachine.ChangeState(player.idleState);
        }

        movement.SetVelocity(input.moveDir);

    }
}
