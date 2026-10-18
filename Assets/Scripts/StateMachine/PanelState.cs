using UnityEngine;

public class PanelState : IState
{
    protected UI_Canvas panel;

    public PanelState(StateMachine stateMachine, UI_Canvas panel) : base(stateMachine)
    {
        this.panel = panel;
    }

    /// <summary>Return false to block the switch; the caller asks the user first.</summary>
    public virtual bool CanExit() => true;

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
