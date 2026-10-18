using UnityEngine;

public class Panel_DeckState : PanelState
{
    private UI_Panel_Deck panel;

    public Panel_DeckState(StateMachine stateMachine, UI_Panel_Deck panel) : base(stateMachine, panel)
    {
        this.panel = panel;
    }

    /// <summary>有未保存的改动时，拦住切换（由调用方弹窗确认）。</summary>
    public override bool CanExit() => !panel.HasUnsavedChanges;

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
