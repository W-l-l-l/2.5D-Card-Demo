using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>读档界面的格子容器：按槽位数量铺开 Slot_Data，并把点击转成槽号。</summary>
public class Container_DataSlot : MonoBehaviour
{
    [SerializeField] private Slot_Data slotPrefab;

    private readonly List<Slot_Data> slots = new List<Slot_Data>();

    private bool allowEmpty;

    /// <summary>某个格子被点击，回调参数是槽号。</summary>
    public event Action<int> SlotClicked;

    /// <summary>
    /// 铺开并刷新。count 槽位总数；allowEmpty 保存模式下空槽也可点。
    /// 重复调用只刷新内容，不会重复实例化。
    /// </summary>
    public void Build(int count, bool allowEmpty)
    {
        if (slotPrefab == null)
        {
            Debug.LogError("[Container_DataSlot] slotPrefab 未赋值，存档列表无法生成", this);
            return;
        }

        this.allowEmpty = allowEmpty;

        while (slots.Count < count)
        {
            Slot_Data item = Instantiate(slotPrefab, transform);
            item.Clicked += OnSlotClicked;
            slots.Add(item);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            int slot = i + 1;
            bool show = slot <= count;
            slots[i].gameObject.SetActive(show);
            if (!show) continue;

            slots[i].Bind(slot, GameSaveManager.HasSlotSave(slot),
                          GameSaveManager.GetSlotTime(slot), allowEmpty);
        }
    }

    /// <summary>只高亮选中的格子，其余压暗。</summary>
    public void SetSelected(int slot)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (!slots[i].gameObject.activeSelf) continue;
            slots[i].SetSelected(slots[i].Slot == slot);
        }
    }

    private void OnSlotClicked(int slot) => SlotClicked?.Invoke(slot);
}
