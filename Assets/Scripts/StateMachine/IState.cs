using UnityEngine;

public class IState
{
    protected StateMachine stateMachine;
    
    public IState(StateMachine stateMachine)
    {
        this.stateMachine = stateMachine; 
    }
    public virtual void Enter()
    {

    }
    public virtual void Update()
    {

    }
    public virtual void Exit()
    {

    }
}
