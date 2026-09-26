using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Character_Health : MonoBehaviour
{
    private Character owner;
    [SerializeField] private Character_Stats stats;

    [SerializeField] private UI_Bar healthBar;

    [Header("护甲公式常量")]
    private const float ArmorFormulaConstant = 100f;

    public float currentHealth;

    public bool isDeaded;

    private void Awake()
    {
        owner = GetComponent<Character>();
    }
    private void Start()
    {
        currentHealth = stats.statGroup.maxHp.GetValue();

        healthBar.Init(stats.statGroup.maxHp.GetValue(),currentHealth);
    }
    public void TakeDamageByCard(Character applier,CardRuntime cardRuntime)
    {
        if (isDeaded)
            return;
        float finalDamage = applier.stats.statGroup.attack.GetValue() *
                cardRuntime.cardItemSO.baseMultiplier *
               (1 - (stats.statGroup.defence.GetValue() / (stats.statGroup.defence.GetValue() + ArmorFormulaConstant)));
        if (IsCrit(applier) == true)
        {
            finalDamage *= applier.stats.statGroup.critDamage.GetValue() / 100f;
        }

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
        float maxHp = stats.statGroup.maxHp.GetValue();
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
    public void RefreshMax()
    {
        float newMax = stats.statGroup.maxHp.GetValue();
        currentHealth = Mathf.Min(currentHealth, newMax);   
        healthBar.SetMax(newMax);
        healthBar.ChangeToValue(currentHealth);     
    }

    private bool IsCrit(Character applier)
    {
        if (applier == null) return false;
        float chance = applier.stats.statGroup.critChance.GetValue();
        if (chance <= 0f) return false;
        if (chance >= 100f) return true;
        return Random.Range(0f, 100f) < chance;
    }
}
