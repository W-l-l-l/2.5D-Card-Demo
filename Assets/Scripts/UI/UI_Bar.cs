using System.Collections;
using TMPro;
using UnityEngine;

public class UI_Bar : MonoBehaviour
{
    [SerializeField] private Character_Battle owner;

    public float MaxValue = 100;
    public float CurrentValue = 100;

    public float animationSpeed;

    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;

    [SerializeField] private TMP_Text Value_text;

    [Tooltip("true = Value_text 显示传入的真值(用于不设上限的数值, 如护盾); false = 显示夹到 MaxValue 的值")]
    [SerializeField] private bool showRawValue = false;

    private float fullWidth;
    private float TargetWidth => CurrentValue * fullWidth / MaxValue;

    private Coroutine adjustBarWidthCoroutine;

    /// <summary>宽度动画是否还在播。AdjustBarWidth 结束时会把它置空，外部靠它等动画。</summary>
    public bool IsAnimating => adjustBarWidthCoroutine != null;

    private void Start()
    {
    }

    private void Update()
    {

    }
    public void Init_Max(float maxHealth,float currentHealth)
    {
        MaxValue = maxHealth;
        CurrentValue = currentHealth;

        fullWidth = topBar.rect.width;

        if(0 < CurrentValue && CurrentValue < 1)
        {
            Value_text.text = $"1/{(int)MaxValue:F0}";
            ChangeValue_Max(0);
            return;
        }
        Value_text.text = $"{(int)CurrentValue:F0}/{(int)MaxValue:F0}";
        ChangeValue_Max(0);
    }
    public void ChangeValue_Max(float amount)
    {
        CurrentValue = Mathf.Clamp(CurrentValue + amount, 0, MaxValue);

        if (0 < CurrentValue && CurrentValue < 1)
            Value_text.text = $"1/{(int)MaxValue:F0}";
        else
            Value_text.text = $"{(int)CurrentValue}/{(int)MaxValue}";
        if (adjustBarWidthCoroutine != null)
        {
            StopCoroutine(adjustBarWidthCoroutine);
        }
        adjustBarWidthCoroutine = StartCoroutine(AdjustBarWidth(amount));
    }
    public void ChangeToValue_Max(float targetValue)
    {
        float amount = targetValue - CurrentValue;
        CurrentValue = Mathf.Clamp(targetValue, 0, MaxValue);
        if (0 < CurrentValue && CurrentValue < 1)
            Value_text.text = $"1/{(int)MaxValue:F0}";
        else
            Value_text.text = $"{(int)CurrentValue}/{(int)MaxValue}";
        if (adjustBarWidthCoroutine != null)
        {
            StopCoroutine(adjustBarWidthCoroutine);
        }
        adjustBarWidthCoroutine = StartCoroutine(AdjustBarWidth(amount));
    }

    public void Init(float maxHealth,float currentHealth)
    {
        MaxValue = maxHealth;
        CurrentValue = currentHealth;

        fullWidth = topBar.rect.width;

        if(0 < CurrentValue && CurrentValue < 1)
        {
            Value_text.text = "1";
            ChangeValue(0);
            return;
        }
        Value_text.text = $"{(int)CurrentValue:F0}";
        ChangeValue(0);
    }
    public void ChangeValue(float amount)
    {
        CurrentValue = Mathf.Clamp(CurrentValue + amount, 0, MaxValue);

        Value_text.text =((int)( CurrentValue)).ToString() + "/" +((int)( MaxValue)).ToString();
        if (0 < CurrentValue && CurrentValue < 1)
        {
            Value_text.text = "1";
        }
        if (adjustBarWidthCoroutine != null)
        {
            StopCoroutine(adjustBarWidthCoroutine);
        }
        adjustBarWidthCoroutine = StartCoroutine(AdjustBarWidth(amount));
    }
    public void ChangeToValue(float targetValue)
    {
        float amount = targetValue - CurrentValue;
        CurrentValue = Mathf.Clamp(targetValue, 0, MaxValue);

        // showRawValue = true 时显示传入的真值; 条宽仍按夹到 MaxValue 的 CurrentValue 计算
        float shownValue = showRawValue ? targetValue : CurrentValue;
        if(shownValue - 0.001f < 0)
        {
            Value_text.text = string.Empty;
        }
        else
        {
            Value_text.text = $"{(int)shownValue}";
        }
        if (adjustBarWidthCoroutine != null)
        {
            StopCoroutine(adjustBarWidthCoroutine);
        }
        adjustBarWidthCoroutine = StartCoroutine(AdjustBarWidth(amount));
    }
    public void SetMax(float newMax)
    {
        MaxValue = newMax;
    }
    private IEnumerator AdjustBarWidth(float amount)
    {
        var suddenChangeBar = amount >= 0 ? bottomBar : topBar;
        var slowChange = amount >= 0 ? topBar : bottomBar;

        suddenChangeBar.sizeDelta = new Vector2(TargetWidth, suddenChangeBar.rect.height);

        // animationSpeed <= 0 时 Lerp 恒不动, 下面的 while 永不退出(每帧空转). 直接吸附.
        if (animationSpeed <= 0f)
        {
            slowChange.sizeDelta = new Vector2(TargetWidth, slowChange.rect.height);
            adjustBarWidthCoroutine = null;
            yield break;
        }

        while (Mathf.Abs(suddenChangeBar.rect.width - slowChange.rect.width) > 1f)
        {
            slowChange.sizeDelta = new Vector2(Mathf.Lerp(slowChange.rect.width, TargetWidth, Time.unscaledDeltaTime * animationSpeed), slowChange.rect.height);
            yield return null;
        }
        slowChange.sizeDelta = new Vector2(TargetWidth, slowChange.rect.height);

        // 播完必须放闩, 否则 IsAnimating 永远为真(协程句柄不会自己变 null)
        adjustBarWidthCoroutine = null;
    }

    /// <summary>对象被禁活时协程已被 Unity 停掉, 这里同步清闩, 免得外部一直等。</summary>
    private void OnDisable()
    {
        adjustBarWidthCoroutine = null;
    }
}
