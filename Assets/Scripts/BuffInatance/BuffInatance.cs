using UnityEngine;
using UnityEngine.EventSystems;

public class BuffInatance : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public BuffInatance_Tween tween;
    public BuffInatance_View view;

    [SerializeField] private TooltipCanvas tooltipCanvas;

    public BuffLibrary buffLibrary;
    public StatusRuntime status;

    private void Awake()
    {
        tooltipCanvas = transform.parent.parent.GetComponentInChildren<TooltipCanvas>();
    }
    private void Start()
    {
        view.RefreshAllView();
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltipCanvas != null && status.Id != StatusId.None)
        {
            tooltipCanvas.ShowSingleBuff(buffLibrary.Get(status.Id));
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltipCanvas != null)
        {
            tooltipCanvas.Clear();
        }
    }
    public void UnshowBuffInatance()
    {
        gameObject.SetActive(false);
    }
    public void ShowBuffInastance()
    {
        gameObject.SetActive(true);
        view.RefreshAllView();
    }
}
