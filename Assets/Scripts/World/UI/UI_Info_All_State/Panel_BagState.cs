using UnityEngine;

public class Panel_BagState : PanelState
{
    public Panel_BagState(StateMachine stateMachine, UI_Panel_Bag panel) : base(stateMachine, panel)
    {
    }

    public override void Enter()
    {
        base.Enter();
        panel.EnterCanvas();
    }

    public override void Exit()
    {
        base.Exit();
        panel.ExitCanvas();
    }

    public override void Update()
    {
        base.Update();
    }
}
