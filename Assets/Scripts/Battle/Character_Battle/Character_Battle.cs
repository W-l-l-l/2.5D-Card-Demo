using UnityEngine;

public class Character_Battle : MonoBehaviour
{
    private CharacterContainer container;

    public Character_Tween tween;
    public Character_Buff buff;
    public Character_CardBag cardBag;
    public Character_Stats stats;
    public Character_Health health;
    public Character_Mana mana;
    public Character_Shield shield;
    public Character_Bag bag;

    private Animator anim;
    public RectTransform rect {  get; private set; }

    public string CharacterName;
    public Sprite AvatarSprite;
    public Sprite AllSprite;

    [Tooltip("角色身份键：卡库/出战卡组/存档都以它为索引，全项目唯一且手填。")]
    public int characterId;

    // 卡组种子已挪到独立资产 DeckSeedSO（Assets/Data/DeckSeed.asset），
    // 不再放在本组件上 —— 放在这里曾被 Unity 序列化覆盖成空列表（10-11 事故）。

    public Stat_SetupSO statSetupSO;

    public bool isDeaded => health != null && health.isDeaded;
    public bool hasShield => shield != null && shield.currentShield > 0f;

    public bool isPlayer;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        container = GetComponentInParent<CharacterContainer>();
        anim = GetComponentInChildren<Animator>();
    }
    private void OnEnable()
    {
        EventCenter.ChangeCharacterEvent += OnCurrentChanged;
    }
    private void OnDisable()
    {
        EventCenter.ChangeCharacterEvent -= OnCurrentChanged;
    }
    private void OnDestroy()
    {
        EventCenter.ChangeCharacterEvent -= OnCurrentChanged;
    }
    private void Start()
    {
    }
    public void Init(bool isPlayer)
    {
        SetupStats();
        this.isPlayer = isPlayer;

        // 卡组注入：从 DeckRepository 取该角色的出战卡组
        if (cardBag != null) cardBag.Setup(characterId);
    }
    public void SetupStats()
    {
        stats.Setup_Stats(statSetupSO);
    }
    public void AddBuff(Character_Battle applier, BuffSO buffSO, int stackCount)
    {

        buff.AddStatus(applier, buffSO, stackCount);
        container.turnOrderItemContainer.Refresh_view();
    }
    public void RefreshStatusView()
    {
        container.turnOrderItemContainer.Refresh_view();
    }
    private void OnCurrentChanged(Character_Battle c)
    {
        tween.SetTargetScale(c == this ? 1.2f : 1f);
    }
    public void BeChoosen()
    {
        tween.AlphaUpAndDown(0.6f, 1f);
    }
    public void UnBeChoosen()
    {
        tween.SetTargetAlpha(1f);
    }
    public void TakeDamage(float damage)
    {
        if (shield != null)
        {
            damage = shield.TakeDamage(damage);
        }
        health.TakeDamage_Dot(damage);
    }
    public void TakeDamageByCard(Character_Battle applier, CardEffectData effectData)
    {
        health.TakeDamageByCard(applier, effectData);
    }
    public void AddShield(float value)
    {
        if (shield != null) shield.AddShield(value);
    }
    public void ShieldByCard(Character_Battle applier, CardEffectData effectData)
    {
        if (!shield) return;
        shield.ShieldByCard(applier, effectData);
    }
    public void ClearShield()
    {
        if (!shield) return;
        shield.ClearShield();
    }
    public void HealHp(float heal)
    {
        health.Heal(heal);
    }
    public void HealByCard(Character_Battle applier, CardEffectData effectData)
    {
        health.HealByCard(applier, effectData);
    }
    public void CostMana(float value)
    {
        mana.CostMana(value);
    }
    public void CostManaByCardEffect(Character_Battle applier,CardEffectData effectData)
    {
        mana.CostManaByCardEffect(applier, effectData);
    }
}
