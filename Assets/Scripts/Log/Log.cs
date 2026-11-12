using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Log : MonoBehaviour
{
    private RectTransform rect;

    [SerializeField] private RectTweenBase tween;

    public bool needBackground = false;

    [SerializeField] private TextMeshProUGUI LogText;
    [SerializeField] private Image backgroundImage;

    private float timer;
    private Action onExpire;

    [Header("上浮")]
    [SerializeField] private float riseDistance = 100f;
    [SerializeField] private float stayTime = 2f;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        // 原版无条件覆盖 Inspector 上的引用. 而根物体上没有 Image(Image 在 Background 子物体),
        // GetComponent 会返回 null, 随后 Init 里 backgroundImage.color 直接 NullReferenceException.
        if (backgroundImage == null)
        {
            backgroundImage = GetComponent<Image>();
        }
    }
    private void Update()
    {
        timer += Time.unscaledDeltaTime;   // 暂停(timeScale=0)下也要能到期回收
        if (timer > stayTime)
        {
            Expire();
        }
    }
    public void Init(Vector2 birthAnchoredPos, string desc, Action release)
    {
        onExpire = release;
        timer = 0f;

        rect.anchoredPosition = birthAnchoredPos;

        if (tween != null)
        {
            tween.ResetTo(birthAnchoredPos, 1f, 1f);
        }

        if (LogText != null)
        {
            LogText.text = desc;
        }
        if (backgroundImage != null && needBackground == false)
        {
            backgroundImage.color = new Color(0, 0, 0, 0);
        }

        if (tween != null)
        {
            tween.SetTargetPosition(birthAnchoredPos + new Vector2(0, riseDistance));
            tween.SetTargetAlpha(0.2f);
        }
    }
    private void Expire()
    {
        timer = 0f;

        Action callback = onExpire;
        onExpire = null;   
        if (callback != null)
        {
            callback();  
        }
        else
        {
            Destroy(gameObject);  
        }
    }
}
