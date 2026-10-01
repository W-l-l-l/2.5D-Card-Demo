using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 伤害数字的显示类型. 数值按 int 存盘, 以后只能尾部追加, 不能插队.
/// </summary>
public enum DamageNumberKind
{
    Normal = 0,
    Crit = 1,
    DoT = 2,
    Heal = 3,
    Shield = 4,
}

/// <summary>
/// 单条伤害数字. 由 DamageNumberPool 创建并复用, 不做任何自我定位以外的逻辑.
/// 计时用 Update 而不是协程: tween.ResetTo 内部会 StopAllCoroutines, 用协程会被连坐干掉.
/// </summary>
public class DamageNumber : MonoBehaviour
{
    private RectTransform rect;

    [SerializeField] private RectTweenBase tween;
    [SerializeField] private TextMeshProUGUI damageText;

    [Header("上浮")]
    [SerializeField] private float riseDistance = 80f;
    [SerializeField] private float stayTime = 1f;

    private float timer;
    private Action onExpire;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        if (tween == null)
        {
            tween = GetComponent<RectTweenBase>();
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= stayTime)
        {
            Expire();
        }
    }

    /// <summary>
    /// worldPos 一律传世界坐标, 由 RectTransform.position 反算 anchoredPosition.
    /// 这样不依赖生成物与角色是否同父级, 也不会因父级缩放而把偏移算错.
    /// </summary>
    public void Init(Vector3 worldPos, string content, Color color, float scale, Action release)
    {
        onExpire = release;
        timer = 0f;

        rect.position = worldPos;
        Vector2 start = rect.anchoredPosition;

        if (damageText != null)
        {
            damageText.text = content;
            damageText.color = color;
        }

        if (tween != null)
        {
            // 位置 / 透明度 / 缩放 / 协程 一次性复位, 复用时不会残留上一轮状态
            tween.ResetTo(start, 1f, scale * 0.7f);
            tween.SetTargetScale(scale);      // 由小弹到目标大小
            tween.SetTargetPosition(start + new Vector2(0f, riseDistance));
            tween.SetTargetAlpha(0f);
        }
    }

    private void Expire()
    {
        timer = 0f;

        Action callback = onExpire;
        onExpire = null;
        if (callback != null)
        {
            callback();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
