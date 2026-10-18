using Unity.VisualScripting;
using UnityEngine;

public class Character : MonoBehaviour
{
    public Rigidbody2D rb {  get; private set; }
    public Animator anim {  get; private set; }

    [field:SerializeField] public Character_Movement movement;
    [field:SerializeField] public Character_Team team;

    protected StateMachine stateMachine;

    [Header("ÒÆ¶¯")]
    public float moveSpeed = 5;


    protected virtual void Awake()
    {
        stateMachine = new StateMachine();

        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();

        movement = new Character_Movement(this);
    }
    protected virtual void OnEnable()
    {
    }
    protected virtual void OnDisable()
    {
    }
    protected virtual void Start()
    {
    }

    protected virtual void Update()
    {
        stateMachine.UpdateActiveState();
    }
    public virtual void Init()
    {
        team.Init();
    }
}
