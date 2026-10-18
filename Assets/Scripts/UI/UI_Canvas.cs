using UnityEngine;

public class UI_Canvas : MonoBehaviour
{
    private CanvasGroup canvasGroup;

    public bool isActive = false;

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
        if (active == true)
        {
            EnterCanvas();
        }
        else
        {
            ExitCanvas();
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
