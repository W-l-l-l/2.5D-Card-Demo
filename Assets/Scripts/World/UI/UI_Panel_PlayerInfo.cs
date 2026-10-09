using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Panel_PlayerInfo : MonoBehaviour
{
    [Header("ÒýÓÃ")]
    [SerializeField] private Image characterImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private UI_Bar healthBar;
    [SerializeField] private UI_Bar manaBar;
    [SerializeField] private UI_Panel_Stat statPanel;

    public Character_Battle Owner { get; private set; }

    public void Init(Character_Battle owner)
    {
        Owner = owner;
        if (owner == null) return;

        if (characterImage != null) characterImage.sprite = owner.AllSprite;
        if (nameText != null) nameText.text = owner.CharacterName;

        owner.health.currentHealth = owner.stats.statGroup.maxHp.GetValue();
        if (healthBar != null && owner.stats != null)
            healthBar.Init_Max(owner.stats.statGroup.maxHp.GetValue(),
                               owner.health != null ? owner.health.currentHealth
                                                    : owner.stats.statGroup.maxHp.GetValue());

        owner.mana.currentMana = owner.stats.statGroup.maxMana.GetValue();
        if (manaBar != null && owner.stats != null)
            manaBar.Init_Max(owner.stats.statGroup.maxMana.GetValue(),
                             owner.mana != null ? owner.mana.currentMana
                                                : owner.stats.statGroup.maxMana.GetValue());

        if (statPanel != null) statPanel.Init(owner);
    }

    public void Refresh()
    {
        if (Owner == null) return;

        if (healthBar != null && Owner.health != null)
            healthBar.ChangeToValue_Max(Owner.health.currentHealth);

        if (manaBar != null && Owner.mana != null)
            manaBar.ChangeToValue_Max(Owner.mana.currentMana);

        if (statPanel != null) statPanel.Refresh();
    }
}
