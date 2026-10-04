using System.Collections.Generic;
using UnityEngine;

public static class CardTargetRules
{
    public static List<Character_Battle> Resolve(RectTransform cardRect, TargetType type, Character_Battle applier,
                                          CharacterContainer playerSide, CharacterContainer enemySide,
                                          Character_Battle picked)
    {
        var result = new List<Character_Battle>();
        if (applier == null) return result;

        CharacterContainer allies = applier.isPlayer ? playerSide : enemySide;
        CharacterContainer foes = applier.isPlayer ? enemySide : playerSide;
        bool byAI = picked != null;

        switch (type)
        {
            case TargetType.Self:
                if (applier.isDeaded) break;
                if (byAI || UIRectHelper.IsRectOverlap(cardRect, applier.rect))
                    result.Add(applier);
                break;

            case TargetType.SingleAlly:
                if (byAI) { if (IsValidPick(allies, picked)) result.Add(picked); }
                else { FirstOverlapHit(cardRect, allies, result); }
                break;

            case TargetType.SingleEnemy:
                if (byAI) { if (IsValidPick(foes, picked)) result.Add(picked); }
                else { FirstOverlapHit(cardRect, foes, result); }
                break;

            case TargetType.AllAllies:
                if (!byAI && !UIRectHelper.IsRectOverlap(cardRect, allies.rect)) break;   // 玩家需拖入阵营区
                AddAllAlive(allies, result);
                break;

            case TargetType.AllEnemies:
                if (!byAI && !UIRectHelper.IsRectOverlap(cardRect, foes.rect)) break;
                AddAllAlive(foes, result);
                break;
        }
        return result;
    }

    public static List<Character_Battle> GetCandidates(TargetType type, Character_Battle applier,
                                                CharacterContainer playerSide, CharacterContainer enemySide)
    {
        var result = new List<Character_Battle>();
        if (applier == null) return result;

        CharacterContainer allies = applier.isPlayer ? playerSide : enemySide;
        CharacterContainer foes = applier.isPlayer ? enemySide : playerSide;

        switch (type)
        {
            case TargetType.Self:
                if (!applier.isDeaded) result.Add(applier);
                break;

            case TargetType.SingleAlly:
            case TargetType.AllAllies:
                AddAllAlive(allies, result);
                break;

            case TargetType.SingleEnemy:
            case TargetType.AllEnemies:
                AddAllAlive(foes, result);
                break;
        }
        return result;
    }

    private static bool IsValidPick(CharacterContainer side, Character_Battle picked)
        => picked != null && !picked.isDeaded && side.characters.Contains(picked);

    private static void FirstOverlapHit(RectTransform cardRect, CharacterContainer side, List<Character_Battle> result)
    {
        for (int i = 0; i < side.rectTransforms.Count; i++)
        {
            if (side.characters[i].isDeaded) continue;
            if (UIRectHelper.IsRectOverlap(cardRect, side.rectTransforms[i]))
            {
                result.Add(side.characters[i]);
                return;
            }
        }
    }

    private static void AddAllAlive(CharacterContainer side, List<Character_Battle> result)
    {
        for (int i = 0; i < side.characters.Count; i++)
            if (!side.characters[i].isDeaded) result.Add(side.characters[i]);
    }
}
