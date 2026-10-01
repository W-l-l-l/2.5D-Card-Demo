using Unity.VisualScripting;
using UnityEngine;

public class Character : MonoBehaviour
{
    public Rigidbody2D rb {  get; private set; }
    public Animator anim {  get; private set; }

    private StateMachine stateMachine;

    private Movement movement;
    private InputReader input;
    public Character_VFX vfx;

    [Header("ÒÆ¶¯")]
    public float moveSpeed = 5;

    private void Awake()
    {
        stateMachine = new StateMachine();

        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();

        vfx = GetComponent<Character_VFX>();
        movement = new Movement(this);
        input = new InputReader(this);
    }
    private void OnEnable()
    {
        input.Enable();

        input.OnClickEvent += OnClick;
    }
    private void OnDisable()
    {
        input.Disable();
    }

    private void Update()
    {
        input.OnUpdate();
        movement.SetVelocity(input.moveDir);
    }

    private void OnClick()
    {
        vfx.SpawnFireBall(rb.position, input.input.MouseScreenPos);
    }
}
