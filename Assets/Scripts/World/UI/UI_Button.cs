using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class UI_Button : MonoBehaviour
{
    protected Button button;

    protected RectTweenBase tween;

    protected RectTransform rect;

    [Header("位置")]
    [SerializeField] private Vector2 originalPos;
    [SerializeField] private Vector2 targetPos;

    [Header("位置调整")]
    [SerializeField] private float offset_x;
    [SerializeField] private float offset_y;

    protected virtual void Awake()
    {
        button = GetComponent<Button>();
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
