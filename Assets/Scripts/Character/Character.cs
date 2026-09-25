using UnityEngine;

public class Character : MonoBehaviour
{
    private CharacterContainer container;

    public Character_Tween tween;
    public Character_Buff buff;
    public Character_CardBag cardBag;
    public Character_Stats stats;
    public Character_Health health;
    public Character_Mana mana;
    public Character_Bag bag;

    private Animator anim;
    public RectTransform rect {  get; private set; }

    public string CharacterName;
    public Sprite Avatar;

    public CardDeckSO cardDeckSO;
    public Stat_SetupSO statSetupSO;

    public bool isDeaded => health != null && health.isDeaded;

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
    private void Start()
    {
    }
    public void Init(bool isPlayer)
    {
        stats.Setup_Stats(statSetupSO);
        this.isPlayer = isPlayer;
    }
    public void AddBuff(Character applier, BuffSO buffSO, int stackCount)
    {

        buff.AddStatus(applier, buffSO, stackCount);
        container.turnOrderItemContainer.Refresh_view();
    }
    public void RefreshStatusView()
    {
        container.turnOrderItemContainer.Refresh_view();
    }
    private void OnCurrentChanged(Character c)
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
        health.TakeDamage(damage);
    }
    public void TakeDamageByCard(Character applier, CardRuntime cardRuntime)
    {
        health.TakeDamageByCard(applier, cardRuntime);
    }
    public void HealHp(float heal)
    {
        health.Heal(heal);
    }
    public void CostMana(float value)
    {
        mana.CostMana(value);
    }
    public void CostManaByCardEffect(Character applier,CardEffectData effectData)
    {
        mana.CostManaByCardEffect(applier, effectData);
    }
}
