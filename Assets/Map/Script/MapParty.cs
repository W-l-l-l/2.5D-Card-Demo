using System.Collections.Generic;
using UnityEngine;

/// <summary>秘境内的队伍操作: 回血, 扣血, 给材料. 休息节点与事件节点共用.</summary>
public static class MapParty
{
    /// <summary>队伍为空时的兜底对象.</summary>
    public const int FallbackCharacter = 1;

    /// <summary>取玩家队伍存档行, 没有返回 null.</summary>
    public static WorldCharacterSave TeamRow()
    {
        return WorldCharacterRepository.Get(WorldCharacterRepository.PlayerId);
    }

    /// <summary>发放对象: 队伍首个成员, 与信息面板注入的 owner 同源.</summary>
    public static int Receiver(WorldCharacterSave row)
    {
        if (row != null && row.teamMembers != null && row.teamMembers.Count > 0 && row.teamMembers[0] > 0)
            return row.teamMembers[0];

        return FallbackCharacter;
    }

    /// <summary>全队按 maxHp 比例回血, 返回实际回血人数.</summary>
    public static int Heal(WorldCharacterSave row, float ratio)
    {
        return ShiftHealth(row, ratio, true);
    }

    /// <summary>全队按 maxHp 比例扣血, 返回实际掉血人数; 最低留 1 血不会扣死.</summary>
    public static int Hurt(WorldCharacterSave row, float ratio)
    {
        return ShiftHealth(row, ratio, false);
    }

    /// <summary>给发放对象加材料并触发界面刷新; 成功返回 true.</summary>
    public static bool GiveMaterial(WorldCharacterSave row, int itemId, int count)
    {
        if (count <= 0) return false;

        ItemSO so = BagRepository.GetItem(itemId);
        if (so == null) return false;

        int receiver = Receiver(row);
        Character_Bag bag = ResolveBag(row, receiver);

        if (bag != null)
        {
            bag.Setup(receiver);        // items 指回 Repository 的 List, 幂等
            bag.AddItems(so, count);    // 发 Changed, Inventory 据此重取
            return true;
        }

        return BagRepository.AddById(receiver, itemId, count);
    }

    /// <summary>物品显示名, 取不到时用 id 兜底.</summary>
    public static string ItemName(int itemId)
    {
        ItemSO so = BagRepository.GetItem(itemId);
        return so != null && !string.IsNullOrEmpty(so.itemName) ? so.itemName : "材料" + itemId;
    }

    /// <summary>按 characterId 找队伍里的背包实例; 拿不到返回 null.</summary>
    private static Character_Bag ResolveBag(WorldCharacterSave row, int characterId)
    {
        if (row == null || row.teamMembers == null || row.teamMembers.Count == 0) return null;

        List<GameObject> prefabs = WorldCharacterRepository.ResolveTeam(row.teamMembers);
        if (prefabs == null) return null;

        for (int i = 0; i < prefabs.Count; i++)
        {
            if (prefabs[i] == null) continue;

            Character_Battle battle = prefabs[i].GetComponent<Character_Battle>();
            if (battle == null || battle.characterId != characterId) continue;

            return battle.bag;
        }

        return null;
    }

    /// <summary>回血与扣血共用: 写库后同步战斗实例并广播.</summary>
    private static int ShiftHealth(WorldCharacterSave row, float ratio, bool heal)
    {
        if (row == null || row.teamMembers == null) return 0;
        if (row.teamMembers.Count == 0 || ratio <= 0f) return 0;

        // ResolveTeam 全或无: 拿不到就只写库, 不广播
        List<GameObject> prefabs = WorldCharacterRepository.ResolveTeam(row.teamMembers);
        int changed = 0;

        for (int i = 0; i < row.teamMembers.Count; i++)
        {
            int characterId = row.teamMembers[i];
            if (characterId <= 0) continue;

            CharacterStatSave stat = StatRepository.GetOrCreate(characterId);
            if (stat == null || stat.maxHp <= 0f) continue;

            // 0 表示旧档没这个字段, 按满血处理
            float current = stat.currentHealth <= 0f ? stat.maxHp : stat.currentHealth;
            if (heal && current >= stat.maxHp) continue;
            if (!heal && current <= 1f) continue;

            float delta = stat.maxHp * ratio;
            StatRepository.SetHealth(characterId, heal ? current + delta : current - delta);

            float after = StatRepository.GetHealth(characterId);
            if (Mathf.Abs(after - current) < 0.01f) continue;   // 被夹住, 实际没变化
            changed++;

            Character_Battle battle = ResolveBattle(prefabs, i);
            if (battle == null) continue;

            if (battle.health != null) battle.health.currentHealth = after;
            EventCenter.CallCharacterHealthChangedEvent(battle);
        }

        return changed;
    }

    /// <summary>按队员下标取战斗实例, 越界返回 null.</summary>
    private static Character_Battle ResolveBattle(List<GameObject> prefabs, int index)
    {
        if (prefabs == null || index < 0 || index >= prefabs.Count) return null;

        GameObject prefab = prefabs[index];
        return prefab == null ? null : prefab.GetComponent<Character_Battle>();
    }
}
