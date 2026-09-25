using UnityEngine;

public class Character_Mana : MonoBehaviour
{
    [SerializeField] private Character owner;

    [SerializeField] private Character_Stats stats;

    [SerializeField] private UI_Bar manaBar;

    public float currentMana;

    private void Start()
    {
        currentMana = stats.statGroup.maxMana.GetValue();

        manaBar.Init(stats.statGroup.maxMana.GetValue(), currentMana);
    }
    public void CostManaByCardEffect(Character applier, CardEffectData cardEffectData)
    {
        if(owner.isDeaded) return;

        float finalCost = cardEffectData.value;

        ReduceMana(finalCost);
    }
    public void CostMana(float value)
    {
        if (owner.isDeaded) return;

        ReduceMana(value);
    }
    public void HealMana(float healAmount)
    {
        if (owner.isDeaded) return;
        float maxMana = stats.statGroup.maxMana.GetValue();
        currentMana = Mathf.Min(maxMana, currentMana + healAmount);

        manaBar.ChangeValue(healAmount);
    }
    private void ReduceMana(float value)
    {
        currentMana -= value;
        currentMana = Mathf.Max(currentMana, 0);

        manaBar.ChangeValue(-value);

        if (currentMana <= 0)
        {
        }
    }
    public void RefreshMax()
    {
        float newMax = stats.statGroup.maxMana.GetValue();
        currentMana = Mathf.Min(currentMana, newMax);
        manaBar.SetMax(newMax);
        manaBar.ChangeToValue(currentMana);
    }
}
