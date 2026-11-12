using System.Collections.Generic;
using UnityEngine;

/// <summary>界面层级。数值只表达上下关系，渲染顺序仍由 Canvas.sortingOrder 决定。</summary>
public enum UILayer
{
    World = 0,
    Info = 10,
    Popup = 100,
    Modal = 200,
    System = 300,
}

/// <summary>
/// 界面栈：记录哪些独立 Canvas 界面开着、谁在最上面。
/// 栈顶独占 ESC / 右键，暂停由栈统一决定，各界面不再自己 Pause / Resume。
/// Info_All 内部的 Panel 不是 Canvas，由状态机管，不进此栈。
/// </summary>
public static class UI_Stack
{
    private static readonly List<UI_Canvas> panels = new List<UI_Canvas>();

    /// <summary>栈顶界面，空栈为 null；顺手剔除已被销毁的界面。</summary>
    public static UI_Canvas Top
    {
        get
        {
            for (int i = panels.Count - 1; i >= 0; i--)
            {
                if (panels[i] == null) { panels.RemoveAt(i); continue; }
                return panels[i];
            }
            return null;
        }
    }

    /// <summary>上面还有别的界面占着时返回 true；栈空返回 false，用于拦截「打开自己」。</summary>
    public static bool IsBlocked(UI_Canvas panel) => Top != null && !IsTop(panel);

    /// <summary>该界面是否在栈顶，只有栈顶处理输入。</summary>
    public static bool IsTop(UI_Canvas panel) => panel != null && ReferenceEquals(Top, panel);

    /// <summary>入栈；不是独立 Canvas 的物体直接忽略。</summary>
    public static void Push(UI_Canvas panel)
    {
        if (panel == null) return;
        if (panel.GetComponent<Canvas>() == null) return;

        panels.Remove(panel);
        panels.Add(panel);
        SyncPause();
    }

    /// <summary>出栈。</summary>
    public static void Pop(UI_Canvas panel)
    {
        if (panel == null) return;
        if (!panels.Remove(panel)) return;

        SyncPause();
    }

    /// <summary>清空栈，切场景时调用。</summary>
    public static void Clear()
    {
        panels.Clear();
        GameManager.SetPaused(false);
    }

    /// <summary>栈里只要还有一个占时间的界面就保持暂停。</summary>
    private static void SyncPause()
    {
        bool paused = false;
        for (int i = panels.Count - 1; i >= 0; i--)
        {
            if (panels[i] == null) { panels.RemoveAt(i); continue; }   // 被销毁的界面顺手清掉
            if (panels[i].BlocksGameTime) paused = true;
        }
        GameManager.SetPaused(paused);
    }
}
