using UnityEngine;

/// <summary>可弹入弹出的面板基类：记住原位与目标位，EnterMode/ExitMode 走弹性位移。</summary>
public class UI_Panel_Move : MonoBehaviour
{
    protected RectTweenBase tween;
    protected RectTransform rect;

    [Header("位置")]
    [SerializeField] private Vector2 originalPos;
    [SerializeField] private Vector2 targetPos;

    protected virtual void Awake()
    {
        tween = GetComponent<RectTweenBase>();
        rect = GetComponent<RectTransform>();
    }
    protected virtual void Start()
    {
        tween.ResetTo(originalPos, 1f);
    }
    public void EnterMode()
    {
        tween.SetTargetPositionElastic(targetPos);
    }
    public void ExitMode()
    {
        tween.SetTargetPositionElastic(originalPos);
    }
}
