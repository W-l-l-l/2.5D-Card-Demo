using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 存档页: 浏览各槽位的角色卡组/背包/五行气/属性.
    /// 默认只读, 勾选"允许编辑"后才写回, 写回前自动备份 .bak.
    /// </summary>
    public class SaveWorkbenchView
    {
        private const int MaxSlots = 10;
        private static readonly string[] QiNames = { "空", "金", "木", "水", "火", "土" };

        private string _root;
        private int _slotIndex;
        private CardSaveData _data;
        private bool _allowEdit;
        private string _status = "";
        private string _manualRoot = "";

        private readonly Dictionary<int, CardItemSO> _cardMap = new Dictionary<int, CardItemSO>();
        private readonly Dictionary<int, string> _itemNames = new Dictionary<int, string>();
        private readonly Dictionary<int, string> _charNames = new Dictionary<int, string>();

        private Vector2 _scroll;
        private string[] _slotNames = new string[0];

        public SaveWorkbenchView()
        {
            ReloadIndexes();
            _root = ResolveRoot();
            BuildSlotNames();
            LoadSlot(0);
        }

        public void Dispose() { }

        /// <summary>重新解析存档根目录, 清空缓存.</summary>
        public void Refresh()
        {
            _root = ResolveRoot();
            ReloadIndexes();
            BuildSlotNames();
            LoadSlot(_slotIndex);
        }

        // ------------------------------------------------------------------
        // 路径与读取
        // ------------------------------------------------------------------

        /// <summary>存档根目录由共用工具解析, 保持与角色页同一来源.</summary>
        private static string ResolveRoot() => WorkshopGUI.ResolveSaveRoot();

        private string FilePath(int slot) => WorkshopGUI.SaveFilePath(_root, slot);

        private void LoadSlot(int slot)
        {
            _slotIndex = slot;
            _data = null;
            BuildSlotNames();

            string path = FilePath(slot);
            if (string.IsNullOrEmpty(path))
            {
                _status = "未解析到存档目录";
                return;
            }

            if (!File.Exists(path))
            {
                _status = "文件不存在: " + path;
                return;
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                _data = JsonUtility.FromJson<CardSaveData>(json);

                if (_data == null)
                {
                    _status = "解析失败";
                    return;
                }

                // JsonUtility 对缺字段会给 null, 这里补齐, 避免后面空引用
                if (_data.characters == null) _data.characters = new List<CharacterCardSave>();
                if (_data.itemBags == null) _data.itemBags = new List<CharacterItemSave>();
                if (_data.qiStates == null) _data.qiStates = new List<CharacterQiSave>();
                if (_data.statStates == null) _data.statStates = new List<CharacterStatSave>();
                if (_data.worldCharacters == null) _data.worldCharacters = new List<WorldCharacterSave>();

                for (int i = 0; i < _data.characters.Count; i++)
                {
                    if (_data.characters[i].cards == null)
                        _data.characters[i].cards = new List<CardEntrySave>();
                }

                _status = "已读取 " + path;
            }
            catch (Exception e)
            {
                _status = "读取失败: " + e.Message;
            }
        }

        private void ReloadIndexes()
        {
            _cardMap.Clear();
            foreach (KeyValuePair<int, CardItemSO> pair in WorkshopGUI.LoadCardMap())
                _cardMap[pair.Key] = pair.Value;

            _itemNames.Clear();
            string[] guids = AssetDatabase.FindAssets("t:ItemSO", new[] { "Assets/Data" });
            for (int i = 0; i < guids.Length; i++)
            {
                ItemSO item = AssetDatabase.LoadAssetAtPath<ItemSO>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (item != null) _itemNames[item.Id] = item.itemName;
            }

            _charNames.Clear();
            string[] libGuids = AssetDatabase.FindAssets("t:WorldCharacterLibrarySO");
            for (int i = 0; i < libGuids.Length; i++)
            {
                WorldCharacterLibrarySO lib =
                    AssetDatabase.LoadAssetAtPath<WorldCharacterLibrarySO>(
                        AssetDatabase.GUIDToAssetPath(libGuids[i]));
                if (lib == null || lib.battlePrefabs == null) continue;

                for (int j = 0; j < lib.battlePrefabs.Count; j++)
                {
                    GameObject go = lib.battlePrefabs[j];
                    if (go == null) continue;

                    Character_Battle battle = go.GetComponent<Character_Battle>();
                    if (battle == null || battle.characterId == 0) continue;

                    _charNames[battle.characterId] = string.IsNullOrEmpty(battle.CharacterName)
                        ? go.name
                        : battle.CharacterName;
                }
            }
        }

        // ------------------------------------------------------------------
        // 界面
        // ------------------------------------------------------------------

        public void OnGUI()
        {
            DrawHeader();

            if (_data == null)
            {
                EditorGUILayout.HelpBox(_status, MessageType.Warning);
                DrawPathFallback();
                return;
            }

            DrawSummary();
            EditorGUILayout.LabelField(_status, EditorStyles.miniLabel);

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));

            for (int i = 0; i < _data.characters.Count; i++) DrawCharacter(_data.characters[i]);
            for (int i = 0; i < _data.statStates.Count; i++) DrawStat(_data.statStates[i]);
            if (_data.characters.Count == 0 && _data.statStates.Count == 0)
                EditorGUILayout.HelpBox("这份存档里没有角色数据", MessageType.Info);

            GUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("存档目录", string.IsNullOrEmpty(_root) ? "(未解析)" : _root,
                                       EditorStyles.miniLabel);

            if (GUILayout.Button("打开目录", GUILayout.Width(76f)) && !string.IsNullOrEmpty(_root))
                EditorUtility.RevealInFinder(_root);

            if (GUILayout.Button("重新解析", GUILayout.Width(76f))) Refresh();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            int newSlot = EditorGUILayout.Popup("槽位", _slotIndex, _slotNames, GUILayout.Width(240f));
            if (newSlot != _slotIndex) LoadSlot(newSlot);

            if (GUILayout.Button("重读", GUILayout.Width(60f))) LoadSlot(_slotIndex);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            _allowEdit = EditorGUILayout.ToggleLeft(
                "允许编辑并写回 (默认关闭; 写回前自动备份 .bak)", _allowEdit);

            if (_slotIndex == 0 && _allowEdit)
            {
                EditorGUILayout.HelpBox(
                    "Temp 是临时档, 游戏退出时会被删除。要让改动生效且不被清掉, " +
                    "应改 Save1..Save10 里的正式档, 再在游戏里读档。", MessageType.Warning);
            }

            GUILayout.Space(4f);
        }

        private void BuildSlotNames()
        {
            string[] names = new string[MaxSlots + 1];
            names[0] = "Temp (临时档)" + (File.Exists(FilePath(0)) ? " · 有" : " · 无");

            for (int i = 1; i <= MaxSlots; i++)
                names[i] = "Save" + i + (File.Exists(FilePath(i)) ? " · 有" : " · 无");

            _slotNames = names;
        }

        private void DrawPathFallback()
        {
            GUILayout.BeginHorizontal();
            _manualRoot = EditorGUILayout.TextField("手动指定目录", _manualRoot);
            if (GUILayout.Button("应用", GUILayout.Width(60f)))
            {
                EditorPrefs.SetString("LanJie.DataWorkshop.SaveRoot", _manualRoot);
                Refresh();
            }
            GUILayout.EndHorizontal();
        }

        private void DrawSummary()
        {
            int cardEntries = 0;
            for (int i = 0; i < _data.characters.Count; i++) cardEntries += _data.characters[i].cards.Count;

            GUILayout.BeginHorizontal();
            GUILayout.Label($"版本 v{_data.version}", EditorStyles.miniLabel, GUILayout.Width(70f));
            GUILayout.Label($"角色 {_data.characters.Count}", EditorStyles.miniLabel, GUILayout.Width(70f));
            GUILayout.Label($"卡牌条目 {cardEntries}", EditorStyles.miniLabel, GUILayout.Width(100f));
            GUILayout.Label($"背包 {_data.itemBags.Count}", EditorStyles.miniLabel, GUILayout.Width(70f));
            GUILayout.Label($"世界角色 {_data.worldCharacters.Count}", EditorStyles.miniLabel);
            GUILayout.EndHorizontal();

            if (_allowEdit && GUILayout.Button("写回存档", GUILayout.Height(24f))) WriteBack();
            GUILayout.Space(4f);
        }

        /// <summary>一个角色: 卡组聚合 + 背包 + 五行气.</summary>
        private void DrawCharacter(CharacterCardSave character)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            string name;
            string title = "角色 " + character.characterId +
                           (_charNames.TryGetValue(character.characterId, out name) ? " · " + name : "");

            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

            List<int> ids = CollectIds(character.cards);
            if (ids.Count == 0) EditorGUILayout.LabelField("(没有卡牌)", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++) DrawCardGroup(character, ids[i]);

            DrawBag(character.characterId);
            DrawQi(character.characterId);

            EditorGUILayout.EndVertical();
            GUILayout.Space(2f);
        }

        private static List<int> CollectIds(List<CardEntrySave> cards)
        {
            List<int> ids = new List<int>();
            for (int i = 0; i < cards.Count; i++)
            {
                if (!ids.Contains(cards[i].id)) ids.Add(cards[i].id);
            }
            ids.Sort();
            return ids;
        }

        private void DrawCardGroup(CharacterCardSave character, int cardId)
        {
            int count = 0;
            int inBattle = 0;
            for (int i = 0; i < character.cards.Count; i++)
            {
                if (character.cards[i].id != cardId) continue;
                count++;
                if (character.cards[i].inBattle) inBattle++;
            }

            CardItemSO card;
            _cardMap.TryGetValue(cardId, out card);
            string cardName = card != null ? card.cardName : "(卡池里没有 id " + cardId + ")";
            string cost = card != null ? " · " + card.baseCost + "费" : "";

            GUILayout.BeginHorizontal();
            GUILayout.Label($"{cardName}{cost}", EditorStyles.miniLabel, GUILayout.Width(180f));
            GUILayout.Label($"共 {count} 张", EditorStyles.miniLabel, GUILayout.Width(64f));
            GUILayout.Label($"出战 {inBattle}", EditorStyles.miniLabel, GUILayout.Width(64f));

            if (_allowEdit)
            {
                if (GUILayout.Button("-1", EditorStyles.miniButtonLeft, GUILayout.Width(28f)))
                    ChangeCount(character, cardId, -1);
                if (GUILayout.Button("+1", EditorStyles.miniButtonMid, GUILayout.Width(28f)))
                    ChangeCount(character, cardId, 1);
                if (GUILayout.Button("出战-", EditorStyles.miniButtonMid, GUILayout.Width(42f)))
                    ChangeBattle(character, cardId, -1);
                if (GUILayout.Button("出战+", EditorStyles.miniButtonRight, GUILayout.Width(42f)))
                    ChangeBattle(character, cardId, 1);
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void DrawBag(int characterId)
        {
            CharacterItemSave bag = FindBag(characterId);
            if (bag == null || bag.items.Count == 0) return;

            GUILayout.Label("背包", EditorStyles.miniBoldLabel);
            for (int i = 0; i < bag.items.Count; i++)
            {
                ItemEntrySave e = bag.items[i];
                string name;
                if (!_itemNames.TryGetValue(e.id, out name)) name = "(未知物品 " + e.id + ")";

                GUILayout.BeginHorizontal();
                GUILayout.Label($"    {name}", EditorStyles.miniLabel, GUILayout.Width(180f));
                GUILayout.Label("× " + e.count, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
        }

        private void DrawQi(int characterId)
        {
            CharacterQiSave qi = FindQi(characterId);
            if (qi == null || qi.qi.Count == 0) return;

            GUILayout.Label("五行气", EditorStyles.miniBoldLabel);

            GUILayout.BeginHorizontal();
            for (int i = 0; i < qi.qi.Count; i++)
            {
                QiEntrySave e = qi.qi[i];
                int index = e.elementType >= 0 && e.elementType < QiNames.Length ? e.elementType : 0;
                GUILayout.Label($"{QiNames[index]} {e.currentValue:0.#}/{e.maxValue:0.#}",
                                EditorStyles.miniLabel, GUILayout.Width(86f));
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void DrawStat(CharacterStatSave stat)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            string name;
            string title = "属性 " + stat.characterId +
                           (_charNames.TryGetValue(stat.characterId, out name) ? " · " + name : "");
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

            if (!_allowEdit)
            {
                EditorGUILayout.LabelField(
                    $"气血 {stat.currentHealth:0.#}/{stat.maxHp:0.#}   攻击 {stat.attack:0.#}   " +
                    $"防御 {stat.defence:0.#}   速度 {stat.speed:0.#}", EditorStyles.miniLabel);
                EditorGUILayout.LabelField(
                    $"暴击 {stat.critChance:0.##}   暴伤 {stat.critDamage:0.##}   " +
                    $"灵力 {stat.maxMana:0.#}   回灵 {stat.manaRegen:0.#}", EditorStyles.miniLabel);
                EditorGUILayout.LabelField(
                    $"增伤 {stat.damageBoost:0.##}   减伤 {stat.damageResist:0.##}", EditorStyles.miniLabel);
            }
            else
            {
                stat.maxHp = EditorGUILayout.FloatField("最大气血", stat.maxHp);
                stat.currentHealth = EditorGUILayout.FloatField("当前气血", stat.currentHealth);
                stat.attack = EditorGUILayout.FloatField("攻击", stat.attack);
                stat.defence = EditorGUILayout.FloatField("防御", stat.defence);
                stat.speed = EditorGUILayout.FloatField("速度", stat.speed);
                stat.critChance = EditorGUILayout.FloatField("暴击率", stat.critChance);
                stat.critDamage = EditorGUILayout.FloatField("暴击伤害", stat.critDamage);
                stat.maxMana = EditorGUILayout.FloatField("最大灵力", stat.maxMana);
                stat.manaRegen = EditorGUILayout.FloatField("回灵", stat.manaRegen);
                stat.damageBoost = EditorGUILayout.FloatField("增伤", stat.damageBoost);
                stat.damageResist = EditorGUILayout.FloatField("减伤", stat.damageResist);
            }

            EditorGUILayout.EndVertical();
            GUILayout.Space(2f);
        }

        // ------------------------------------------------------------------
        // 编辑与写回
        // ------------------------------------------------------------------

        private void ChangeCount(CharacterCardSave character, int cardId, int delta)
        {
            if (delta > 0)
            {
                bool inBattle = false;
                for (int i = 0; i < character.cards.Count; i++)
                {
                    if (character.cards[i].id == cardId) inBattle = character.cards[i].inBattle;
                }

                character.cards.Add(new CardEntrySave { id = cardId, inBattle = inBattle });
                return;
            }

            for (int i = character.cards.Count - 1; i >= 0; i--)
            {
                if (character.cards[i].id == cardId)
                {
                    character.cards.RemoveAt(i);
                    return;
                }
            }
        }

        private void ChangeBattle(CharacterCardSave character, int cardId, int delta)
        {
            int inBattle = 0;
            int total = 0;
            for (int i = 0; i < character.cards.Count; i++)
            {
                if (character.cards[i].id != cardId) continue;
                total++;
                if (character.cards[i].inBattle) inBattle++;
            }

            int target = Mathf.Clamp(inBattle + delta, 0, total);

            for (int i = 0, k = 0; i < character.cards.Count; i++)
            {
                if (character.cards[i].id != cardId) continue;
                character.cards[i].inBattle = k < target;
                k++;
            }
        }

        private void WriteBack()
        {
            if (!_allowEdit || _data == null) return;

            string path = FilePath(_slotIndex);
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                if (File.Exists(path))
                {
                    string backup = path + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    File.Copy(path, backup, true);
                    _status = "已备份 -> " + Path.GetFileName(backup);
                }

                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? _root);
                File.WriteAllText(path, JsonUtility.ToJson(_data, true), new UTF8Encoding(false));
                _status = "已写回 " + path;
                BuildSlotNames();
                Debug.Log("[数据工坊] " + _status);
            }
            catch (Exception e)
            {
                _status = "写回失败: " + e.Message;
                Debug.LogError("[数据工坊] " + _status);
            }
        }

        private CharacterItemSave FindBag(int characterId)
        {
            for (int i = 0; i < _data.itemBags.Count; i++)
                if (_data.itemBags[i].characterId == characterId) return _data.itemBags[i];
            return null;
        }

        private CharacterQiSave FindQi(int characterId)
        {
            for (int i = 0; i < _data.qiStates.Count; i++)
                if (_data.qiStates[i].characterId == characterId) return _data.qiStates[i];
            return null;
        }
    }
}
