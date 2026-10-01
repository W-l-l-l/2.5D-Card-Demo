using UnityEngine;

public class FireBall : MonoBehaviour
{
    private bool initialized = false;

    public float speed;

    private void Update()
    {
        if(initialized)
            transform.Translate(speed * Time.deltaTime,0,0);
    }
    public void Init(Vector2 startPos,Vector2 targetPos,float speed,float lifeTime)
    {
        Vector2 direction = (targetPos - startPos).normalized;

        transform.position = startPos;
        this.speed = speed;
        Invoke(nameof(DestroyBall), lifeTime);
        initialized = true;

        float rotationZ = Mathf.Atan2(direction.y,direction.x);
        transform.rotation = Quaternion.Euler(0,0,rotationZ * Mathf.Rad2Deg);
    }
    private void DestroyBall()
    {
        Destroy(gameObject);
    }
}
