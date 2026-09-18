using System.Collections;
using TMPro;
using UnityEngine;

public class UI_Bar : MonoBehaviour
{
    [SerializeField] private Character owner;

    public float MaxHealth = 100;
    public float CurrentHealth = 100;

    public float animationSpeed;

    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;

    [SerializeField] private TMP_Text HP_text;

    private float fullWidth;
    private float TargetWidth => CurrentHealth * fullWidth / MaxHealth;

    private Coroutine adjustBarWidthCoroutine;

    private void Start()
    {
    }

    private void Update()
    {

    }
    public void Init(float maxHealth,float currentHealth)
    {
        MaxHealth = maxHealth;
        CurrentHealth = currentHealth;

        fullWidth = topBar.rect.width;

        HP_text.text = $"{(int)CurrentHealth:F0}/{(int)MaxHealth:F0}";
        ChangeHealth(0);
    }
    public void ChangeHealth(float amount)
    {
        CurrentHealth = Mathf.Clamp(CurrentHealth + amount, 0, MaxHealth);

        HP_text.text =((int)( CurrentHealth)).ToString() + "/" +((int)( MaxHealth)).ToString();

        if (adjustBarWidthCoroutine != null)
        {
            StopCoroutine(adjustBarWidthCoroutine);
        }
        adjustBarWidthCoroutine = StartCoroutine(AdjustBarWidth(amount));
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
