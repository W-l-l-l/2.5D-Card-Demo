using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BattleDeckContent : DeckContent
{
    [SerializeField] private TextMeshProUGUI Text_CardNumber;

    protected override IReadOnlyList<CardEntry> GetSource()
    {
        return Data?.BattleEntries;
    }
    /// <summary>刷新「当前出战数 / 上限」文本（形如 12/20）。</summary>
    public void UpdateText_CardNumber()
    {
        if (Text_CardNumber == null) return;
        int cur = Data == null ? 0 : Data.BattleCount;
        Text_CardNumber.text = cur + "/" + CharacterDeckData.MaxBattle;
    }
}
