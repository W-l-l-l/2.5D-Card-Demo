using UnityEngine;

public abstract class CharacterState : IState
{
    protected string animBoolName;

    protected Animator anim;
    protected Rigidbody2D rb;

    protected float stateTimer;
    protected bool triggerCalled;

    protected CharacterState(StateMachine stateMachine ,string animBoolName) : base(stateMachine)
    {
        this.animBoolName = animBoolName;
    }

    public override void Enter()
    {
        anim.SetBool(animBoolName, true);
        triggerCalled = false;
    }
    public override void Update()
    {
        stateTimer -= Time.deltaTime;
        UpdateAnimationParameters();
    }
    public override void Exit()
    {
        anim.SetBool(animBoolName, false);
    }

    public void AnimationTrigger()
    {
        triggerCalled = true;
    }
    public virtual void UpdateAnimationParameters()
    {

    }
}
