using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 角色页: 名册 / 名字头像 / 属性种子 / 卡组种子.
    /// 队伍不在这里管, 见 TeamWorkbenchView.
    /// </summary>
    public class CharacterWorkbenchView
    {
        private const float RosterWidth = 300f;

        private static readonly string[] StatLabels =
        {
            "最大气血", "当前气血", "攻击", "防御", "速度",
            "暴击率", "暴击伤害", "最大灵力", "回灵", "增伤", "减伤"
        };

        private static readonly string[] StatFields =
        {
            "maxHp", "currentHealth", "attack", "defence", "speed",
            "critChance", "critDamage", "maxMana", "manaRegen", "damageBoost", "damageResist"
        };

        private readonly EditorWindow _host;
        private readonly WorkshopContext _ctx;
        private readonly List<string> _issues = new List<string>();

        private RosterEntry _selected;
        private SerializedObject _battleSo;
        private SerializedObject _statSo;
        private SerializedObject _deckSo;
        private int _statRow = -1;
        private int _deckRow = -1;

        private int _addCardIndex;
        private Vector2 _rosterScroll;
        private Vector2 _detailScroll;
        private GUIStyle _rowStyle;

        public CharacterWorkbenchView(EditorWindow host, WorkshopContext context)
        {
            _host = host;
            _ctx = context;
            Refresh();
        }

        /// <summary>重扫盘并保持选中.</summary>
        public void Refresh()
        {
            _ctx.Refresh();
            Reload();
        }

        /// <summary>只用已有缓存重绑, 不重扫盘.</summary>
        public void Reload()
        {
            int keepId = _selected != null ? _selected.id : 0;
            _selected = null;
            _battleSo = null;
            _statSo = null;
            _deckSo = null;

            RosterEntry entry = keepId != 0 ? _ctx.FindEntry(keepId) : null;
            if (entry == null && _ctx.Roster.Count > 0) entry = _ctx.Roster[0];

            if (entry != null) Bind(entry);
            else BuildIssues();
        }

        public void Dispose()
        {
            _selected = null;
            _battleSo = null;
            _statSo = null;
            _deckSo = null;
        }

        /// <summary>供队伍页跳转: 选中指定角色并提示宿主重绘.</summary>
        public void SelectCharacter(int characterId)
        {
            RosterEntry entry = _ctx.FindEntry(characterId);
            if (entry == null) return;

            Bind(entry);
            _host?.Repaint();
        }

        private void Bind(RosterEntry entry)
        {
            _selected = entry;

            Character_Battle battle = entry.prefab != null ? entry.prefab.GetComponent<Character_Battle>() : null;
            _battleSo = battle != null ? new SerializedObject(battle) : null;

            _statRow = _ctx.StatRowIndex(entry.id);
            _statSo = _ctx.StatSeed != null ? new SerializedObject(_ctx.StatSeed) : null;

            _deckRow = _ctx.DeckRowIndex(entry.id);
            _deckSo = _ctx.DeckSeed != null ? new SerializedObject(_ctx.DeckSeed) : null;

            BuildIssues();
            _host?.Repaint();
        }

        // ------------------------------------------------------------------
        // 左侧名册
        // ------------------------------------------------------------------

        public void OnGUI()
        {
            GUILayout.BeginHorizontal();
            DrawRoster();
            DrawDetail();
            GUILayout.EndHorizontal();
        }

        private void DrawRoster()
        {
            GUILayout.BeginVertical(GUILayout.Width(RosterWidth));

            GUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"名册 {_ctx.Roster.Count} 人", EditorStyles.boldLabel);
            if (GUILayout.Button("刷新", GUILayout.Width(48f))) Refresh();
            GUILayout.EndHorizontal();

            _rosterScroll = GUILayout.BeginScrollView(_rosterScroll, GUILayout.ExpandHeight(true));

            for (int i = 0; i < _ctx.Roster.Count; i++) DrawRosterRow(_ctx.Roster[i], i);

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawRosterRow(RosterEntry entry, int index)
        {
            if (_rowStyle == null)
                _rowStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft };

            Rect row = GUILayoutUtility.GetRect(0f, 30f, GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                if (entry == _selected)
                    EditorGUI.DrawRect(row, new Color(0.24f, 0.45f, 0.72f, 0.55f));
                else if (index % 2 == 0)
                    EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, 0.03f));
            }

            Rect avatarRect = new Rect(row.x + 4f, row.y + 2f, 26f, 26f);
            if (entry.avatar != null)
            {
                WorkshopGUI.DrawSprite(avatarRect, entry.avatar, Color.white);
            }
            else
            {
                EditorGUI.DrawRect(avatarRect, new Color(0.22f, 0.22f, 0.24f));
                GUI.Label(avatarRect, "无", EditorStyles.centeredGreyMiniLabel);
            }

            _ctx.IdCount.TryGetValue(entry.id, out int dup);
            string flag = dup > 1 ? "! " : "";
            string text = $"{flag}{entry.id}  {entry.name}";

            Color old = _rowStyle.normal.textColor;
            _rowStyle.normal.textColor = dup > 1 ? new Color(0.95f, 0.55f, 0.45f)
                                                : EditorStyles.label.normal.textColor;

            GUI.Label(new Rect(row.x + 36f, row.y, row.width - 40f, row.height), text, _rowStyle);
            _rowStyle.normal.textColor = old;

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                row.Contains(Event.current.mousePosition))
            {
                Bind(entry);
                Event.current.Use();
            }
        }

        // ------------------------------------------------------------------
        // 右侧详情
        // ------------------------------------------------------------------

        private void DrawDetail()
        {
            GUILayout.BeginVertical();

            if (_selected == null)
            {
                EditorGUILayout.HelpBox("左侧选一个角色", MessageType.Info);
                GUILayout.EndVertical();
                return;
            }

            _detailScroll = GUILayout.BeginScrollView(_detailScroll, GUILayout.ExpandHeight(true));

            DrawIdentity();
            DrawIssues();
            DrawStats();
            DrawDeckSeed();

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawIdentity()
        {
            WorkshopGUI.Section("身份 (写在战斗 prefab 上)");
            EditorGUILayout.LabelField("prefab", _selected.path, EditorStyles.miniLabel);

            if (_battleSo == null)
            {
                EditorGUILayout.HelpBox("该资产上没有 Character_Battle 组件", MessageType.Error);
                return;
            }

            _battleSo.Update();

            SerializedProperty nameProp = _battleSo.FindProperty("CharacterName");
            if (nameProp != null) EditorGUILayout.PropertyField(nameProp, new GUIContent("角色名"));

            GUILayout.BeginHorizontal();
            SerializedProperty avatar = _battleSo.FindProperty("AvatarSprite");
            if (avatar != null) EditorGUILayout.PropertyField(avatar, new GUIContent("头像"), GUILayout.Width(240f));

            Rect previewRect = GUILayoutUtility.GetRect(64f, 64f, GUILayout.Width(64f), GUILayout.Height(64f));
            if (_selected.avatar != null) WorkshopGUI.DrawSprite(previewRect, _selected.avatar, Color.white);
            else EditorGUI.DrawRect(previewRect, new Color(0.2f, 0.2f, 0.22f));
            GUILayout.EndHorizontal();

            SerializedProperty all = _battleSo.FindProperty("AllSprite");
            if (all != null) EditorGUILayout.PropertyField(all, new GUIContent("全身立绘"));

            if (_battleSo.ApplyModifiedProperties())
            {
                Character_Battle battle = _selected.prefab.GetComponent<Character_Battle>();
                _selected.name = string.IsNullOrEmpty(battle.CharacterName) ? _selected.prefab.name : battle.CharacterName;
                _selected.avatar = battle.AvatarSprite;
                EditorUtility.SetDirty(battle);
                BuildIssues();
            }
        }

        private void DrawIssues()
        {
            if (_issues.Count == 0)
            {
                EditorGUILayout.HelpBox("校验通过", MessageType.Info);
                return;
            }

            int shown = Mathf.Min(_issues.Count, 5);
            for (int i = 0; i < shown; i++)
            {
                string text = _issues[i];
                MessageType type = text.StartsWith("错误") ? MessageType.Error
                                 : text.StartsWith("警告") ? MessageType.Warning
                                 : MessageType.Info;
                EditorGUILayout.HelpBox(text, type);
            }
        }

        private void DrawStats()
        {
            WorkshopGUI.Section("基础属性 (StatSeed, 只影响新档)");

            if (_statSo == null)
            {
                EditorGUILayout.HelpBox("找不到 StatSeedSO", MessageType.Warning);
                return;
            }

            if (_statRow < 0)
            {
                EditorGUILayout.HelpBox("该角色没有属性种子行, 新档会用 0 值", MessageType.Warning);
                if (GUILayout.Button("新增一行属性种子")) AddStatRow();
                return;
            }

            _statSo.Update();
            SerializedProperty row = _statSo.FindProperty("rows").GetArrayElementAtIndex(_statRow);

            EditorGUILayout.LabelField("characterId " + _selected.id, EditorStyles.miniLabel);

            for (int i = 0; i < StatFields.Length; i++)
            {
                SerializedProperty p = row.FindPropertyRelative(StatFields[i]);
                if (p != null) EditorGUILayout.PropertyField(p, new GUIContent(StatLabels[i]));
            }

            if (_statSo.ApplyModifiedProperties()) BuildIssues();
        }

        private void AddStatRow()
        {
            _statSo.Update();
            SerializedProperty rows = _statSo.FindProperty("rows");
            int index = rows.arraySize;
            rows.InsertArrayElementAtIndex(index);

            SerializedProperty row = rows.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("characterId").intValue = _selected.id;
            row.FindPropertyRelative("maxHp").floatValue = 100f;
            row.FindPropertyRelative("attack").floatValue = 10f;
            row.FindPropertyRelative("defence").floatValue = 5f;
            row.FindPropertyRelative("speed").floatValue = 10f;
            row.FindPropertyRelative("critChance").floatValue = 0.05f;
            row.FindPropertyRelative("critDamage").floatValue = 1.5f;
            row.FindPropertyRelative("maxMana").floatValue = 100f;
            row.FindPropertyRelative("manaRegen").floatValue = 10f;
            row.FindPropertyRelative("currentHealth").floatValue = 0f;

            _statSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(_ctx.StatSeed);
            AssetDatabase.SaveAssets();

            _statRow = index;
            BuildIssues();
        }

        private void DrawDeckSeed()
        {
            WorkshopGUI.Section("初始卡组 (DeckSeed, 只影响新档)");

            if (_deckSo == null)
            {
                EditorGUILayout.HelpBox("找不到 DeckSeedSO", MessageType.Warning);
                return;
            }

            if (_deckRow < 0)
            {
                EditorGUILayout.HelpBox("该角色没有卡组种子行, 新档会是空卡组", MessageType.Warning);
                if (GUILayout.Button("新增一行卡组种子")) AddDeckRow();
                return;
            }

            _deckSo.Update();
            SerializedProperty rows = _deckSo.FindProperty("rows");
            SerializedProperty row = rows.GetArrayElementAtIndex(_deckRow);
            SerializedProperty cards = row.FindPropertyRelative("cards");

            List<int> ids = AggregateIds(cards);
            int battleTotal = 0;
            for (int i = 0; i < cards.arraySize; i++)
                if (cards.GetArrayElementAtIndex(i).FindPropertyRelative("inBattle").boolValue) battleTotal++;

            EditorGUILayout.LabelField($"共 {cards.arraySize} 张 · 出战 {battleTotal} 张", EditorStyles.miniLabel);
            if (ids.Count == 0) EditorGUILayout.LabelField("(空卡组)", EditorStyles.miniLabel);

            for (int i = 0; i < ids.Count; i++) DrawDeckGroup(cards, ids[i]);

            GUILayout.BeginHorizontal();
            if (_ctx.CardList.Count > 0)
            {
                _addCardIndex = EditorGUILayout.Popup(_addCardIndex, BuildCardNames(), GUILayout.Width(240f));
                if (GUILayout.Button("＋ 加一张", GUILayout.Width(80f))) AddDeckCard(cards);
            }
            GUILayout.EndHorizontal();

            if (_deckSo.ApplyModifiedProperties()) BuildIssues();
        }

        private void DrawDeckGroup(SerializedProperty cards, int cardId)
        {
            int count = CountId(cards, cardId);
            int battle = CountBattle(cards, cardId);

            _ctx.CardMap.TryGetValue(cardId, out CardItemSO card);

            GUILayout.BeginHorizontal();
            GUILayout.Label(card != null ? card.cardName : "(未知卡 " + cardId + ")",
                            EditorStyles.miniLabel, GUILayout.Width(200f));
            GUILayout.Label($"共 {count}", EditorStyles.miniLabel, GUILayout.Width(56f));
            GUILayout.Label($"出战 {battle}", EditorStyles.miniLabel, GUILayout.Width(64f));

            if (GUILayout.Button("-1", EditorStyles.miniButtonLeft, GUILayout.Width(28f)))
                RemoveDeckCard(cards, cardId);
            if (GUILayout.Button("+1", EditorStyles.miniButtonMid, GUILayout.Width(28f)))
                InsertDeckCard(cards, cardId, battle > 0);
            if (GUILayout.Button("出战-", EditorStyles.miniButtonMid, GUILayout.Width(42f)))
                SetBattleCount(cards, cardId, battle - 1);
            if (GUILayout.Button("出战+", EditorStyles.miniButtonRight, GUILayout.Width(42f)))
                SetBattleCount(cards, cardId, battle + 1);

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void AddDeckRow()
        {
            _deckSo.Update();
            SerializedProperty rows = _deckSo.FindProperty("rows");
            int index = rows.arraySize;
            rows.InsertArrayElementAtIndex(index);

            SerializedProperty row = rows.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("characterId").intValue = _selected.id;
            row.FindPropertyRelative("cards").ClearArray();

            _deckSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(_ctx.DeckSeed);
            AssetDatabase.SaveAssets();

            _deckRow = index;
            BuildIssues();
        }

        private static List<int> AggregateIds(SerializedProperty cards)
        {
            List<int> ids = new List<int>();
            for (int i = 0; i < cards.arraySize; i++)
            {
                int id = cards.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue;
                if (!ids.Contains(id)) ids.Add(id);
            }
            ids.Sort();
            return ids;
        }

        private static int CountId(SerializedProperty cards, int cardId)
        {
            int n = 0;
            for (int i = 0; i < cards.arraySize; i++)
                if (cards.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue == cardId) n++;
            return n;
        }

        private static int CountBattle(SerializedProperty cards, int cardId)
        {
            int n = 0;
            for (int i = 0; i < cards.arraySize; i++)
            {
                SerializedProperty e = cards.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("id").intValue != cardId) continue;
                if (e.FindPropertyRelative("inBattle").boolValue) n++;
            }
            return n;
        }

        private void InsertDeckCard(SerializedProperty cards, int cardId, bool inBattle)
        {
            int index = cards.arraySize;
            cards.InsertArrayElementAtIndex(index);

            SerializedProperty e = cards.GetArrayElementAtIndex(index);
            e.FindPropertyRelative("id").intValue = cardId;
            e.FindPropertyRelative("inBattle").boolValue = inBattle;
        }

        private void RemoveDeckCard(SerializedProperty cards, int cardId)
        {
            for (int i = cards.arraySize - 1; i >= 0; i--)
            {
                if (cards.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue != cardId) continue;
                cards.DeleteArrayElementAtIndex(i);
                return;
            }
        }

        private void SetBattleCount(SerializedProperty cards, int cardId, int target)
        {
            int count = CountId(cards, cardId);
            target = Mathf.Clamp(target, 0, count);

            for (int i = 0, k = 0; i < cards.arraySize; i++)
            {
                SerializedProperty e = cards.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("id").intValue != cardId) continue;
                e.FindPropertyRelative("inBattle").boolValue = k < target;
                k++;
            }
        }

        private void AddDeckCard(SerializedProperty cards)
        {
            int index = Mathf.Clamp(_addCardIndex, 0, _ctx.CardList.Count - 1);
            InsertDeckCard(cards, _ctx.CardList[index].id, true);
        }

        private string[] BuildCardNames()
        {
            string[] names = new string[_ctx.CardList.Count];
            for (int i = 0; i < _ctx.CardList.Count; i++)
                names[i] = _ctx.CardList[i].id + " " + _ctx.CardList[i].cardName;
            return names;
        }

        // ------------------------------------------------------------------
        // 校验
        // ------------------------------------------------------------------

        private void BuildIssues()
        {
            _issues.Clear();
            if (_selected == null) return;

            if (_selected.id <= 0) _issues.Add("错误 · characterId 必须大于 0");

            if (_ctx.IdCount.TryGetValue(_selected.id, out int dup) && dup > 1)
                _issues.Add($"错误 · characterId {_selected.id} 重复 {dup} 次, 存档与卡组会串");

            if (_statRow < 0) _issues.Add("警告 · 没有属性种子行, 新档该角色属性全 0");
            if (_deckRow < 0) _issues.Add("警告 · 没有卡组种子行, 新档该角色空卡组");
            if (string.IsNullOrEmpty(_selected.name)) _issues.Add("警告 · 角色名为空");
        }
    }
}
