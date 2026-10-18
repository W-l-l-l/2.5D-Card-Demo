using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 战斗胜利的战利品面板：只负责展示，不发放。
/// 发放由 UI_Canvas_End 在点击返回按钮时做，避免"看一眼就进包"。
/// 格子是场景里预先摆好的（Content 上有 GridLayoutGroup），这里只收集，不实例化。
/// </summary>
public class UI_Panel_Loot : MonoBehaviour
{
    [SerializeField] private Tooltip tooltipPrefab;   // Assets/Prefab/Tooltip.prefab

    private Item[] slots;
    private Tooltip tooltip;

    /// <summary>把战利品摆进格子。超出的格子隐藏，列表为空时全部隐藏。</summary>
    public void Show(List<ItemEntrySave> loots)
    {
        EnsureSlots();

        int used = 0;
        if (loots != null)
        {
            for (int i = 0; i < loots.Count && used < slots.Length; i++)
            {
                ItemEntrySave e = loots[i];
                if (e == null || e.count <= 0) continue;

                ItemSO so = BagRepository.GetItem(e.id);
                if (so == null)
                {
                    Debug.LogWarning($"[Loot] 物品 id={e.id} 不在物品池里，战利品不显示");
                    continue;
                }

                slots[used].gameObject.SetActive(true);
                slots[used].Init(new ItemRuntime(so, e.count), EnsureTooltip());
                used++;
            }
        }

        for (int i = used; i < slots.Length; i++) slots[i].gameObject.SetActive(false);
    }

    /// <summary>清空展示（战败时用）。</summary>
    public void Clear()
    {
        EnsureSlots();
        for (int i = 0; i < slots.Length; i++) slots[i].gameObject.SetActive(false);
        if (tooltip != null) tooltip.SetVisible(false);
    }

    /// <summary>面板被整体关掉时 Unity 不派发 OnPointerExit，这里主动收起，免得提示框留在屏幕上。</summary>
    private void OnDisable()
    {
        if (tooltip != null) tooltip.SetVisible(false);
    }

    /// <summary>首次展示时才实例化：战斗场景原本没有 tooltip，战败局不该白建一个。</summary>
    private Tooltip EnsureTooltip()
    {
        if (tooltip != null) return tooltip;
        if (tooltipPrefab == null)
        {
            Debug.LogError("[Loot] tooltipPrefab 未赋值，战利品格子不会有悬停提示");
            return null;
        }

        // 必须挂在 Canvas 下：Tooltip 用父级矩形做贴边翻转与夹取，
        // 挂在 Panel_Loot（680x320）里会被那块小区域夹住。
        Canvas canvas = GetComponentInParent<Canvas>();
        Transform parent = canvas != null ? canvas.transform : transform;
        tooltip = Instantiate(tooltipPrefab, parent, false);
        tooltip.transform.SetAsLastSibling();
        tooltip.SetOffset(32f, -24f);      // 与背包实例一致
        tooltip.SetVisible(false);
        return tooltip;
    }

    /// <summary>Panel_Win 初始是关闭的，Awake 可能没跑过，所以取用时再兜一次。</summary>
    private void EnsureSlots()
    {
        if (slots != null && slots.Length > 0) return;
        slots = GetComponentsInChildren<Item>(true);
    }
}
