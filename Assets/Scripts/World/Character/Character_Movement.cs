using UnityEngine;

[System.Serializable]
public class Character_Movement
{
    private Character owner;
    private int facingDir = 1;

    public bool isArrived;

    public Character_Movement(Character owner)
    {
        this.owner = owner;
    }

    public void MoveToTarget(Vector2 targetPos,float moveSpeed)
    {
        float dist = Vector2.Distance(owner.transform.position, targetPos);

        Vector2 dir = (targetPos - (Vector2)owner.transform.position).normalized;
        SetVelocity(dir);
    }
    public void SetVelocity(Vector2 velocity)
    {
        SetVelocity(velocity.x, velocity.y);
    }
    public void SetVelocity(float x,float y)
    {
        if (x != 0 || y != 0)
        {
            owner.rb.linearVelocity = new Vector2(x , y) * owner.moveSpeed;
            HandleFlip(x);
        }
        if(x == 0 && y == 0)
        {
            owner.rb.linearVelocity = Vector2.zero;
        }
    }
    private void HandleFlip(float x)
    {
        if(x * facingDir < 0)
        {
            Flip();
        }
    }
    private void Flip()
    {
        owner.transform.Rotate(0,180,0);
        facingDir = -facingDir;
    }

    public void CheckForArrived(Vector2 targetPos)
    {
        if(Vector2.Distance(owner.transform.position, targetPos) < 0.1f)
        {
            isArrived = true;
        }
    }
}
