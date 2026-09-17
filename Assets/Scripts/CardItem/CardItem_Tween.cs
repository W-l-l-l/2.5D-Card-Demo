using System.Collections;
using UnityEngine;

public class CardItem_Tween : RectTweenBase
{
    [SerializeField] private CardItem cardItem;    

    [Header("鼠标进入时动画")]
    [SerializeField] private float offset_Y;

    public void Card_BeChoosen_Tween()
    {
        SetTargetPosition(cardItem.originalPos + new Vector2(0, offset_Y));
    }
    public void Card_UnBeChoosen_Tween()
    {
        SetTargetPosition(cardItem.originalPos);
    }
}