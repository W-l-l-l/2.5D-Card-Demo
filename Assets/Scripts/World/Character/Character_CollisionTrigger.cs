using System;
using System.Collections.Generic;
using UnityEngine;

public class Character_CollisionTrigger : MonoBehaviour
{
    [SerializeField] private LayerMask targetLayer;

    public TriggerType triggerType;

    [SerializeField] private Vector2 offsetPos;
    [Header("矩形")]
    [SerializeField] private Vector2 squareSize;
    [Header("圆形")]
    [SerializeField] private float circleRadius;


    public GameObject detectedTarget;
    public readonly List<GameObject> detectedTargets = new();

    private readonly List<Collider2D> hits = new List<Collider2D>(8);
    private ContactFilter2D filter;

    // ---------- 边沿事件 ----------
    /// <summary>有目标进入范围 (0 -> 非0 的那一帧, 只触发一次)</summary>
    public event Action<GameObject> OnTargetEnter;
    /// <summary>范围内目标全部离开 (非0 -> 0 的那一帧, 只触发一次)</summary>
    public event Action<GameObject> OnTargetExit;
    /// <summary>单个目标刚进入范围（逐目标, 不受最近目标影响）</summary>
    public event Action<GameObject> OnTargetEnterOne;
    /// <summary>单个目标刚离开范围（逐目标）</summary>
    public event Action<GameObject> OnTargetExitOne;

    private bool hadAnyTarget;
    private GameObject lastNearest;

    // 逐目标差分: 每个目标各自进入 / 离开时各抛一次, 不受最近目标影响
    private readonly HashSet<GameObject> prevTargets = new HashSet<GameObject>();
    private readonly List<GameObject> enteredBuffer = new List<GameObject>(8);
    private readonly List<GameObject> exitedBuffer = new List<GameObject>(8);

    private void Awake()
    {
        filter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = targetLayer,
            useTriggers = true,
        };
    }
    private void Update()
    {
        ScanTarget();
    }
    private void ScanTarget()
    {
        detectedTarget = null;
        detectedTargets.Clear();
        filter.layerMask = targetLayer;

        Vector2 center = (Vector2)transform.position + offsetPos;
        int count = triggerType == TriggerType.Square
            ? Physics2D.OverlapBox(center, squareSize, 0f, filter, hits)
            : Physics2D.OverlapCircle(center, circleRadius, filter, hits);

        float nearestSqr = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider2D col = hits[i];

            if (col.gameObject == gameObject) continue;

            GameObject go = col.attachedRigidbody != null
                ? col.attachedRigidbody.gameObject
                : col.gameObject;

            if (detectedTargets.Contains(go)) continue;
            detectedTargets.Add(go);

            float d = ((Vector2)go.transform.position - center).sqrMagnitude;
            if (d < nearestSqr) { nearestSqr = d; detectedTarget = go; }
        }

        NotifyTargetDiffs();
        CheckEdge();
    }

    /// <summary>边沿检测: 只在 从无到有 / 从有到无 各触发一次</summary>
    private void CheckEdge()
    {
        bool hasAny = detectedTargets.Count > 0;

        if (hasAny && !hadAnyTarget)
            OnTargetEnter?.Invoke(detectedTarget);
        else if (!hasAny && hadAnyTarget)
            OnTargetExit?.Invoke(lastNearest);

        if (hasAny) lastNearest = detectedTarget;
        hadAnyTarget = hasAny;
    }

    /// <summary>帧间差分: 新出现的目标抛 Enter, 消失的目标抛 Exit.</summary>
    private void NotifyTargetDiffs()
    {
        enteredBuffer.Clear();
        for (int i = 0; i < detectedTargets.Count; i++)
        {
            GameObject go = detectedTargets[i];
            if (!prevTargets.Contains(go)) enteredBuffer.Add(go);
        }

        exitedBuffer.Clear();
        foreach (GameObject go in prevTargets)
        {
            if (!detectedTargets.Contains(go)) exitedBuffer.Add(go);
        }

        prevTargets.Clear();
        for (int i = 0; i < detectedTargets.Count; i++) prevTargets.Add(detectedTargets[i]);

        for (int i = 0; i < exitedBuffer.Count; i++) OnTargetExitOne?.Invoke(exitedBuffer[i]);
        for (int i = 0; i < enteredBuffer.Count; i++) OnTargetEnterOne?.Invoke(enteredBuffer[i]);
    }

    public void OnDrawGizmos()
    {
        Vector2 centerPos =(Vector2)transform.position + offsetPos;
        switch (triggerType)
        {
            case TriggerType.Square:
                {
                    Gizmos.DrawWireCube(centerPos, squareSize);
                    break;
                }
            case TriggerType.Circle:
                {
                    Gizmos.DrawWireSphere(centerPos, circleRadius);
                    break;
                }
        }
    }
}

public enum TriggerType
{
    Square,
    Circle,
}
