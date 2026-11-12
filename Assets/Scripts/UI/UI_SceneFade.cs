using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 场景切换的黑屏遮罩：渐黑 -> 异步加载 -> 快完成时激活 -> 渐亮。
/// 常驻对象，切场景不销毁；遮罩 UI 运行时自建，不依赖美术资源，也不需要改场景。
/// </summary>
public class UI_SceneFade : MonoSingleton<UI_SceneFade>
{
    /// <summary>渐黑 / 渐亮时长（秒），0 表示瞬切。</summary>
    public static float fadeDuration = 0.35f;

    /// <summary>黑屏最短停留（秒），防止小场景加载过快时黑屏一闪而过。</summary>
    public static float minBlackTime = 0.2f;

    /// <summary>遮罩颜色，透明度由流程控制。</summary>
    public static Color fadeColor = Color.black;

    private Canvas curtainCanvas;
    private Image curtain;
    private bool busy;

    protected override void Awake()
    {
        base.Awake();
        // 重复实例已被 base 销毁（等帧末），此处只让主实例干活
        if (!ReferenceEquals(MonoSingleton<UI_SceneFade>.instance, this)) return;

        DontDestroyOnLoad(gameObject);
        BuildCurtain();
    }

    /// <summary>切场景：渐黑后异步加载，加载快完成才激活，随后渐亮。onDone 在渐亮结束后回调。</summary>
    public static void LoadScene(string sceneName, Action onDone)
    {
        instance.StartLoad(sceneName, onDone);
    }

    private void StartLoad(string sceneName, Action onDone)
    {
        if (busy)
        {
            Debug.LogWarning($"[SceneFade] 上一段切换尚未结束，忽略：{sceneName}");
            onDone?.Invoke();   // 交给调用方复位状态，避免卡在 isLoading
            return;
        }
        StartCoroutine(LoadRoutine(sceneName, onDone));
    }

    private IEnumerator LoadRoutine(string sceneName, Action onDone)
    {
        busy = true;

        // 1. 渐黑：旧场景仍在渲染
        yield return Fade(0f, 1f);

        // 2. 异步加载，先不激活
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"[SceneFade] 加载失败：{sceneName}（是否未加入 Build Settings？）");
            yield return Fade(1f, 0f);
            busy = false;
            onDone?.Invoke();
            yield break;
        }
        op.allowSceneActivation = false;

        // 3. 等加载快完成：allowSceneActivation=false 时 progress 封顶 0.9
        float blackTime = 0f;
        while (op.progress < 0.9f)
        {
            blackTime += Time.unscaledDeltaTime;
            yield return null;
        }

        // 4. 补足最短黑屏
        while (blackTime < minBlackTime)
        {
            blackTime += Time.unscaledDeltaTime;
            yield return null;
        }

        // 5. 激活：新场景在这一帧真正进来
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        // 6. 让新场景的 Awake / OnEnable / Start 先跑完，再揭开黑幕
        yield return null;
        yield return null;

        // 7. 渐亮
        yield return Fade(1f, 0f);

        busy = false;
        onDone?.Invoke();
    }

    /// <summary>透明度渐变。全程 unscaledDeltaTime，暂停（timeScale=0）下也能走完。</summary>
    private IEnumerator Fade(float from, float to)
    {
        if (curtain == null) yield break;

        curtainCanvas.gameObject.SetActive(true);
        curtain.raycastTarget = to > 0f;   // 全黑时挡点击；透明态必须放行，否则整个界面点不动

        SetAlpha(from);

        float t = 0f;
        while (fadeDuration > 0f && t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration)));
            yield return null;
        }
        SetAlpha(to);

        if (to <= 0f) curtainCanvas.gameObject.SetActive(false);
    }

    private void SetAlpha(float alpha)
    {
        Color c = curtain.color;
        c.a = alpha;
        curtain.color = c;
    }

    private void BuildCurtain()
    {
        GameObject canvasGo = new GameObject("SceneFadeCanvas", typeof(Canvas), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        curtainCanvas = canvasGo.GetComponent<Canvas>();
        curtainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        curtainCanvas.sortingOrder = 32767;   // 压在所有界面之上

        GameObject imageGo = new GameObject("Curtain", typeof(Image));
        imageGo.transform.SetParent(canvasGo.transform, false);

        RectTransform rt = imageGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        curtain = imageGo.GetComponent<Image>();
        curtain.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        curtain.raycastTarget = false;

        canvasGo.SetActive(false);
    }
}
