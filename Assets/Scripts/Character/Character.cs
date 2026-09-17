using UnityEngine;

public class Character : MonoBehaviour
{
    private CharacterContainer container;

    public Character_Tween tween;
    public Character_Buff buff;
    public Character_CardBag cardBag;
    public Character_Stats stats;
    public Character_Health health;

    private Animator anim;
    public RectTransform rect {  get; private set; }

    public string CharacterName;
    public Sprite Avatar;

    public CardDeckSO cardDeckSO;
    public Stat_SetupSO statSetupSO;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        container = GetComponentInParent<CharacterContainer>();
        anim = GetComponentInChildren<Animator>();
    }
    private void Start()
    {
        stats.Setup_Stats(statSetupSO);
    }
    public void AddBuff(Character applier, BuffSO buffSO, int stackCount)
    {
        buff.AddStatus( buffSO, applier, stackCount);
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

    }
    public void HealHp(float heal)
    {

    }
}
