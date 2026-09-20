using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Character_Health : MonoBehaviour
{
    [SerializeField] private Character_Stats stats;

    [SerializeField] private UI_Bar healthBar;

    [Header("护甲公式常量")]
    private const float ArmorFormulaConstant = 100f;

    public float currentHealth;

    public bool isDeaded;

    private void Start()
    {
        currentHealth = stats.statGroup.maxMana.GetValue();

        healthBar.Init(stats.statGroup.maxMana.GetValue(),currentHealth);
    }
    public void TakeDamageByCard(Character applier,CardRuntime cardRuntime)
    {
        if (isDeaded)
            return;

        float finalDamage = applier.stats.statGroup.attack.GetValue() *
            cardRuntime.cardItemSO.baseMultiplier *
           (1 - (stats.statGroup.defense.GetValue() / (stats.statGroup.defense.GetValue() + ArmorFormulaConstant)));

        ReduceHealth(finalDamage);

    }
    public void TakeDamage(float value)
    {
        if(isDeaded) return;

        ReduceHealth(value);
    }
    public void Heal(float healAmount)
    {
        if (isDeaded) return;
        float maxHp = stats.statGroup.maxMana.GetValue();
        currentHealth = Mathf.Min(maxHp, currentHealth + healAmount);

        healthBar.ChangeValue(healAmount);
    }
    private void ReduceHealth(float value) 
    {
        currentHealth -= value;
        currentHealth = Mathf.Max(currentHealth, 0);

        healthBar.ChangeValue(-value);

        if (currentHealth <= 0)
        {
            Die();
        }
    }
    public void Die()
    {
        if (isDeaded) return;
        isDeaded = true;
        currentHealth = 0;
        healthBar.ChangeValue(-9999);
    }

}
