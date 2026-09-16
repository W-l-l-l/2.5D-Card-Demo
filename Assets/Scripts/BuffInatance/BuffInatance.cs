using UnityEngine;
using UnityEngine.EventSystems;

public class BuffInatance : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private BuffInatance_Tween tween;
    [SerializeField] private BuffInatance_View view;

    [SerializeField] private BuffLibrary buffLibrary;

    [SerializeField] private TooltipCanvas tooltipCanvas;

    private Character character;

    public BuffInatance_Tween Tween => tween;

    public EffectDef effect;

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
    public void Init(EffectDef effect,Character character)
    {
        this.character = character;
        this.effect = effect;
        Refresh(effect);
    }
    public void Refresh(EffectDef effect)
    {
        view.Refresh(effect);
        gameObject.SetActive(true);
    }
}
