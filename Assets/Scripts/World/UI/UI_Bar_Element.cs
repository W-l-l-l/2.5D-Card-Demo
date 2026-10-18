using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Bar_Element : MonoBehaviour
{
    [SerializeField] private int index;

    public float MaxValue = 100;
    public float CurrentValue = 100;

    public float animationSpeed;

    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;

    [SerializeField] private TextMeshProUGUI ElementName;

    [SerializeField] private Color elementColor;

    [Tooltip("bottomBar color = elementColor * this factor. 1 means both bars share one color.")]
    [Range(0f, 1f)]
    [SerializeField] private float bottomBarDimFactor = 0.6f;
    [Tooltip("Tint the name text with the same element color.")]
    [SerializeField] private bool tintNameWithColor = true;

    [Header("Bob (up and down)")]
    [Tooltip("Amplitude in pixels. 0 disables the bob.")]
    [SerializeField] private float bobAmplitude = 8f;
    [Tooltip("Cycles per second. 1.2 means one full up/down cycle every 0.83 s.")]
    [SerializeField] private float bobFrequency = 1.2f;
    [Tooltip("Phase in 0..1, assigned by the container to stagger the ring into a wave.")]
    [SerializeField] private float bobPhase;
    [Tooltip("Bob direction in local anchored space. Default is straight up.")]
    [SerializeField] private Vector2 bobAxis = Vector2.up;
    [Tooltip("Ramp-in time in seconds, so the bob fades in instead of jumping.")]
    [SerializeField] private float bobRampTime = 0.15f;

    private Image topBarImage;
    private Image bottomBarImage;
    private bool colorSeeded;

    private RectTransform rectTf;
    private Vector2 basePos;
    private Vector2 bobOffset;
    private IEnumerator bobCo;

    // Fill state. Heights are resolved lazily from the live anchors, so this works for
    // both stretched (sizeDelta 0) and fixed-size bars.
    private float parentHeight;
    private float anchorStretchY;
    private float fullDeltaY;
    private float fullHeight;
    private bool fillSeeded;
    private float lastFill = -1f;
    private Coroutine heightCo;
    private Coroutine carryCo;
    private bool valuePending;                  // Set/ApplyValue ran before the layout was measured

    private struct FillSeed
    {
        public float pivotY;                    // rect.min = anchorMin*parent + anchoredPos - pivot*sizeDelta
        public float baseY;                     // anchoredPosition.y at full height
        public float baseDeltaY;                // sizeDelta.y at full height
    }
    private FillSeed topSeed;
    private FillSeed bottomSeed;

    [Tooltip("true = grows up from the bottom edge; false = hangs down from the top edge.")]
    [SerializeField] private bool growUpward = true;

    [Header("Carry (max doubles: fill to full, hold, then settle)")]
    [Tooltip("Seconds to fill up to full when a carry happens. 0 = no carry animation.")]
    [SerializeField] private float carryFillDuration = 0.3f;
    [Tooltip("Seconds to hold at full before settling back.")]
    [SerializeField] private float carryHoldDuration = 0.12f;
    [Tooltip("Seconds to settle from full back to the real ratio.")]
    [SerializeField] private float carrySettleDuration = 0.3f;
    [Tooltip("Total time limit for one carry burst. Beyond it every leg is scaled down. 0 = no limit.")]
    [SerializeField] private float carryTotalTimeLimit = 2.5f;

    public bool IsBobbing => bobCo != null;
    public int Index => index;

    public float BottomBarDimFactor
    {
        get => bottomBarDimFactor;
        set
        {
            bottomBarDimFactor = Mathf.Clamp01(value);
            ApplyElementColor();
        }
    }

    // Writes the color into topBar, bottomBar (dimmed) and optionally the name text.
    public void SetElementColor(Color color)
    {
        elementColor = color;
        ApplyElementColor();
    }

    public void ApplyElementColor()
    {
        EnsureColorSeeded();
        if (topBarImage != null) topBarImage.color = elementColor;

        if (bottomBarImage != null)
        {
            // Only RGB is scaled. elementColor * factor would fade alpha to 0.6 too.
            bottomBarImage.color = new Color(elementColor.r * bottomBarDimFactor,
                                             elementColor.g * bottomBarDimFactor,
                                             elementColor.b * bottomBarDimFactor,
                                             elementColor.a);
        }

        if (tintNameWithColor && ElementName != null) ElementName.color = elementColor;
    }

    public void SetElementName(string text)
    {
        if (ElementName != null) ElementName.text = text;
    }

    // Resolved lazily so the container ContextMenu also works in edit mode.
    private void EnsureColorSeeded()
    {
        if (colorSeeded) return;
        colorSeeded = true;

        if (topBarImage == null && topBar != null) topBarImage = topBar.GetComponent<Image>();
        if (bottomBarImage == null && bottomBar != null) bottomBarImage = bottomBar.GetComponent<Image>();

        // The scene ships elementColor as (0,0,0,0); seed it from the current tint once.
        if (elementColor.a <= 0f && topBarImage != null) elementColor = topBarImage.color;
    }

    private RectTransform RectTf
    {
        get
        {
            if (rectTf == null) rectTf = GetComponent<RectTransform>();
            return rectTf;
        }
    }

    private void Awake()
    {
        if (RectTf != null) basePos = RectTf.anchoredPosition;
        EnsureColorSeeded();
    }

    private void OnDisable()
    {
        StopBob();
        StopFillCo();
    }

    // The container must call this instead of writing anchoredPosition, so the bob offset survives.
    public void SetBasePosition(Vector2 pos)
    {
        basePos = pos;
        ApplyPosition();
    }

    public void StartBob()
    {
        if (RectTf == null || bobAmplitude <= 0f || bobFrequency <= 0f) return;
        StopBob();
        bobCo = BobCo();
        StartCoroutine(bobCo);
    }

    public void StartBob(float amplitude, float frequency, float phase)
    {
        bobAmplitude = amplitude;
        bobFrequency = frequency;
        bobPhase = phase;
        StartBob();
    }

    public void StopBob()
    {
        if (bobCo != null)
        {
            StopCoroutine(bobCo);
            bobCo = null;
        }
        if (bobOffset != Vector2.zero)
        {
            bobOffset = Vector2.zero;
            ApplyPosition();
        }
    }

    private void ApplyPosition()
    {
        if (RectTf != null) RectTf.anchoredPosition = basePos + bobOffset;
    }

    private IEnumerator BobCo()
    {
        float w = 2f * Mathf.PI * bobFrequency;
        float phase = bobPhase * 2f * Mathf.PI;
        Vector2 axis = bobAxis.sqrMagnitude > 1e-6f ? bobAxis.normalized : Vector2.up;
        float t = 0f;
        while (true)
        {
            float ramp = bobRampTime > 0f ? Mathf.Clamp01(t / bobRampTime) : 1f;
            bobOffset = axis * (bobAmplitude * ramp * Mathf.Sin(w * t + phase));
            ApplyPosition();
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // ------------------------------------------------------------------
    // Fill: value -> bar height (vertical)
    // ------------------------------------------------------------------
    /// <summary>Ratio of the current value to the ceiling.</summary>
    private float Fill => MaxValue > 0f ? Mathf.Clamp01(CurrentValue / MaxValue) : 0f;

    /// <summary>Bar height (in parent units) for the current ratio.</summary>
    private float TargetHeight => fullHeight * Fill;

    /// <summary>
    /// rect.height == parentHeight * anchorStretchY + sizeDelta.y, so the sizeDelta that
    /// yields a given height depends on the anchors. Resolved once, on the first layout.
    /// </summary>
    private float DeltaForHeight(float height) => height - parentHeight * anchorStretchY;

    private static FillSeed ReadSeed(RectTransform bar)
    {
        return new FillSeed
        {
            pivotY = bar.pivot.y,
            baseY = bar.anchoredPosition.y,
            baseDeltaY = bar.sizeDelta.y,
        };
    }

    /// <summary>Measures the full-height reference from topBar. Retries until layout is valid.</summary>
    private void SeedFill()
    {
        if (fillSeeded || topBar == null) return;

        RectTransform parent = topBar.parent as RectTransform;
        if (parent == null) return;

        parentHeight = parent.rect.height;
        anchorStretchY = topBar.anchorMax.y - topBar.anchorMin.y;
        fullDeltaY = topBar.sizeDelta.y;
        float height = parentHeight * anchorStretchY + fullDeltaY;

        if (height <= 0f)
        {
            // Layout not ready yet; try again next frame.
            return;
        }

        fullHeight = height;
        topSeed = ReadSeed(topBar);
        bottomSeed = bottomBar != null ? ReadSeed(bottomBar) : topSeed;
        fillSeeded = true;
    }

    /// <summary>Keeps retrying the measurement until the layout is valid, then applies the
    /// value Setup/ApplyValue had to drop -- they usually run before the layout exists,
    /// and without this the bar keeps its scene height until something else touches it.</summary>
    private void LateUpdate()
    {
        if (fillSeeded) return;

        SeedFill();
        if (!fillSeeded) return;

        if (valuePending) ApplyPendingHeight();
    }

    private void StopFillCo()
    {
        if (heightCo != null) { StopCoroutine(heightCo); heightCo = null; }
        if (carryCo != null) { StopCoroutine(carryCo); carryCo = null; }
    }

    /// <summary>
    /// Writes the height and keeps the chosen edge pinned. The scene ships a centered pivot,
    /// which would otherwise shrink the rect from both ends; rect.min = anchorMin*parent +
    /// anchoredPos - pivot*sizeDelta, so shifting anchoredPos by pivot*(delta - baseDelta)
    /// holds the bottom edge still.
    /// </summary>
    private void SetHeight(RectTransform bar, float height)
    {
        if (bar == null) return;

        FillSeed seed = ReferenceEquals(bar, bottomBar) ? bottomSeed : topSeed;
        float delta = DeltaForHeight(height);

        bar.sizeDelta = new Vector2(bar.sizeDelta.x, delta);

        float shift = growUpward ? seed.pivotY : -(1f - seed.pivotY);
        bar.anchoredPosition = new Vector2(bar.anchoredPosition.x,
                                           seed.baseY + shift * (delta - seed.baseDeltaY));
    }

    /// <summary>Writes the pending value with no tween, and clears the flag.</summary>
    private void ApplyPendingHeight()
    {
        valuePending = false;
        if (topBar == null || bottomBar == null) return;

        StopFillCo();
        lastFill = Fill;
        SetHeight(topBar, TargetHeight);
        SetHeight(bottomBar, TargetHeight);
    }

    /// <summary>Sets the ceiling and the current value, and snaps both bars. No tween.</summary>
    public void Setup(float maxValue, float currentValue)
    {
        MaxValue = maxValue;
        CurrentValue = Mathf.Clamp(currentValue, 0f, Mathf.Max(0f, maxValue));

        SeedFill();
        if (!fillSeeded)
        {
            valuePending = true;                // Applied in LateUpdate once the layout exists
            return;
        }

        ApplyPendingHeight();
    }

    /// <summary>
    /// Updates the ceiling and the current value and tweens the bar height to the new ratio.
    /// animationSpeed &lt;= 0 snaps immediately (no infinite lerp).
    /// </summary>
    public void ApplyValue(float maxValue, float currentValue)
    {
        MaxValue = maxValue;
        CurrentValue = Mathf.Clamp(currentValue, 0f, Mathf.Max(0f, maxValue));

        SeedFill();
        if (!fillSeeded)
        {
            valuePending = true;                // Applied in LateUpdate once the layout exists
            return;
        }

        float fill = Fill;
        if (Mathf.Approximately(fill, lastFill)) return;

        bool grew = fill > lastFill;
        lastFill = fill;

        StopFillCo();

        if (animationSpeed <= 0f || topBar == null || bottomBar == null)
        {
            SetHeight(topBar, TargetHeight);
            SetHeight(bottomBar, TargetHeight);
            return;
        }

        heightCo = StartCoroutine(HeightCo(grew, TargetHeight));
    }

    /// <summary>Two-layer catch-up, same look as UI_Bar: one bar snaps, the other lerps.</summary>
    private IEnumerator HeightCo(bool grew, float targetHeight)
    {
        RectTransform sudden = grew ? bottomBar : topBar;
        RectTransform slow = grew ? topBar : bottomBar;

        SetHeight(sudden, targetHeight);

        while (slow != null && Mathf.Abs(slow.rect.height - targetHeight) > 1f)
        {
            float h = Mathf.Lerp(slow.rect.height, targetHeight, Time.unscaledDeltaTime * animationSpeed);
            SetHeight(slow, h);
            yield return null;
        }

        SetHeight(slow, targetHeight);
        heightCo = null;
    }

    // ------------------------------------------------------------------
    // Carry: max doubles -> fill to full, hold, then settle to the new ratio
    // ------------------------------------------------------------------
    /// <summary>Plays a full bar for a carry, then settles to the real value. Falls back to
    /// a plain value update when there is no layout or the carry tween is disabled.</summary>
    public void ApplyValueWithCarry(float maxValue, float currentValue,
                                    int cycles = 1, System.Action onPeak = null)
    {
        SeedFill();
        if (!fillSeeded || carryFillDuration <= 0f || cycles <= 0 || topBar == null || bottomBar == null)
        {
            for (int i = 0; i < cycles; i++) onPeak?.Invoke();   // no tween, still grant, never phantom
            ApplyValue(maxValue, currentValue);
            return;
        }

        StopFillCo();
        carryCo = StartCoroutine(CarryCo(maxValue, currentValue, cycles, onPeak));
    }

    /// <summary>整段进位序列的预计总时长（含次数超限时的等比压缩），供 UI 锁按钮用。</summary>
    public float CarryDuration(int cycles)
    {
        if (carryFillDuration <= 0f || cycles <= 0) return 0f;

        float leg = carryFillDuration + carryHoldDuration + carrySettleDuration;
        if (carryTotalTimeLimit > 0f && cycles * leg > carryTotalTimeLimit)
        {
            leg = carryTotalTimeLimit / cycles;
        }
        return cycles * leg;
    }

    private IEnumerator CarryCo(float newMax, float newCur, int cycles, System.Action onPeak)
    {
        // Many carries at once: scale every leg down so the whole burst stays bounded.
        float fill = carryFillDuration;
        float hold = carryHoldDuration;
        float settle = carrySettleDuration;
        float leg = fill + hold + settle;

        if (carryTotalTimeLimit > 0f && cycles * leg > carryTotalTimeLimit)
        {
            float k = carryTotalTimeLimit / (cycles * leg);
            fill *= k;
            hold *= k;
            settle *= k;
        }

        for (int c = 0; c < cycles; c++)
        {
            // Fill up first. MaxValue/CurrentValue stay at the pre-carry truth on purpose:
            // "full" is a visual state only, so nobody reading the fields sees a fake value.
            yield return HeightOver(fullHeight, fill, true);
            onPeak?.Invoke();                   // the bar is full right now: one card leaves here
            lastFill = 1f;

            if (hold > 0f) yield return new WaitForSecondsRealtime(hold);

            if (c < cycles - 1)
            {
                lastFill = 0f;                  // intermediate cycles drain to empty, then refill
                yield return HeightOver(0f, settle, false);
                continue;
            }

            MaxValue = newMax;
            CurrentValue = Mathf.Clamp(newCur, 0f, Mathf.Max(0f, newMax));
            lastFill = Fill;

            yield return HeightOver(TargetHeight, settle, false);
        }

        carryCo = null;
    }

    /// <summary>Two-layer catch-up with an explicit duration: the fast bar snaps, the other
    /// lerps over the given time. The carry sequence cannot use HeightCo's exponential
    /// catch-up -- on a 160 px bar reaching 1 px takes over a second per leg.</summary>
    private IEnumerator HeightOver(float targetHeight, float duration, bool grew)
    {
        RectTransform sudden = grew ? bottomBar : topBar;
        RectTransform slow = grew ? topBar : bottomBar;

        SetHeight(sudden, targetHeight);

        if (duration <= 0f || slow == null)
        {
            SetHeight(slow, targetHeight);
            yield break;
        }

        float from = slow.rect.height;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetHeight(slow, Mathf.Lerp(from, targetHeight, Mathf.Clamp01(t / duration)));
            yield return null;
        }

        SetHeight(slow, targetHeight);
    }
}
