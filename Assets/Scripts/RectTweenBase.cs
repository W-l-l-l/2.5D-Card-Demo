using System.Collections;
using UnityEngine;

public class RectTweenBase : MonoBehaviour
{
    protected RectTransform rect;

    [SerializeField] protected Vector2 targetPos;
    [SerializeField] protected float targetScale = 1f;

    [Header("动画参数")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float scaleSpeed = 15f;
    [SerializeField] protected float arriveThreshold = 0.1f;
    [SerializeField] protected float scaledThreshold = 0.01f;

    public bool IsArrived { get; protected set; }

    protected IEnumerator moveCo;
    protected IEnumerator scaleCo;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    #region 位置动画
    public void SetTargetPosition(Vector2 pos)
    {
        targetPos = pos;
        if (moveCo != null) StopCoroutine(moveCo);
        moveCo = MoveToTargetPositionCo(pos);
        StartCoroutine(moveCo);
    }

    protected IEnumerator MoveToTargetPositionCo(Vector2 pos)
    {
        while (Vector2.Distance(rect.anchoredPosition, pos) > arriveThreshold)
        {
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, pos, moveSpeed * Time.deltaTime);
            yield return null;
        }
        rect.anchoredPosition = pos;
        moveCo = null;
        CheckAllArrived();
    }
    #endregion

    #region 缩放动画
    public void SetTargetScale(float scale)
    {
        targetScale = scale;
        if (scaleCo != null) StopCoroutine(scaleCo);
        scaleCo = ChangeToTargetScaleCo();
        StartCoroutine(scaleCo);
    }

    protected IEnumerator ChangeToTargetScaleCo()
    {
        while (Mathf.Abs(rect.localScale.x - targetScale) > scaledThreshold)
        {
            float s = Mathf.Lerp(rect.localScale.x, targetScale, scaleSpeed * Time.deltaTime);
            rect.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rect.localScale = new Vector3(targetScale, targetScale, 1f);
        scaleCo = null;
        CheckAllArrived();
    }
    #endregion

    protected void CheckAllArrived()
    {
        bool posDone = moveCo == null;
        bool scaleDone = scaleCo == null;
        IsArrived = posDone && scaleDone;
    }

    public void TeleportToTarget()
    {
        if (moveCo != null) StopCoroutine(moveCo);
        if (scaleCo != null) StopCoroutine(scaleCo);

        moveCo = null;
        scaleCo = null;

        rect.anchoredPosition = targetPos;
        rect.localScale = new Vector3(targetScale, targetScale, 1f);
        IsArrived = true;
    }
}
