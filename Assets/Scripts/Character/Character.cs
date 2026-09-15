using UnityEngine;

public class Character : MonoBehaviour
{
    private CharacterContainer container;

    public Character_Tween tween;

    private Animator anim;

    private void Awake()
    {
        container = GetComponentInParent<CharacterContainer>();
        anim = GetComponentInChildren<Animator>();
    }
}
