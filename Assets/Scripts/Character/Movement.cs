using UnityEngine;

public class Movement
{
    private Character owner;
    private int facingDir = 1;

    public Movement(Character owner)
    {
        this.owner = owner;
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
}
