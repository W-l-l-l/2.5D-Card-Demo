using System;
using UnityEngine;

public class EventCenter : MonoBehaviour
{
    public static event Action<Character> ChangeCharacterEvent;
    public static void CallChangeCharacterEvent(Character character)
    {
        ChangeCharacterEvent?.Invoke(character);
    }

    /// <summary>UI -> BattleManager：请求翻转玩家侧自动模式（UI 只发请求，不持有状态）</summary>
    public static event Action AutoModeToggleRequestEvent;
    public static void CallAutoModeToggleRequestEvent()
    {
        AutoModeToggleRequestEvent?.Invoke();
    }

    /// <summary>BattleManager -> UI：自动模式已变更（订阅方只刷新显示，禁止在此再次广播）</summary>
    public static event Action<bool> AutoModeChangedEvent;
    public static void CallAutoModeChangedEvent(bool isAuto)
    {
        AutoModeChangedEvent?.Invoke(isAuto);
    }

}
