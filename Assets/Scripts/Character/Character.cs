using UnityEngine;

public class Character : MonoBehaviour
{
    private CharacterContainer container;

    public Character_Tween tween;
    public Character_Buff buff;

    private Animator anim;

    public string CharacterName;
    public Sprite Avatar;

    private void Awake()
    {
        container = GetComponentInParent<CharacterContainer>();
        anim = GetComponentInChildren<Animator>();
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
