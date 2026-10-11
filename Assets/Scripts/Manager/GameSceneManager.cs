using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSceneManager : Singleton<GameSceneManager>
{
    public string currentSceneName { get; private set; }
    public string previousSceneName { get; private set; }
    public bool isLoading { get; private set; }

    private Action onLoadedCallback;

    private void Init()
    {
        currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.sceneLoaded += OnSceneLoaded;
        //EventCenter.BattleSceneEnterRequestEvent += ChangeToBattleScene;
    }

    public void ChangeScene(string sceneName, Action onLoaded = null)
    {
        if (isLoading) { Debug.LogWarning($"[Scene] 加载中，忽略：{sceneName}"); return; }
        if (string.IsNullOrEmpty(sceneName)) { Debug.LogError("[Scene] 场景名为空"); return; }

        isLoading = true;
        previousSceneName = currentSceneName;
        onLoadedCallback = onLoaded;

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"[Scene] 加载失败：{sceneName}（是否未加入 Build Settings？）");
            isLoading = false;
            onLoadedCallback = null;
            return;
        }
        op.completed += OnLoadCompleted;
    }

    private void OnLoadCompleted(AsyncOperation op)
    {
        op.completed -= OnLoadCompleted;
        isLoading = false;
        Action cb = onLoadedCallback;
        onLoadedCallback = null;
        cb?.Invoke();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        currentSceneName = scene.name;
        EventCenter.CallSceneChangedEvent(scene.name);
        GameManager.Resume();   // safety net: clear leftover pause (no-op when not paused)
    }

    public void ChangeToBattleScene()
    {
        GameSession.WorldSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        ChangeScene("CardBattleScene");
    }
    public void ChangeToPreviousScene()
    {
        ChangeScene("SampleScene");
    }

}
