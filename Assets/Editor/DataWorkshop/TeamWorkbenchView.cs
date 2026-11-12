using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 队伍页: 按世界 prefab 列出多支队伍, 逐支管理成员.
    ///
    /// 真相链: 存档 teamMembers -> CharacterGenerator 覆盖 prefab team.members,
    /// 一支队伍模板可能对应多个世界实例(kindId 相同), 所以写回按 kindId 批量.
    /// </summary>
    public class TeamWorkbenchView
    {
        private const float ListWidth = 286f;

        private readonly EditorWindow _host;
        private readonly WorkshopContext _ctx;
        private readonly Action<int> _editCharacter;

        private readonly List<int> _team = new List<int>();
        private readonly List<string> _issues = new List<string>();
        private readonly List<int> _temp = new List<int>();

        private WorldTeamEntry _selected;
        private SerializedObject _teamSo;

        private bool _syncPrefab = true;
        private bool _syncSeed = true;
        private bool _syncSave;

        private int _addMemberIndex;
        private int _slotIndex;
        private string _status = "";

        private bool _delSeed = true;
        private bool _delCurrentSlot = true;
        private bool _delAllSlots;
        private bool _delSnapshot = true;
        private bool _delPrefabAsset;
        private bool _showInstances = true;

        private Vector2 _listScroll;
        private Vector2 _memberScroll;
        private GUIStyle _rowStyle;

        public TeamWorkbenchView(EditorWindow host, WorkshopContext context, Action<int> editCharacter)
        {
            _host = host;
            _ctx = context;
            _editCharacter = editCharacter;
            Refresh();
        }

        public void Refresh()
        {
            _ctx.Refresh();
            Reload();
        }

        /// <summary>只用已有缓存重绑当前选中的队伍, 不重扫盘.</summary>
        public void Reload()
        {
            int keepKind = _selected != null ? _selected.kindId : 0;

            _selected = null;
            _teamSo = null;

            if (_ctx.Teams.Count == 0)
            {
                _team.Clear();
                _issues.Clear();
                _issues.Add("错误 · WorldCharacterLibrary.kinds 里没有带 Character 的 prefab");
                return;
            }

            WorldTeamEntry entry = null;
            for (int i = 0; i < _ctx.Teams.Count; i++)
                if (_ctx.Teams[i].kindId == keepKind) entry = _ctx.Teams[i];

            if (entry == null) entry = _ctx.Teams[0];

            Bind(entry);
        }

        public void Dispose()
        {
            _selected = null;
            _teamSo = null;
        }

        private void Bind(WorldTeamEntry entry)
        {
            _selected = entry;
            _teamSo = entry.character != null ? new SerializedObject(entry.character) : null;
            LoadMembers();
            BuildIssues();
            _host?.Repaint();
        }

        private void LoadMembers()
        {
            _ctx.ReadTeamMembers(_selected, _team);
        }

        /// <summary>刷新后按 kindId 重新选中一支队伍.</summary>
        private void SelectTeam(int kindId)
        {
            for (int i = 0; i < _ctx.Teams.Count; i++)
            {
                if (_ctx.Teams[i].kindId != kindId) continue;

                Bind(_ctx.Teams[i]);
                return;
            }
            Reload();
        }

        // ------------------------------------------------------------------
        // 新增: 实例 / 队伍模板
        // ------------------------------------------------------------------

        /// <summary>A: 用当前模板在出生表加一个世界实例.</summary>
        private void AddInstance()
        {
            if (_selected == null)
            {
                _status = "先选一支队伍";
                return;
            }

            int kindId = _selected.kindId;
            if (!AppendSeedRow(kindId, _team, out int newId, out Vector3 position)) return;

            AssetDatabase.SaveAssets();
            _status = $"已新增实例 id={newId} (kind {kindId}), 队伍 {_team.Count} 人";

            if (_syncSave) AppendSaveRow(newId, kindId, position, _team);

            Debug.Log("[数据工坊] " + _status);
            _ctx.Refresh();
            SelectTeam(kindId);
        }

        /// <summary>B: 复制世界 prefab, 登记新 kind, 再建一个实例.</summary>
        private void CreateTeamTemplate()
        {
            if (_selected == null)
            {
                _status = "先选一支队伍作为模板";
                return;
            }
            if (_ctx.Library == null || _ctx.WorldSeed == null)
            {
                _status = "找不到 WorldCharacterLibrarySO 或 WorldSeedSO";
                return;
            }

            string source = _selected.path;
            if (!EditorUtility.DisplayDialog("新建队伍模板",
                    "将复制 " + _selected.prefabName + " 生成新的世界 prefab, 登记一个新的 kindId, " +
                    "并在出生表新增一个实例。\n复制 Player 会生成第二个玩家类型的世界对象, 建议以敌人 prefab 为模板。",
                    "创建", "取消")) return;

            string folder = Path.GetDirectoryName(source);
            if (!string.IsNullOrEmpty(folder)) folder = folder.Replace('\\', '/');

            string target = AssetDatabase.GenerateUniqueAssetPath(
                folder + "/" + _selected.prefabName + "_New.prefab");

            if (!AssetDatabase.CopyAsset(source, target))
            {
                _status = "复制 prefab 失败: " + target;
                return;
            }

            AssetDatabase.ImportAsset(target);
            GameObject newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(target);
            Character newCharacter = newPrefab != null ? newPrefab.GetComponent<Character>() : null;

            if (newCharacter == null)
            {
                _status = "复制出来的 prefab 上没有 Character 组件: " + target;
                AssetDatabase.DeleteAsset(target);
                return;
            }

            int newKind = NextKindId();

            // 1. 新 prefab 的 team.members
            if (!WriteTeamToCharacter(newCharacter, _team))
            {
                AssetDatabase.DeleteAsset(target);
                return;
            }

            // 2. 登记 kinds
            BackupAsset(_ctx.Library);
            SerializedObject librarySo = new SerializedObject(_ctx.Library);
            librarySo.Update();
            SerializedProperty kinds = librarySo.FindProperty("kinds");
            int kindIndex = kinds.arraySize;
            kinds.InsertArrayElementAtIndex(kindIndex);

            SerializedProperty kind = kinds.GetArrayElementAtIndex(kindIndex);
            kind.FindPropertyRelative("kindId").intValue = newKind;
            kind.FindPropertyRelative("prefab").objectReferenceValue = newPrefab;
            kind.FindPropertyRelative("isPlayer").boolValue = false;

            librarySo.ApplyModifiedProperties();
            EditorUtility.SetDirty(_ctx.Library);
            _ctx.Library.Invalidate();       // 清掉懒建的 kindId -> prefab 索引, 否则本会话找不到新 kind
            AssetDatabase.SaveAssets();

            // 3. 出生表实例行
            if (!AppendSeedRow(newKind, _team, out int newId, out Vector3 position))
            {
                _status += " (kind 已登记, 请手动补出生表行)";
                return;
            }

            AssetDatabase.SaveAssets();

            _ctx.Refresh();
            SelectTeam(newKind);
            _status = $"已新建队伍模板 kind {newKind} / 实例 id {newId} / {Path.GetFileName(target)}";
            Debug.Log("[数据工坊] " + _status);
        }

        /// <summary>下一个可用 kindId.</summary>
        private int NextKindId()
        {
            int max = 0;
            if (_ctx.Library != null && _ctx.Library.kinds != null)
            {
                for (int i = 0; i < _ctx.Library.kinds.Count; i++)
                {
                    WorldKindEntry kind = _ctx.Library.kinds[i];
                    if (kind != null && kind.kindId > max) max = kind.kindId;
                }
            }
            return max + 1;
        }

        /// <summary>给出生表加一行, 返回新 id 与位置.</summary>
        private bool AppendSeedRow(int kindId, List<int> members, out int newId, out Vector3 position)
        {
            newId = 0;
            position = Vector3.zero;

            if (_ctx.WorldSeed == null)
            {
                _status = "找不到 WorldSeedSO";
                return false;
            }

            SerializedObject so = new SerializedObject(_ctx.WorldSeed);
            so.Update();
            SerializedProperty rows = so.FindProperty("rows");
            if (rows == null)
            {
                _status = "WorldSeed 没有 rows 字段";
                return false;
            }

            int maxId = 0;
            Vector3 basePosition = Vector3.zero;

            for (int i = 0; i < rows.arraySize; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                int id = row.FindPropertyRelative("id").intValue;
                if (id > maxId) maxId = id;
                if (row.FindPropertyRelative("kindId").intValue == kindId)
                    basePosition = row.FindPropertyRelative("position").vector3Value;
            }

            newId = maxId + 1;
            position = new Vector3(basePosition.x + 2f, basePosition.y, basePosition.z);

            BackupAsset(_ctx.WorldSeed);

            int index = rows.arraySize;
            rows.InsertArrayElementAtIndex(index);
            SerializedProperty added = rows.GetArrayElementAtIndex(index);
            added.FindPropertyRelative("id").intValue = newId;
            added.FindPropertyRelative("kindId").intValue = kindId;
            added.FindPropertyRelative("position").vector3Value = position;
            added.FindPropertyRelative("defeated").boolValue = false;
            SerializedProperty teamMembers = added.FindPropertyRelative("teamMembers");
            if (teamMembers == null)
            {
                _status = "新增行缺少 teamMembers 字段";
                return false;
            }
            FillIntArray(teamMembers, members);

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(_ctx.WorldSeed);
            return true;
        }

        /// <summary>写某个世界 prefab 的 Character.team.members.</summary>
        private bool WriteTeamToCharacter(Character character, List<int> members)
        {
            for (int i = 0; i < members.Count; i++)
            {
                if (_ctx.FindEntry(members[i]) == null)
                {
                    _status = "成员 " + members[i] + " 不在名册, 未写入";
                    return false;
                }
            }

            SerializedObject so = new SerializedObject(character);
            so.Update();
            SerializedProperty teamProp = so.FindProperty("team");
            SerializedProperty membersProp = teamProp != null ? teamProp.FindPropertyRelative("members") : null;

            if (membersProp == null)
            {
                _status = "找不到 team.members 字段";
                return false;
            }

            membersProp.arraySize = members.Count;
            for (int i = 0; i < members.Count; i++)
                membersProp.GetArrayElementAtIndex(i).objectReferenceValue = _ctx.FindEntry(members[i]).prefab;

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(character);
            return true;
        }

        /// <summary>把一个 int 列表写进 SerializedProperty 数组.</summary>
        private static void FillIntArray(SerializedProperty array, List<int> values)
        {
            array.ClearArray();
            for (int i = 0; i < values.Count; i++)
            {
                array.InsertArrayElementAtIndex(i);
                array.GetArrayElementAtIndex(i).intValue = values[i];
            }
        }

        /// <summary>写文件前先备份资产本体.</summary>
        private static void BackupAsset(ScriptableObject asset)
        {
            if (asset == null) return;

            string assetPath = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(assetPath)) return;

            string root = Directory.GetParent(Application.dataPath).FullName;
            string full = Path.Combine(root, assetPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(full)) return;

            try
            {
                File.Copy(full, full + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"), true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[数据工坊] 资产备份失败: " + e.Message);
            }
        }

        /// <summary>给存档追加一个世界实例行.</summary>
        private void AppendSaveRow(int id, int kindId, Vector3 position, List<int> members)
        {
            string path = _ctx.SavePath(_slotIndex);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _status += " (存档不存在, 已跳过存档写入)";
                return;
            }

            try
            {
                CardSaveData data = JsonUtility.FromJson<CardSaveData>(File.ReadAllText(path, Encoding.UTF8));
                if (data == null) return;
                if (data.worldCharacters == null) data.worldCharacters = new List<WorldCharacterSave>();

                for (int i = 0; i < data.worldCharacters.Count; i++)
                {
                    if (data.worldCharacters[i] == null) continue;
                    if (data.worldCharacters[i].id != id) continue;
                    _status += " (存档已有 id " + id + ", 未重复写)";
                    return;
                }

                if (_slotIndex == 0) _status += " (写的是 Temp 临时档, 退出游戏会被删)";

                data.worldCharacters.Add(new WorldCharacterSave
                {
                    id = id,
                    kindId = kindId,
                    position = position,
                    defeated = false,
                    teamMembers = new List<int>(members)
                });

                File.Copy(path, path + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"), true);
                File.WriteAllText(path, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                _status += " (写存档异常: " + e.Message + ")";
            }
        }

        // ------------------------------------------------------------------
        // 界面
        // ------------------------------------------------------------------

        public void OnGUI()
        {
            GUILayout.BeginHorizontal();
            DrawTeamList();
            DrawMembers();
            GUILayout.EndHorizontal();
        }

        private void DrawTeamList()
        {
            GUILayout.BeginVertical(GUILayout.Width(ListWidth));

            GUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"队伍 {_ctx.Teams.Count} 支", EditorStyles.boldLabel);
            if (GUILayout.Button("刷新", GUILayout.Width(48f))) Refresh();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新增实例", GUILayout.Height(22f))) AddInstance();
            if (GUILayout.Button("＋ 新建模板", GUILayout.Height(22f))) CreateTeamTemplate();
            GUILayout.EndHorizontal();

            EditorGUILayout.LabelField("新增实例 = 出生表加行; 新建模板 = 复制 prefab + 新 kind",
                                       EditorStyles.miniLabel);

            _listScroll = GUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));

            for (int i = 0; i < _ctx.Teams.Count; i++) DrawTeamRow(_ctx.Teams[i], i);

            if (_ctx.Teams.Count == 0)
                EditorGUILayout.HelpBox("WorldCharacterLibrary 的 kinds 里没有可用 prefab", MessageType.Warning);

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawTeamRow(WorldTeamEntry entry, int index)
        {
            if (_rowStyle == null)
                _rowStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft };

            Rect row = GUILayoutUtility.GetRect(0f, 42f, GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                if (entry == _selected)
                    EditorGUI.DrawRect(row, new Color(0.24f, 0.45f, 0.72f, 0.55f));
                else if (index % 2 == 0)
                    EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, 0.03f));
            }

            _ctx.ReadTeamMembers(entry, _temp);
            string instances = entry.instanceIds.Count == 0 ? "无实例" : "实例 " + JoinInts(entry.instanceIds);

            GUI.Label(new Rect(row.x + 8f, row.y + 3f, row.width - 16f, 18f), entry.prefabName, _rowStyle);
            GUI.Label(new Rect(row.x + 8f, row.y + 21f, row.width - 16f, 16f),
                      $"kind {entry.kindId} · {_temp.Count} 人 · {instances}", EditorStyles.miniLabel);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                row.Contains(Event.current.mousePosition))
            {
                Bind(entry);
                Event.current.Use();
            }
        }

        private static string JoinInts(List<int> values)
        {
            if (values == null || values.Count == 0) return "-";

            string text = values[0].ToString();
            for (int i = 1; i < values.Count; i++) text += "," + values[i];
            return text;
        }

        private void DrawMembers()
        {
            GUILayout.BeginVertical();

            if (_selected == null)
            {
                EditorGUILayout.HelpBox("左侧选一支队伍", MessageType.Info);
                GUILayout.EndVertical();
                return;
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label(_selected.prefabName, EditorStyles.boldLabel);
            GUILayout.Label(_selected.path, EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            GUILayout.Label("成员 " + _team.Count + " 人", EditorStyles.miniLabel, GUILayout.Width(80f));
            GUILayout.EndHorizontal();

            EditorGUILayout.HelpBox(
                "成员顺序就是出场顺序, 没有人数上限。运行时 CharacterGenerator 会用存档的 teamMembers " +
                "覆盖 prefab 的 team.members, 所以三处要一起写。", MessageType.Info);

            DrawIssues();

            _memberScroll = GUILayout.BeginScrollView(_memberScroll, GUILayout.ExpandHeight(true));
            DrawMemberRows();
            DrawInstances();
            GUILayout.EndScrollView();

            DrawSyncBar();
            GUILayout.EndVertical();
        }

        private void DrawIssues()
        {
            for (int i = 0; i < _issues.Count; i++)
            {
                string text = _issues[i];
                MessageType type = text.StartsWith("错误") ? MessageType.Error
                                 : text.StartsWith("警告") ? MessageType.Warning
                                 : MessageType.Info;
                EditorGUILayout.HelpBox(text, type);
            }
        }

        private void DrawMemberRows()
        {
            WorkshopGUI.Section("成员");

            if (_team.Count == 0) EditorGUILayout.LabelField("(空队伍)", EditorStyles.miniLabel);

            for (int i = 0; i < _team.Count; i++) DrawMemberRow(i);

            GUILayout.Space(4f);

            GUILayout.BeginHorizontal();
            if (_ctx.Roster.Count > 0)
            {
                _addMemberIndex = EditorGUILayout.Popup(_addMemberIndex, BuildRosterNames(), GUILayout.Width(220f));
                if (GUILayout.Button("＋ 加入队伍", GUILayout.Width(90f)))
                {
                    int index = Mathf.Clamp(_addMemberIndex, 0, _ctx.Roster.Count - 1);
                    _team.Add(_ctx.Roster[index].id);
                    BuildIssues();
                }
            }
            else
            {
                EditorGUILayout.LabelField("名册为空", EditorStyles.miniLabel);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void DrawMemberRow(int index)
        {
            int characterId = _team[index];
            RosterEntry entry = _ctx.FindEntry(characterId);

            GUILayout.BeginHorizontal(EditorStyles.helpBox);

            Rect avatarRect = GUILayoutUtility.GetRect(24f, 24f, GUILayout.Width(24f), GUILayout.Height(24f));
            if (entry != null && entry.avatar != null) WorkshopGUI.DrawSprite(avatarRect, entry.avatar, Color.white);
            else EditorGUI.DrawRect(avatarRect, new Color(0.22f, 0.22f, 0.24f));

            GUILayout.Label(index + ". " + DescribeMember(characterId), EditorStyles.miniLabel, GUILayout.Width(190f));
            GUILayout.Label(DescribeStats(characterId), EditorStyles.miniLabel, GUILayout.Width(230f));
            GUILayout.Label(DescribeDeck(characterId), EditorStyles.miniLabel, GUILayout.Width(120f));

            if (entry == null)
            {
                GUILayout.Label("不在名册", EditorStyles.miniLabel);
            }
            else if (GUILayout.Button("编辑", EditorStyles.miniButtonLeft, GUILayout.Width(44f)))
            {
                _editCharacter?.Invoke(characterId);
            }

            if (GUILayout.Button("↑", EditorStyles.miniButtonMid, GUILayout.Width(26f)) && index > 0)
                Swap(index, index - 1);

            if (GUILayout.Button("↓", EditorStyles.miniButtonMid, GUILayout.Width(26f)) && index < _team.Count - 1)
                Swap(index, index + 1);

            if (GUILayout.Button("移除", EditorStyles.miniButtonRight, GUILayout.Width(44f)))
            {
                _team.RemoveAt(index);
                BuildIssues();
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void Swap(int a, int b)
        {
            int tmp = _team[a];
            _team[a] = _team[b];
            _team[b] = tmp;
        }

        private string DescribeMember(int characterId)
        {
            RosterEntry entry = _ctx.FindEntry(characterId);
            if (entry == null) return characterId + "  (不在名册)";

            return characterId + "  " + entry.name;
        }

        private string DescribeStats(int characterId)
        {
            CharacterStatSave stat = _ctx.GetStats(characterId);
            if (stat == null) return "无属性种子";

            return $"气血 {stat.maxHp:0.#}  攻 {stat.attack:0.#}  防 {stat.defence:0.#}  速 {stat.speed:0.#}";
        }

        private string DescribeDeck(int characterId)
        {
            DeckSeedSO.Row row = _ctx.GetDeckRow(characterId);
            if (row == null || row.cards == null) return "无卡组种子";

            int battle = 0;
            for (int i = 0; i < row.cards.Count; i++)
                if (row.cards[i] != null && row.cards[i].inBattle) battle++;

            return $"卡组 {row.cards.Count} / 出战 {battle}";
        }

        private string[] BuildRosterNames()
        {
            string[] names = new string[_ctx.Roster.Count];
            for (int i = 0; i < _ctx.Roster.Count; i++) names[i] = _ctx.Roster[i].id + " " + _ctx.Roster[i].name;
            return names;
        }

        // ------------------------------------------------------------------
        // 写回: prefab / 出生表(同 kind 全部行) / 存档(同 kind 全部实例)
        // ------------------------------------------------------------------

        private void DrawSyncBar()
        {
            WorkshopGUI.Section("写回");

            _syncPrefab = EditorGUILayout.ToggleLeft("写入该队伍所属世界 prefab 的 team.members", _syncPrefab);
            _syncSeed = EditorGUILayout.ToggleLeft(
                $"写入出生表 WorldSeed 中 kindId={_selected.kindId} 的全部行", _syncSeed);
            _syncSave = EditorGUILayout.ToggleLeft(
                "同步到存档同 kind 的全部实例 (会改存档, 写前自动备份)", _syncSave);

            if (_syncSave)
            {
                _slotIndex = EditorGUILayout.Popup("存档槽位", _slotIndex, _ctx.SlotNames, GUILayout.Width(260f));
                if (_slotIndex == 0)
                    EditorGUILayout.HelpBox("Temp 是临时档, 退出游戏会被删; 要长期生效请选 Save1..10。",
                                            MessageType.Warning);
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("应用队伍", GUILayout.Height(24f))) ApplyTeam();
            if (GUILayout.Button("从 prefab 重读", GUILayout.Height(24f)))
            {
                LoadMembers();
                BuildIssues();
            }
            GUILayout.EndHorizontal();

            if (_status.Length > 0) EditorGUILayout.LabelField(_status, EditorStyles.miniLabel);
        }

        private void ApplyTeam()
        {
            int written = 0;

            if (_syncPrefab)
            {
                if (!WriteToPrefab()) return;
                written++;
            }

            if (_syncSeed)
            {
                if (!WriteToSeed()) return;
                written++;
            }

            if (_syncSave)
            {
                if (!WriteToSave()) return;
                written++;
            }

            AssetDatabase.SaveAssets();
            BuildIssues();
            _status = written == 0 ? "没有勾选任何写入目标" : $"已写入 {written} 处, 队伍 {_team.Count} 人";
            Debug.Log("[数据工坊] " + _selected.prefabName + ": " + _status);
        }

        private bool WriteToPrefab()
        {
            if (_teamSo == null)
            {
                _status = "世界 prefab 上没有 Character 组件";
                return false;
            }

            for (int i = 0; i < _team.Count; i++)
            {
                if (_ctx.FindEntry(_team[i]) == null)
                {
                    _status = "成员 " + _team[i] + " 不在名册, 未写入";
                    return false;
                }
            }

            _teamSo.Update();
            SerializedProperty teamProp = _teamSo.FindProperty("team");
            SerializedProperty members = teamProp != null ? teamProp.FindPropertyRelative("members") : null;

            if (members == null)
            {
                _status = "找不到 team.members 字段";
                return false;
            }

            members.arraySize = _team.Count;
            for (int i = 0; i < _team.Count; i++)
                members.GetArrayElementAtIndex(i).objectReferenceValue = _ctx.FindEntry(_team[i]).prefab;

            _teamSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(_teamSo.targetObject);
            return true;
        }

        private bool WriteToSeed()
        {
            if (_ctx.WorldSeed == null || _ctx.WorldSeed.rows == null)
            {
                _status = "找不到 WorldSeedSO";
                return false;
            }

            Undo.RecordObject(_ctx.WorldSeed, "写队伍出生行");
            int rows = 0;

            for (int i = 0; i < _ctx.WorldSeed.rows.Count; i++)
            {
                WorldCharacterSave row = _ctx.WorldSeed.rows[i];
                if (row == null || row.kindId != _selected.kindId) continue;

                row.teamMembers = new List<int>(_team);
                rows++;
            }

            if (rows == 0)
            {
                _status = "出生表里没有 kindId=" + _selected.kindId + " 的行";
                return false;
            }

            EditorUtility.SetDirty(_ctx.WorldSeed);
            Debug.Log($"[数据工坊] 出生表写入 {rows} 行 (kind {_selected.kindId})");
            return true;
        }

        private bool WriteToSave()
        {
            string path = _ctx.SavePath(_slotIndex);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _status = "存档文件不存在: " + path;
                return false;
            }

            try
            {
                CardSaveData data = JsonUtility.FromJson<CardSaveData>(File.ReadAllText(path, Encoding.UTF8));
                if (data == null || data.worldCharacters == null)
                {
                    _status = "存档解析失败";
                    return false;
                }

                int rows = 0;
                for (int i = 0; i < data.worldCharacters.Count; i++)
                {
                    WorldCharacterSave row = data.worldCharacters[i];
                    if (row == null) continue;
                    if (row.kindId != _selected.kindId && !_selected.instanceIds.Contains(row.id)) continue;

                    row.teamMembers = new List<int>(_team);
                    rows++;
                }

                if (rows == 0)
                {
                    _status = "该存档里没有 kindId=" + _selected.kindId + " 的实例";
                    return false;
                }

                File.Copy(path, path + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"), true);
                File.WriteAllText(path, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
                Debug.Log($"[数据工坊] 存档写入 {rows} 条 (kind {_selected.kindId})");
                return true;
            }
            catch (Exception e)
            {
                _status = "写存档异常: " + e.Message;
                return false;
            }
        }

        // ------------------------------------------------------------------
        // 实例: 列表 / 标记击败 / 删除 / 删除队伍模板
        // ------------------------------------------------------------------

        private void DrawInstances()
        {
            WorkshopGUI.Section("实例与删除");

            _showInstances = EditorGUILayout.Foldout(_showInstances, "实例列表", true);
            if (!_showInstances) return;

            EditorGUILayout.LabelField("删除范围", EditorStyles.miniBoldLabel);
            GUILayout.BeginHorizontal();
            _delSeed = EditorGUILayout.ToggleLeft("出生表", _delSeed, GUILayout.Width(88f));
            _delCurrentSlot = EditorGUILayout.ToggleLeft("当前槽", _delCurrentSlot, GUILayout.Width(88f));
            _delAllSlots = EditorGUILayout.ToggleLeft("全部槽", _delAllSlots, GUILayout.Width(88f));
            _delSnapshot = EditorGUILayout.ToggleLeft("秘境快照", _delSnapshot, GUILayout.Width(100f));
            GUILayout.EndHorizontal();

            if (_ctx.WorldSeed == null || _ctx.WorldSeed.rows == null)
            {
                EditorGUILayout.HelpBox("找不到 WorldSeedSO", MessageType.Warning);
                return;
            }

            int shown = 0;
            for (int i = 0; i < _ctx.WorldSeed.rows.Count; i++)
            {
                WorldCharacterSave row = _ctx.WorldSeed.rows[i];
                if (row == null || row.kindId != _selected.kindId) continue;

                shown++;
                int members = row.teamMembers == null ? 0 : row.teamMembers.Count;

                GUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label($"id {row.id} · {members} 人", EditorStyles.miniLabel, GUILayout.Width(110f));
                GUILayout.Label($"pos ({row.position.x:0.#}, {row.position.y:0.#})",
                                EditorStyles.miniLabel, GUILayout.Width(150f));
                GUILayout.Label(row.defeated ? "已击败" : "存活", EditorStyles.miniLabel, GUILayout.Width(52f));

                if (row.id == 0)
                {
                    GUILayout.Label("玩家, 禁止删除", EditorStyles.miniLabel);
                }
                else
                {
                    if (GUILayout.Button("标记击败", EditorStyles.miniButtonLeft, GUILayout.Width(70f)))
                        MarkDefeated(row.id);
                    if (GUILayout.Button("删除", EditorStyles.miniButtonRight, GUILayout.Width(50f)))
                        DeleteInstance(row.id);
                }

                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            if (shown == 0) EditorGUILayout.LabelField("(该模板没有实例)", EditorStyles.miniLabel);

            GUILayout.Space(4f);
            WorkshopGUI.Section("删除队伍模板");
            _delPrefabAsset = EditorGUILayout.ToggleLeft(
                "同时把该队伍的世界 prefab 移入回收站 (可恢复)", _delPrefabAsset);
            if (GUILayout.Button("删除当前队伍模板 (kind " + _selected.kindId + ")", GUILayout.Height(24f)))
                DeleteTeamTemplate();
        }

        /// <summary>只标记击败, 不删行: 运行时 SpawnEnemies 会跳过 defeated 行.</summary>
        private void MarkDefeated(int id)
        {
            if (id == 0)
            {
                _status = "玩家行不能标记击败";
                return;
            }
            if (_ctx.WorldSeed == null)
            {
                _status = "找不到 WorldSeedSO";
                return;
            }

            BackupAsset(_ctx.WorldSeed);
            SerializedObject so = new SerializedObject(_ctx.WorldSeed);
            so.Update();
            SerializedProperty rows = so.FindProperty("rows");
            if (rows == null)
            {
                _status = "WorldSeed 没有 rows 字段";
                return;
            }

            int changed = 0;
            for (int i = 0; i < rows.arraySize; i++)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                if (row.FindPropertyRelative("id").intValue != id) continue;

                row.FindPropertyRelative("defeated").boolValue = true;
                changed++;
            }

            if (changed > 0)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(_ctx.WorldSeed);
                AssetDatabase.SaveAssets();
            }

            int saveRows = SetDefeatedInSave(_ctx.SavePath(_slotIndex), id);
            _ctx.Refresh();
            _status = $"实例 id={id} 已标记击败 (出生表 {changed} 行, 存档 {saveRows} 行)";
        }

        private static int SetDefeatedInSave(string path, int id)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return 0;

            try
            {
                CardSaveData data = JsonUtility.FromJson<CardSaveData>(File.ReadAllText(path, Encoding.UTF8));
                if (data == null || data.worldCharacters == null) return 0;

                int changed = 0;
                for (int i = 0; i < data.worldCharacters.Count; i++)
                {
                    WorldCharacterSave row = data.worldCharacters[i];
                    if (row == null || row.id != id) continue;

                    row.defeated = true;
                    changed++;
                }

                if (changed == 0) return 0;

                BackupFile(path);
                File.WriteAllText(path, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
                return changed;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[数据工坊] 标记击败写存档失败: " + e.Message);
                return 0;
            }
        }

        private void DeleteInstance(int id)
        {
            if (id == 0)
            {
                _status = "玩家行 (id=0) 禁止删除";
                return;
            }
            if (_ctx.WorldSeed == null)
            {
                _status = "找不到 WorldSeedSO";
                return;
            }

            if (!EditorUtility.DisplayDialog("删除实例",
                    "将按勾选范围删除 id=" + id + " 的实例行:\n" + DeleteScopeText() +
                    "\n每处写入前会自动备份 .bak。此操作不可撤销, 确认?",
                    "删除", "取消")) return;

            int kindId = _selected.kindId;
            int removed = RemoveEverywhere((rowId, kind) => rowId == id);

            AssetDatabase.SaveAssets();
            _ctx.Refresh();
            SelectTeam(kindId);
            _status = $"已删除实例 id={id}: 共 {removed} 行";
            Debug.Log("[数据工坊] " + _status);
        }

        private void DeleteTeamTemplate()
        {
            if (_ctx.Library == null || _ctx.Library.kinds == null)
            {
                _status = "找不到 WorldCharacterLibrarySO";
                return;
            }
            if (_ctx.Library.kinds.Count <= 1)
            {
                _status = "至少要保留一支队伍模板";
                return;
            }
            if (_selected.instanceIds.Contains(0))
            {
                _status = "玩家队伍模板禁止删除";
                return;
            }

            int kindId = _selected.kindId;
            string prefabPath = _selected.path;

            int seedRows = 0;
            if (_ctx.WorldSeed != null && _ctx.WorldSeed.rows != null)
            {
                for (int i = 0; i < _ctx.WorldSeed.rows.Count; i++)
                {
                    WorldCharacterSave row = _ctx.WorldSeed.rows[i];
                    if (row != null && row.kindId == kindId) seedRows++;
                }
            }

            if (!EditorUtility.DisplayDialog("删除队伍模板",
                    "将删除 kind=" + kindId + " 的 kinds 行, 并连带删除 " + seedRows +
                    " 条出生表实例行及按勾选范围的存档行:\n" + DeleteScopeText() +
                    (_delPrefabAsset ? "\n世界 prefab 会移入回收站。" : "\n世界 prefab 会保留。") +
                    "\n此操作不可撤销, 确认?",
                    "删除", "取消")) return;

            BackupAsset(_ctx.Library);
            SerializedObject so = new SerializedObject(_ctx.Library);
            so.Update();
            SerializedProperty kinds = so.FindProperty("kinds");
            if (kinds == null)
            {
                _status = "WorldCharacterLibrary 没有 kinds 字段";
                return;
            }

            int removedKinds = 0;
            for (int i = kinds.arraySize - 1; i >= 0; i--)
            {
                if (kinds.GetArrayElementAtIndex(i).FindPropertyRelative("kindId").intValue != kindId) continue;

                kinds.DeleteArrayElementAtIndex(i);
                removedKinds++;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(_ctx.Library);
            _ctx.Library.Invalidate();

            int removed = RemoveEverywhere((id, kind) => kind == kindId, true);

            if (_delPrefabAsset && !string.IsNullOrEmpty(prefabPath))
            {
                AssetDatabase.MoveAssetToTrash(prefabPath);
                removed++;
            }

            AssetDatabase.SaveAssets();
            _ctx.Refresh();
            Reload();
            _status = $"已删除队伍模板 kind={kindId} (kinds {removedKinds} 行, 实例 {removed} 行)";
            Debug.Log("[数据工坊] " + _status);
        }

        private string DeleteScopeText()
        {
            string text = "";
            if (_delSeed) text += "· 出生表 WorldSeed.asset\n";
            if (_delCurrentSlot && !_delAllSlots) text += "· 当前槽 " + _ctx.SavePath(_slotIndex) + "\n";
            if (_delAllSlots) text += "· Save1..Save10 全部槽\n";
            if (_delSnapshot) text += "· Temp/secret_entry.json 秘境快照\n";
            return text.Length == 0 ? "· 未勾选任何范围 (不会删除)\n" : text;
        }

        /// <summary>按范围删除所有匹配的行, 返回删除行数.</summary>
        private int RemoveEverywhere(System.Func<int, int, bool> match, bool forceSeed = false)
        {
            int removed = RemoveSeedRows(match, forceSeed);

            if (_delCurrentSlot && !_delAllSlots)
                removed += RemoveSaveRows(_ctx.SavePath(_slotIndex), match);

            if (_delAllSlots)
            {
                for (int i = 1; i <= 10; i++) removed += RemoveSaveRows(_ctx.SavePath(i), match);
            }

            if (_delSnapshot) removed += RemoveSaveRows(SnapshotPath(), match);

            return removed;
        }

        private int RemoveSeedRows(System.Func<int, int, bool> match, bool force)
        {
            if ((!_delSeed && !force) || _ctx.WorldSeed == null) return 0;

            BackupAsset(_ctx.WorldSeed);
            SerializedObject so = new SerializedObject(_ctx.WorldSeed);
            so.Update();
            SerializedProperty rows = so.FindProperty("rows");
            if (rows == null) return 0;

            int removed = 0;
            for (int i = rows.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty row = rows.GetArrayElementAtIndex(i);
                int id = row.FindPropertyRelative("id").intValue;
                int kind = row.FindPropertyRelative("kindId").intValue;
                if (!match(id, kind)) continue;

                rows.DeleteArrayElementAtIndex(i);
                removed++;
            }

            if (removed > 0)
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(_ctx.WorldSeed);
                AssetDatabase.SaveAssets();
            }
            return removed;
        }

        private static int RemoveSaveRows(string path, System.Func<int, int, bool> match)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return 0;

            try
            {
                CardSaveData data = JsonUtility.FromJson<CardSaveData>(File.ReadAllText(path, Encoding.UTF8));
                if (data == null || data.worldCharacters == null) return 0;

                int before = data.worldCharacters.Count;
                data.worldCharacters.RemoveAll(row => row != null && match(row.id, row.kindId));
                int removed = before - data.worldCharacters.Count;
                if (removed == 0) return 0;

                BackupFile(path);
                File.WriteAllText(path, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
                return removed;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[数据工坊] 删除存档行失败 " + path + ": " + e.Message);
                return 0;
            }
        }

        private string SnapshotPath()
        {
            string session = _ctx.SavePath(0);
            if (string.IsNullOrEmpty(session)) return "";

            string folder = Path.GetDirectoryName(session);
            return string.IsNullOrEmpty(folder) ? "" : Path.Combine(folder, "secret_entry.json");
        }

        private static void BackupFile(string path)
        {
            try
            {
                File.Copy(path, path + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"), true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[数据工坊] 备份失败 " + path + ": " + e.Message);
            }
        }

        // ------------------------------------------------------------------
        // 校验
        // ------------------------------------------------------------------

        private void BuildIssues()
        {
            _issues.Clear();
            if (_selected == null) return;

            if (_team.Count == 0) _issues.Add("提示 · 该队伍为空");

            Dictionary<int, int> seen = new Dictionary<int, int>();
            int untagged = 0;

            for (int i = 0; i < _team.Count; i++)
            {
                RosterEntry entry = _ctx.FindEntry(_team[i]);

                if (entry == null)
                    _issues.Add("错误 · 成员 id " + _team[i] + " 不在 battlePrefabs, ResolveTeam 会让整队失效");

                seen.TryGetValue(_team[i], out int n);
                seen[_team[i]] = n + 1;

                if (entry != null && !entry.isPlayerTag) untagged++;
            }

            foreach (KeyValuePair<int, int> kv in seen)
            {
                if (kv.Value > 1)
                    _issues.Add($"提示 · 角色 {kv.Key} 在本队伍出现 {kv.Value} 次, 会生成 {kv.Value} 个实例");
            }

            if (untagged > 0)
                _issues.Add("提示 · 有 " + untagged +
                            " 个成员 prefab 的 isPlayer=false; 该字段由战斗期 Init 传入, 配表值不代表阵营");

            if (_selected.instanceIds.Count > 1)
                _issues.Add("提示 · 该队伍模板被 " + _selected.instanceIds.Count +
                            " 个世界实例共用, 写回会一起覆盖; 要分开需逐实例改存档");
        }
    }
}
