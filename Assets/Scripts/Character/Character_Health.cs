using UnityEngine;

public class Character_Health : MonoBehaviour
{
    [SerializeField] private Character_Stats stats;

    [Header("护甲公式常量")]
    private const float ArmorFormulaConstant = 100f;

    public float currentHealth;

    public bool isDeaded;

    private void Start()
    {
        currentHealth = stats.statGroup.maxHp.GetValue();
    }
    public void TakeDamage(float damage,Character applier,CardRuntime cardRuntime)
    {
        if (isDeaded)
            return;

        float finalDamage = applier.stats.statGroup.attack.GetValue() *
            cardRuntime.cardItemSO.baseMultiplier *
           (1 - (stats.statGroup.defense.GetValue() / (stats.statGroup.defense.GetValue() + ArmorFormulaConstant)));

        ReduceHealth(finalDamage);

    }
    private void ReduceHealth(float value) 
    {
        currentHealth -= value;
        if (currentHealth < 0)
        {
            Die();
        }
    }
    public void Die()
    {
        isDeaded = true;
    }
    public void Heal(float healAmount)
    {
        if (isDeaded) return;
        float maxHp = stats.statGroup.maxHp.GetValue();
        currentHealth = Mathf.Min(maxHp, currentHealth + healAmount);
    }
}
