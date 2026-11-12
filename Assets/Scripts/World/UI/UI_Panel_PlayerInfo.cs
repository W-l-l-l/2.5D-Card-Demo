using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Panel_PlayerInfo : MonoBehaviour
{
    [Header("引用")]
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

        // 血量跨战斗保留: 面板显示库里的当前血量, 而不是打开一次就回满
        float maxHp = owner.stats.statGroup.maxHp.GetValue();
        float stored = StatRepository.GetHealth(owner.characterId);
        float hp = stored <= 0f ? maxHp : Mathf.Clamp(stored, 1f, maxHp);

        if (owner.health != null) owner.health.currentHealth = hp;
        if (healthBar != null && owner.stats != null) healthBar.Init_Max(maxHp, hp);

        owner.mana.currentMana = owner.stats.statGroup.maxMana.GetValue();
        if (manaBar != null && owner.stats != null)
            manaBar.Init_Max(owner.stats.statGroup.maxMana.GetValue(),
                             owner.mana != null ? owner.mana.currentMana
                                                : owner.stats.statGroup.maxMana.GetValue());

        if (statPanel != null) statPanel.Init(owner);
    }

    private void OnEnable()
    {
        EventCenter.CharacterHealthChangedEvent += OnHealthChanged;
    }
    private void OnDisable()
    {
        EventCenter.CharacterHealthChangedEvent -= OnHealthChanged;
    }

    /// <summary>当前查看的角色血量变了就刷血条; 不是同一个角色直接忽略。</summary>
    private void OnHealthChanged(Character_Battle character)
    {
        if (character == null || !ReferenceEquals(character, Owner)) return;
        Refresh();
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
