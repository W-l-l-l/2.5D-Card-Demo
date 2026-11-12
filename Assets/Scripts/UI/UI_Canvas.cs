using UnityEngine;

public class UI_Canvas : MonoBehaviour
{
    private CanvasGroup canvasGroup;

    public bool isActive = false;

    // 层级只表达上下关系，渲染顺序仍由 Canvas.sortingOrder 决定
    [SerializeField] private UILayer layer = UILayer.Info;

    // 打开时是否让游戏时间暂停；关闭后由栈里剩下的界面决定
    [SerializeField] private bool blocksGameTime = true;

    public UILayer Layer => layer;
    public bool BlocksGameTime => blocksGameTime;

    protected virtual void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }
    protected virtual void Start()
    {
        Canvas_SetActive(isActive);
    }
    public virtual void SwitchActive()
    {
        Canvas_SetActive(!isActive);
    }
    public virtual void Canvas_SetActive(bool active)
    {
        if (active)
        {
            EnterCanvas();
            UI_Stack.Push(this);
        }
        else
        {
            ExitCanvas();
            UI_Stack.Pop(this);
        }
    }

    public virtual void EnterCanvas()
    {
        canvasGroup.alpha = 1;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
        isActive = true;
    }
    public virtual void ExitCanvas()
    {
        canvasGroup.alpha = 0;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        isActive = false;
    }
}
