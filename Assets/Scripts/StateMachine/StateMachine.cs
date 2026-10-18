using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StateMachine
{
    public IState currentState { get; private set; }
    public bool canChangeState = true;

    public void Initalize(IState state)
    {
        canChangeState = true;
        currentState = state;
        currentState.Enter();
    }
    public void ChangeState(IState state)
    {
        if (canChangeState == false)
            return;

        currentState.Exit();
        currentState = state;
        currentState.Enter();
    }
    public void UpdateActiveState()
    {
        currentState.Update();
    }

    public void SwitchOffStateMachine() => canChangeState = false;
}
