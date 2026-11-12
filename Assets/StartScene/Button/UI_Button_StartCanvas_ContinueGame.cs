using System;
using TMPro;
using UnityEngine;

/// <summary>继续游戏按钮：无存档时整体隐藏，有存档时显示最近保存的槽号。</summary>
public class UI_Button_StartCanvas_ContinueGame : UI_Button_StartCanvas
{
    [SerializeField] private TMP_Text slotText;

    // 场景重建 / 从游戏退回开始界面时都会触发
    private void OnEnable()
    {
        Refresh();
    }

    /// <summary>按存档状态刷新：全部为空则隐藏按钮，否则显示最近保存的槽号。</summary>
    public void Refresh()
    {
        // 磁盘上一个正式档都没有时按钮不显示
        if (GameSaveManager.ListUsedSlots().Length == 0)
        {
            gameObject.SetActive(false);
            return;
        }

        // 最近保存的槽；记录丢失时按写入时间退回最新的那个
        int slot = GameSaveManager.LastSavedSlot;
        if (!GameSaveManager.HasSlotSave(slot)) slot = FindNewestSlot();

        if (slotText != null) slotText.text = "存档" + slot;
    }

    /// <summary>按写入时间取最新的槽，仅在最近保存记录失效时使用。</summary>
    private static int FindNewestSlot()
    {
        int best = 0;
        DateTime newest = DateTime.MinValue;

        int[] used = GameSaveManager.ListUsedSlots();
        for (int i = 0; i < used.Length; i++)
        {
            DateTime? t = GameSaveManager.GetSlotTime(used[i]);
            if (t.HasValue && t.Value > newest)
            {
                newest = t.Value;
                best = used[i];
            }
        }
        return best;
    }
}
