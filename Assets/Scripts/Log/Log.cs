using TMPro;
using UnityEngine;

public class Log : MonoBehaviour
{
    private RectTransform rect;

    [SerializeField] private RectTweenBase tween;

    [SerializeField] private TextMeshProUGUI LogText;

    private float timer;

    [Header("…œ∏°")]
    [SerializeField] private float riseDistance = 100f; 
    [SerializeField] private float stayTime = 2f;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }
    private void Update()
    {
        timer += Time.deltaTime;
        if (timer > stayTime)
        {
            Destroy(gameObject);
        }
    }
    public void Init(string desc)
    {
        LogText.text = desc;
        tween.SetTargetPosition(rect.anchoredPosition + new Vector2(0, riseDistance));
        tween.SetTargetAlpha(0.2f);
        timer = 0;
    }
}
