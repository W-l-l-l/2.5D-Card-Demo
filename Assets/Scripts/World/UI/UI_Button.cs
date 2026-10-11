using UnityEngine;

public class UI_Button : MonoBehaviour
{
    private RectTweenBase tween;

    private RectTransform rect;

    [Header("位置")]
    [SerializeField] private Vector2 originalPos;
    [SerializeField] private Vector2 targetPos;

    [Header("位置调整")]
    [SerializeField] private float offset_x;
    [SerializeField] private float offset_y;

    private void Awake()
    {
        tween = GetComponent<RectTweenBase>();
        rect = GetComponent<RectTransform>();

        originalPos = rect.localPosition;

    }
    private void Start()
    {
    }
    public void EnterWindow()
    {
        targetPos = originalPos + new Vector2(offset_x, offset_y);

        tween.SetTargetPositionElastic(targetPos);
    }
    public void ExitWindow()
    {
        targetPos = originalPos + new Vector2(offset_x, offset_y);

        tween.SetTargetPositionElastic(originalPos);
    }
}
