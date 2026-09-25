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
            canvasGroup.alpha = 1;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
            isActive = true;

        }
        else
        {
            canvasGroup.alpha = 0;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            isActive = false;
        }
    }
}
