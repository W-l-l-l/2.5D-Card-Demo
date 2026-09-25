using System.Collections;
using TMPro;
using UnityEngine;

public class UI_Bar : MonoBehaviour
{
    [SerializeField] private Character owner;

    public float MaxValue = 100;
    public float CurrentValue = 100;

    public float animationSpeed;

    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;

    [SerializeField] private TMP_Text Value_text;

    private float fullWidth;
    private float TargetWidth => CurrentValue * fullWidth / MaxValue;

    private Coroutine adjustBarWidthCoroutine;

    private void Start()
    {
    }

    private void Update()
    {

    }
    public void Init(float maxHealth,float currentHealth)
    {
        MaxValue = maxHealth;
        CurrentValue = currentHealth;

        fullWidth = topBar.rect.width;

        if(0 < CurrentValue && CurrentValue < 1)
        {
            Value_text.text = $"1/{(int)MaxValue:F0}";
            ChangeValue(0);
            return;
        }
        Value_text.text = $"{(int)CurrentValue:F0}/{(int)MaxValue:F0}";
        ChangeValue(0);
    }
    public void ChangeValue(float amount)
    {
        CurrentValue = Mathf.Clamp(CurrentValue + amount, 0, MaxValue);

        Value_text.text =((int)( CurrentValue)).ToString() + "/" +((int)( MaxValue)).ToString();
        if (0 < CurrentValue && CurrentValue < 1)
        {
            Value_text.text = $"1/{(int)MaxValue:F0}";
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
        Value_text.text = $"{(int)CurrentValue}/{(int)MaxValue}";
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
        while (Mathf.Abs(suddenChangeBar.rect.width - slowChange.rect.width) > 1f)
        {
            slowChange.sizeDelta = new Vector2(Mathf.Lerp(slowChange.rect.width, TargetWidth, Time.deltaTime * animationSpeed), slowChange.rect.height);
            yield return null;
        }
        slowChange.sizeDelta = new Vector2(TargetWidth, slowChange.rect.height);
    }
}
