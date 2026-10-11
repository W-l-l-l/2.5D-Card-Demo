using System.Collections.Generic;

/// <summary>
/// 出战卡组面板。数据源 = 该角色 CharacterDeckData 里 inBattle == true 的条目。
///
/// 与 DeckContent 共用一份数据，只是过滤条件不同 —— 这正是"只存一组卡组数据"
/// 的体现：出战状态是每张卡自己的标志，两个面板是同一列表的两种视图。
/// </summary>
public class BattleDeckContent : DeckContent
{
    protected override IReadOnlyList<CardEntry> GetSource()
    {
        return Data?.BattleEntries;
    }
}
