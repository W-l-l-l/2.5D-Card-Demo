using System.Collections;
using UnityEngine;

public class CardItem_Tween : RectTweenBase
{
    private CardItem cardItem;

    [Header("鼠标进入时动画")]
    [SerializeField] private float offset_Y;

    [Header("拖拽时动画")]
    public float dragging_MoveSpeed;

    protected override void Awake()
    {
        cardItem = GetComponent<CardItem>();
        base.Awake();
    }
    public void Card_BeChoosen_Tween()
    {
        SetTargetPosition(cardItem.originalPos + new Vector2(0, offset_Y));
    }
    public void Card_UnBeChoosen_Tween()
    {
        SetTargetPosition(cardItem.originalPos);
    }
}