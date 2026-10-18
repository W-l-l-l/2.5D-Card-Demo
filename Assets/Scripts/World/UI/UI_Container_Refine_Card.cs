using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>炼卡页的卡牌槽容器：取槽、转发点击、按选中态压暗非选中槽。</summary>
public class UI_Container_Refine_Card : MonoBehaviour
{
    /// <summary>参数是槽位在容器内的下标（0 = 第一个子物体）。</summary>
    public event Action<int> SlotClicked;

    [Tooltip("非选中槽的亮度系数（1 = 原色）")]
    [SerializeField] private float dimmedBrightness = 0.45f;

    private readonly List<RectTransform> slots = new List<RectTransform>();
    private readonly List<Image> slotImages = new List<Image>();
    private readonly List<Color> slotBaseColors = new List<Color>();

    public int SlotCount => slots.Count;

    public RectTransform GetSlot(int index)
    {
        return (index >= 0 && index < slots.Count) ? slots[index] : null;
    }

    /// <summary>按选中态刷明暗：不在模式里全部原色；在模式里只有选中槽保持原色。</summary>
    public void ApplyTints(int selected, bool inMode)
    {
        for (int i = 0; i < slotImages.Count; i++)
        {
            if (slotImages[i] == null) continue;

            float k = (!inMode || i == selected) ? 1f : dimmedBrightness;
            Color c = slotBaseColors[i];
            slotImages[i].color = new Color(c.r * k, c.g * k, c.b * k, c.a);
        }
    }

    private void Awake()
    {
        slots.Clear();
        slotImages.Clear();
        slotBaseColors.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            RectTransform rt = transform.GetChild(i) as RectTransform;
            if (rt == null) continue;

            Button btn = rt.GetComponent<Button>();
            if (btn == null)
            {
                btn = rt.gameObject.AddComponent<Button>();      // 场景漏加时兜底
                btn.transition = Selectable.Transition.None;
            }

            Image img = rt.GetComponent<Image>();
            if (btn.targetGraphic == null && img != null) btn.targetGraphic = img;

            int captured = slots.Count;
            slots.Add(rt);
            slotImages.Add(img);
            slotBaseColors.Add(img != null ? img.color : Color.white);

            btn.onClick.AddListener(() => SlotClicked?.Invoke(captured));
        }
    }
}
