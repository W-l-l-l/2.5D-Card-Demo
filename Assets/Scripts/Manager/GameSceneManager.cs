using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSceneManager : Singleton<GameSceneManager>
{
    public string currentSceneName { get; private set; }
    public string previousSceneName { get; private set; }
    public bool isLoading { get; private set; }

    private Action onLoadedCallback;
    private bool inited;

    private void Init()
    {
        currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.sceneLoaded += OnSceneLoaded;
        //EventCenter.BattleSceneEnterRequestEvent += ChangeToBattleScene;
    }

    public void ChangeScene(string sceneName, Action onLoaded = null)
    {
        EnsureInit();

        if (isLoading) { Debug.LogWarning($"[Scene] 加载中，忽略：{sceneName}"); return; }
        if (string.IsNullOrEmpty(sceneName)) { Debug.LogError("[Scene] 场景名为空"); return; }

        isLoading = true;
        previousSceneName = currentSceneName;
        onLoadedCallback = onLoaded;

        UI_SceneFade.LoadScene(sceneName, OnLoadDone);   // 渐黑 -> 异步加载 -> 快完成时激活 -> 渐亮
    }

    /// <summary>首次切场景时补订阅 sceneLoaded，否则 OnSceneLoaded 从不执行。</summary>
    private void EnsureInit()
    {
        if (inited) return;
        inited = true;
        Init();
    }

    private void OnLoadDone()
    {
        isLoading = false;
        Action cb = onLoadedCallback;
        onLoadedCallback = null;
        cb?.Invoke();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        currentSceneName = scene.name;
        EventCenter.CallSceneChangedEvent(scene.name);
        GameManager.ResetPause();   // force-clear pause: ref count may be left over
        UI_Stack.Clear();           // clear the panel stack, old panels are destroyed with the scene
    }

    public void ChangeToBattleScene()
    {
        GameSession.WorldSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        ChangeScene("CardBattleScene");
    }
    public void ChangeToPreviousScene()
    {
        string target = string.IsNullOrEmpty(GameSession.WorldSceneName)
            ? "SampleScene"
            : GameSession.WorldSceneName;

        ChangeScene(target);
    }

}
