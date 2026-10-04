using UnityEngine;
using UnityEngine.EventSystems;

public class BuffInstance : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private BuffInstance_Tween tween;
    [SerializeField] private BuffInstance_View view;

    [SerializeField] private TooltipCanvas tooltipCanvas;

    private Character_Battle character;

    public BuffInstance_Tween Tween => tween;

    public StatusRuntime effect;

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltipCanvas.ShowSingleBuff(effect.buffSO);
        tween.SetTargetScale(1.2f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tooltipCanvas.Refresh_TurnOrder(character);
        tween.SetTargetScale(1f);
    }
    public void Init(StatusRuntime effect,Character_Battle character)
    {
        this.character = character;
        this.effect = effect;
        Refresh(effect);
    }
    public void Refresh(StatusRuntime effect)
    {
        if (effect == null)
            return;
        this.effect = effect;
        if(effect.Stacks == 0)
        {
            this.effect = null;
            gameObject.SetActive(false);
            return;
        }
        view.Refresh(effect);
        gameObject.SetActive(true);
    }
}
