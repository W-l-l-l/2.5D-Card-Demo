using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>名册一条: 一个战斗角色.</summary>
    public class RosterEntry
    {
        public int id;
        public string name;
        public string path;
        public GameObject prefab;
        public Sprite avatar;
        public bool isPlayerTag;
    }

    /// <summary>一支世界队伍: 一个世界 prefab 上的 Character.team.</summary>
    public class WorldTeamEntry
    {
        public int kindId;
        public string prefabName;
        public string path;
        public GameObject prefab;
        public Character character;
        public readonly List<int> instanceIds = new List<int>();
    }

    /// <summary>
    /// 数据工坊共享上下文: 角色页与队伍页共用的一次扫盘结果.
    /// 只读缓存, 不写任何资产; 需要最新数据时由调用方显式 Refresh.
    /// </summary>
    public class WorkshopContext
    {
        private const int MaxSlots = 10;

        public WorldCharacterLibrarySO Library { get; private set; }
        public StatSeedSO StatSeed { get; private set; }
        public DeckSeedSO DeckSeed { get; private set; }
        public WorldSeedSO WorldSeed { get; private set; }
        public string SaveRoot { get; private set; }

        public readonly List<RosterEntry> Roster = new List<RosterEntry>();
        public readonly Dictionary<int, int> IdCount = new Dictionary<int, int>();
        public readonly List<WorldTeamEntry> Teams = new List<WorldTeamEntry>();
        public readonly List<CardItemSO> CardList = new List<CardItemSO>();
        public readonly Dictionary<int, CardItemSO> CardMap = new Dictionary<int, CardItemSO>();

        private string[] _slotNames = new string[0];

        /// <summary>槽位下拉用名称, 0 = Temp.</summary>
        public string[] SlotNames => _slotNames;

        /// <summary>扫盘并重建全部缓存.</summary>
        public void Refresh()
        {
            Library = FindAsset<WorldCharacterLibrarySO>();
            StatSeed = FindAsset<StatSeedSO>();
            DeckSeed = FindAsset<DeckSeedSO>();
            WorldSeed = FindAsset<WorldSeedSO>();
            SaveRoot = WorkshopGUI.ResolveSaveRoot();

            BuildRoster();
            BuildTeams();
            BuildCards();
            BuildSlotNames();
        }

        private static T FindAsset<T>() where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            if (guids.Length == 0) return null;

            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private void BuildRoster()
        {
            Roster.Clear();
            IdCount.Clear();

            if (Library == null || Library.battlePrefabs == null) return;

            for (int i = 0; i < Library.battlePrefabs.Count; i++)
            {
                GameObject go = Library.battlePrefabs[i];
                if (go == null) continue;

                Character_Battle battle = go.GetComponent<Character_Battle>();
                if (battle == null) continue;

                Roster.Add(new RosterEntry
                {
                    id = battle.characterId,
                    name = string.IsNullOrEmpty(battle.CharacterName) ? go.name : battle.CharacterName,
                    path = AssetDatabase.GetAssetPath(go),
                    prefab = go,
                    avatar = battle.AvatarSprite,
                    isPlayerTag = battle.isPlayer
                });

                IdCount.TryGetValue(battle.characterId, out int n);
                IdCount[battle.characterId] = n + 1;
            }

            Roster.Sort((a, b) => a.id.CompareTo(b.id));
        }

        /// <summary>按 Library.kinds 建队伍集合; 同一 prefab 只保留第一条.</summary>
        private void BuildTeams()
        {
            Teams.Clear();
            if (Library == null || Library.kinds == null) return;

            for (int i = 0; i < Library.kinds.Count; i++)
            {
                WorldKindEntry kind = Library.kinds[i];
                if (kind == null || kind.prefab == null) continue;

                bool duplicated = false;
                for (int t = 0; t < Teams.Count; t++)
                {
                    if (Teams[t].prefab == kind.prefab) duplicated = true;
                }
                if (duplicated) continue;

                Character character = kind.prefab.GetComponent<Character>();
                if (character == null) continue;

                WorldTeamEntry entry = new WorldTeamEntry
                {
                    kindId = kind.kindId,
                    prefabName = kind.prefab.name,
                    path = AssetDatabase.GetAssetPath(kind.prefab),
                    prefab = kind.prefab,
                    character = character
                };

                if (WorldSeed != null && WorldSeed.rows != null)
                {
                    for (int r = 0; r < WorldSeed.rows.Count; r++)
                    {
                        WorldCharacterSave row = WorldSeed.rows[r];
                        if (row != null && row.kindId == kind.kindId) entry.instanceIds.Add(row.id);
                    }
                }

                Teams.Add(entry);
            }

            Teams.Sort((a, b) => a.kindId.CompareTo(b.kindId));
        }

        private void BuildCards()
        {
            CardList.Clear();
            CardMap.Clear();

            foreach (KeyValuePair<int, CardItemSO> kv in WorkshopGUI.LoadCardMap())
            {
                CardList.Add(kv.Value);
                CardMap[kv.Key] = kv.Value;
            }
            CardList.Sort((a, b) => a.id.CompareTo(b.id));
        }

        private void BuildSlotNames()
        {
            string[] names = new string[MaxSlots + 1];
            names[0] = "Temp (临时档)" + (System.IO.File.Exists(SavePath(0)) ? " · 有" : " · 无");

            for (int i = 1; i <= MaxSlots; i++)
                names[i] = "Save" + i + (System.IO.File.Exists(SavePath(i)) ? " · 有" : " · 无");

            _slotNames = names;
        }

        /// <summary>槽位存档路径; 0 = Temp.</summary>
        public string SavePath(int slot) => WorkshopGUI.SaveFilePath(SaveRoot, slot);

        /// <summary>按 characterId 取名册条目.</summary>
        public RosterEntry FindEntry(int characterId)
        {
            for (int i = 0; i < Roster.Count; i++)
                if (Roster[i].id == characterId) return Roster[i];
            return null;
        }

        /// <summary>属性种子行下标, 没有返回 -1.</summary>
        public int StatRowIndex(int characterId)
        {
            if (StatSeed == null || StatSeed.rows == null) return -1;

            for (int i = 0; i < StatSeed.rows.Count; i++)
                if (StatSeed.rows[i] != null && StatSeed.rows[i].characterId == characterId) return i;
            return -1;
        }

        /// <summary>卡组种子行下标, 没有返回 -1.</summary>
        public int DeckRowIndex(int characterId)
        {
            if (DeckSeed == null || DeckSeed.rows == null) return -1;

            for (int i = 0; i < DeckSeed.rows.Count; i++)
            {
                DeckSeedSO.Row row = DeckSeed.rows[i];
                if (row != null && row.characterId == characterId) return i;
            }
            return -1;
        }

        /// <summary>取某角色的属性种子行, 没有返回 null.</summary>
        public CharacterStatSave GetStats(int characterId)
        {
            int index = StatRowIndex(characterId);
            return index < 0 ? null : StatSeed.rows[index];
        }

        /// <summary>取某角色的卡组种子行, 没有返回 null.</summary>
        public DeckSeedSO.Row GetDeckRow(int characterId)
        {
            int index = DeckRowIndex(characterId);
            return index < 0 ? null : DeckSeed.rows[index];
        }

        /// <summary>把指定世界 prefab 的 team.members 读成 characterId 列表.</summary>
        public void ReadTeamMembers(WorldTeamEntry team, List<int> result)
        {
            result.Clear();
            if (team == null || team.character == null) return;

            Character_Team group = team.character.team;
            if (group == null || group.members == null) return;

            for (int i = 0; i < group.members.Count; i++)
            {
                GameObject member = group.members[i];
                if (member == null) continue;

                Character_Battle battle = member.GetComponent<Character_Battle>();
                if (battle == null || battle.characterId == 0) continue;

                result.Add(battle.characterId);
            }
        }
    }
}
