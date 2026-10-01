﻿using UnityEngine;
using UnityEngine.UI;

public class MyMouse : MonoBehaviour
{
    public static MyMouse Instance;

    public RectTransform rect;
    public Canvas canvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    private void Update()
    {
        if (GameInputManager.instance == null)
        {
            Debug.LogError("GameInputManager.Instance 为空！请确认场景挂载GameInputManager", this);
            return;
        }
        if (rect == null)
        {
            Debug.LogError("rect 未赋值", this);
            return;
        }
        if (canvas == null)
        {
            Debug.LogError("canvas 未赋值", this);
            return;
        }

        Vector2 screenPos = GameInputManager.instance.MouseScreenPos;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect,
            screenPos,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            out Vector2 localPos
        );
        // localPos 是Mouse_Canvas下的本地坐标，直接给Mouse物体的anchoredPosition
        GetComponent<RectTransform>().anchoredPosition = localPos;
    }
}