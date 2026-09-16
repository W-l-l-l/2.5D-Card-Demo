using System.Collections;
using UnityEngine;
public class RectTweenBase : MonoBehaviour
{
    protected RectTransform rect;
    [SerializeField] protected Vector2 targetPos;
    [SerializeField] protected float targetScale = 1f;
    [SerializeField] protected float targetAlpha = 1f;
    [Header("动画参数")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float scaleSpeed = 15f;
    [SerializeField] protected float alphaSpeed = 8f;
    [SerializeField] protected float arriveThreshold = 0.1f;
    [SerializeField] protected float scaledThreshold = 0.01f;
    [SerializeField] protected float alphaThreshold = 0.01f;

    public bool IsArrived { get; protected set; }
    protected IEnumerator moveCo;
    protected IEnumerator scaleCo;
    protected IEnumerator alphaCo;
    protected IEnumerator alphaPingPongCo;

    [SerializeField] protected CanvasGroup canvasGroup;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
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
    #region 透明度动画
    public void SetTargetAlpha(float alpha)
    {
        // 启动单次透明度前，先停止循环闪烁
        StopAlphaPingPong();
        targetAlpha = Mathf.Clamp01(alpha);
        if (alphaCo != null) StopCoroutine(alphaCo);
        alphaCo = ChangeToTargetAlphaCo();
        StartCoroutine(alphaCo);
    }
    protected IEnumerator ChangeToTargetAlphaCo()
    {
        while (Mathf.Abs(canvasGroup.alpha - targetAlpha) > alphaThreshold)
        {
            canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha, alphaSpeed * Time.deltaTime);
            yield return null;
        }
        canvasGroup.alpha = targetAlpha;
        alphaCo = null;
        CheckAllArrived();
    }
    public void AlphaUpAndDown(float a1, float a2)
    {
        StopAlphaPingPong();
        // 先停止普通单次alpha动画
        if (alphaCo != null)
        {
            StopCoroutine(alphaCo);
            alphaCo = null;
        }
        alphaPingPongCo = AlphaPingPongCo(Mathf.Clamp01(a1), Mathf.Clamp01(a2));
        StartCoroutine(alphaPingPongCo);
    }

    public void StopAlphaPingPong()
    {
        if (alphaPingPongCo != null)
        {
            StopCoroutine(alphaPingPongCo);
            alphaPingPongCo = null;
        }
    }

    private IEnumerator AlphaPingPongCo(float minAlpha, float maxAlpha)
    {
        while (true)
        {
            while (Mathf.Abs(canvasGroup.alpha - maxAlpha) > alphaThreshold)
            {
                canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, maxAlpha, alphaSpeed * Time.deltaTime);
                yield return null;
            }
            canvasGroup.alpha = maxAlpha;

            while (Mathf.Abs(canvasGroup.alpha - minAlpha) > alphaThreshold)
            {
                canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, minAlpha, alphaSpeed * Time.deltaTime);
                yield return null;
            }
            canvasGroup.alpha = minAlpha;
        }
    }
    #endregion

    protected void CheckAllArrived()
    {
        bool posDone = moveCo == null;
        bool scaleDone = scaleCo == null;
        bool alphaDone = alphaCo == null;
        IsArrived = posDone && scaleDone && alphaDone;
    }
    public void TeleportToTarget()
    {
        StopAlphaPingPong();
        if (moveCo != null) StopCoroutine(moveCo);
        if (scaleCo != null) StopCoroutine(scaleCo);
        if (alphaCo != null) StopCoroutine(alphaCo);

        moveCo = null;
        scaleCo = null;
        alphaCo = null;

        rect.anchoredPosition = targetPos;
        rect.localScale = new Vector3(targetScale, targetScale, 1f);
        canvasGroup.alpha = targetAlpha;
        IsArrived = true;
    }
}