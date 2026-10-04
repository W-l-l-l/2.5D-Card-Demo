using System;
using UnityEngine;

public class Character_VFX : MonoBehaviour
{
    [SerializeField] private GameObject FireBall;
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifeTime = 1.5f;
    public event Action<Vector2> CreateFireBallEvent;
    [SerializeField] private Camera targetCamera;

    public void SpawnFireBall(Vector2 startPos, Vector2 screenPos)
    {
        if (FireBall == null) { Debug.LogWarning("[VFX] FireBall 预制体未赋值"); return; }

        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) { Debug.LogWarning("[VFX] 找不到相机"); return; }

        Vector3 sp = screenPos;
        sp.z = -cam.transform.position.z;              // 正交相机: z 即"到相机的距离"
        Vector2 worldPos = cam.ScreenToWorldPoint(sp);

        float dist = Vector2.Distance(startPos, worldPos);
        float life = lifeTime > 0f ? lifeTime : dist / speed + 0.05f;

        GameObject go = Instantiate(FireBall);         // 不要给父物体, 保持在场景根
        go.GetComponent<FireBall>().Init(startPos, worldPos, speed, life);

        CreateFireBallEvent?.Invoke(worldPos);         // 保留原事件, 给其他人挂钩
    }
}
