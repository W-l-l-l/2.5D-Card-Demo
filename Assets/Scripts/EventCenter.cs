using System;
using System.Collections.Generic;
using UnityEngine;

public class EventCenter : MonoBehaviour
{
    public static event Action<Character_Battle> ChangeCharacterEvent;
    public static void CallChangeCharacterEvent(Character_Battle character)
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

    //public static event Action<List<Character_Battle>,List<Character_Battle>> BattleSceneEnterRequestEvent;
    //public static void CallBattleSceneEnterRequestEvent(List<Character_Battle> players, List<Character_Battle> enemys)
    //{
    //    BattleSceneEnterRequestEvent?.Invoke(players,enemys);
    //}

    public static event Action<string> SceneChangedEvent;
    public static void CallSceneChangedEvent(string sceneName)
    {
        SceneChangedEvent?.Invoke(sceneName);
    }

    public static event Action<BattleResult> BattleEndedEvent;
    public static void CallBattleEndedEvent(BattleResult result)
        => BattleEndedEvent?.Invoke(result);

    /// <summary>某角色血量变化（修炼进位回血等）；订阅方只刷新显示，禁止在此再次广播。</summary>
    public static event Action<Character_Battle> CharacterHealthChangedEvent;
    public static void CallCharacterHealthChangedEvent(Character_Battle character)
    {
        CharacterHealthChangedEvent?.Invoke(character);
    }
}
