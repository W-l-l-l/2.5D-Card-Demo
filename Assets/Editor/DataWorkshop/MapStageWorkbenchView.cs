using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 关卡页: 节点模板库 + 关卡生成与编辑.
    /// 本阶段只写数据资产, 不改运行时; 生成拓扑复用 MapGenerator.Build 的公开产物.
    /// </summary>
    public class MapStageWorkbenchView
    {
        private const float ListWidth = 300f;
        private const string DataRoot = "Assets/Map/Data";
        private const string TemplateDir = DataRoot + "/NodeTemplate";
        private const string StageDir = DataRoot + "/Stage";

        private static readonly string[] SubTabs = { "模板库", "关卡" };

        private readonly EditorWindow _host;
        private readonly List<string> _issues = new List<string>();

        private int _subTab;
        private string _status = "";

        private MapNodeType _newTemplateType = MapNodeType.Monster;

        private readonly List<MapNodeTemplateSO> _templates = new List<MapNodeTemplateSO>();
        private readonly List<MapStageSO> _stages = new List<MapStageSO>();

        private MapNodeTemplateSO _template;
        private SerializedObject _templateSo;

        private MapStageSO _stage;
        private SerializedObject _stageSo;
        private int _nodeIndex = -1;

        private Vector2 _leftScroll;
        private Vector2 _rightScroll;
        private Vector2 _gridScroll;
        private GUIStyle _rowStyle;

        public MapStageWorkbenchView(EditorWindow host)
        {
            _host = host;
            Refresh();
        }

        public void Refresh()
        {
            int keepTemplate = _template != null ? _template.GetInstanceID() : 0;
            int keepStage = _stage != null ? _stage.GetInstanceID() : 0;

            _templates.Clear();
            _stages.Clear();
            _template = null;
            _stage = null;
            _templateSo = null;
            _stageSo = null;
            _nodeIndex = -1;
            _status = "";

            if (AssetDatabase.IsValidFolder(TemplateDir))
            {
                string[] guids = AssetDatabase.FindAssets("t:MapNodeTemplateSO", new[] { TemplateDir });
                for (int i = 0; i < guids.Length; i++)
                {
                    MapNodeTemplateSO asset = AssetDatabase.LoadAssetAtPath<MapNodeTemplateSO>(
                        AssetDatabase.GUIDToAssetPath(guids[i]));
                    if (asset != null) _templates.Add(asset);
                }
            }
            _templates.Sort((a, b) => a.nodeType != b.nodeType
                ? a.nodeType.CompareTo(b.nodeType)
                : string.Compare(a.variantName, b.variantName, StringComparison.Ordinal));

            if (AssetDatabase.IsValidFolder(StageDir))
            {
                string[] guids = AssetDatabase.FindAssets("t:MapStageSO", new[] { StageDir });
                for (int i = 0; i < guids.Length; i++)
                {
                    MapStageSO asset = AssetDatabase.LoadAssetAtPath<MapStageSO>(
                        AssetDatabase.GUIDToAssetPath(guids[i]));
                    if (asset != null) _stages.Add(asset);
                }
            }
            _stages.Sort((a, b) => a.stageId.CompareTo(b.stageId));

            for (int i = 0; i < _templates.Count; i++)
                if (_templates[i].GetInstanceID() == keepTemplate) SelectTemplate(_templates[i]);

            for (int i = 0; i < _stages.Count; i++)
                if (_stages[i].GetInstanceID() == keepStage) SelectStage(_stages[i]);

            if (_template == null && _templates.Count > 0) SelectTemplate(_templates[0]);
            if (_stage == null && _stages.Count > 0) SelectStage(_stages[0]);

            ValidateStage();
        }

        public void Dispose()
        {
            _template = null;
            _stage = null;
            _templateSo = null;
            _stageSo = null;
        }

        private void SelectTemplate(MapNodeTemplateSO asset)
        {
            _template = asset;
            _templateSo = asset != null ? new SerializedObject(asset) : null;
            _host?.Repaint();
        }

        private void SelectStage(MapStageSO asset)
        {
            _stage = asset;
            _stageSo = asset != null ? new SerializedObject(asset) : null;
            _nodeIndex = -1;
            ValidateStage();
            _host?.Repaint();
        }

        // ------------------------------------------------------------------
        // 界面
        // ------------------------------------------------------------------

        public void OnGUI()
        {
            _subTab = GUILayout.Toolbar(_subTab, SubTabs, GUILayout.Height(22f));
            GUILayout.Space(2f);

            if (_subTab == 0) DrawTemplatePage();
            else DrawStagePage();
        }

        private void DrawTemplatePage()
        {
            GUILayout.BeginHorizontal();
            DrawTemplateList();
            DrawTemplateDetail();
            GUILayout.EndHorizontal();
        }

        private void DrawTemplateList()
        {
            GUILayout.BeginVertical(GUILayout.Width(ListWidth));

            EditorGUILayout.LabelField($"模板 {_templates.Count} 份", EditorStyles.boldLabel);

            _newTemplateType = (MapNodeType)EditorGUILayout.EnumPopup("新建模板类型", _newTemplateType);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新建模板", GUILayout.Height(22f))) CreateTemplate(_newTemplateType);
            if (GUILayout.Button("刷新", GUILayout.Width(48f))) Refresh();
            GUILayout.EndHorizontal();

            if (GUILayout.Button("一键生成 9 种基础模板", GUILayout.Height(22f))) CreateBaseTemplates();

            if (GUILayout.Button("同步模板库 (运行时读取)", GUILayout.Height(22f))) MapTemplateLibrarySync.Rebuild();

            _leftScroll = GUILayout.BeginScrollView(_leftScroll, GUILayout.ExpandHeight(true));

            for (int i = 0; i < _templates.Count; i++) DrawTemplateRow(_templates[i], i);

            if (_templates.Count == 0)
                EditorGUILayout.HelpBox("还没有节点模板, 点上面的按钮生成基础模板", MessageType.Info);

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawTemplateRow(MapNodeTemplateSO asset, int index)
        {
            if (_rowStyle == null)
                _rowStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft };

            Rect row = GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                if (asset == _template)
                    EditorGUI.DrawRect(row, new Color(0.24f, 0.45f, 0.72f, 0.55f));
                else if (index % 2 == 0)
                    EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, 0.03f));
            }

            EditorGUI.DrawRect(new Rect(row.x + 5f, row.y + 8f, 10f, 10f), asset.baseColor);

            string name = string.IsNullOrEmpty(asset.variantName) ? asset.name : asset.variantName;
            GUI.Label(new Rect(row.x + 22f, row.y, row.width - 26f, row.height),
                      $"{asset.nodeType} · {name}  w{asset.weight}", _rowStyle);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                row.Contains(Event.current.mousePosition))
            {
                SelectTemplate(asset);
                Event.current.Use();
            }
        }

        private void DrawTemplateDetail()
        {
            GUILayout.BeginVertical();

            if (_template == null)
            {
                EditorGUILayout.HelpBox("左侧选一份模板", MessageType.Info);
                GUILayout.EndVertical();
                return;
            }

            _rightScroll = GUILayout.BeginScrollView(_rightScroll, GUILayout.ExpandHeight(true));

            WorkshopGUI.Section("模板 (" + AssetDatabase.GetAssetPath(_template) + ")");

            _templateSo.Update();
            Field(_templateSo, "nodeType", "节点类型");
            Field(_templateSo, "variantName", "变体名");
            Field(_templateSo, "label", "显示字符");
            Field(_templateSo, "baseColor", "基准色");
            Field(_templateSo, "weight", "抽取权重");
            Field(_templateSo, "minLayer", "最小层");
            Field(_templateSo, "maxLayer", "最大层");
            Field(_templateSo, "enemyCharacterIds", "敌人池 (characterId)");
            Field(_templateSo, "loot", "掉落池 (物品 id / 数量)");
            _templateSo.ApplyModifiedProperties();

            EditorGUILayout.HelpBox(
                "同一节点类型可以有多份模板变体; 生成关卡时按权重在同类型里随机挑一份。\n" +
                "敌人池/掉落池非空时覆盖生成器默认值, 留空则沿用 MapEnemyTable 的结果。", MessageType.Info);

            if (_template.weight <= 0) EditorGUILayout.HelpBox("权重为 0, 这份模板不会被抽中", MessageType.Warning);
            if (_template.minLayer > _template.maxLayer)
                EditorGUILayout.HelpBox("最小层大于最大层, 这份模板不会被抽中", MessageType.Warning);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("保存资产", GUILayout.Height(22f))) AssetDatabase.SaveAssets();
            if (GUILayout.Button("在 Project 中定位", GUILayout.Height(22f)))
                EditorGUIUtility.PingObject(_template);
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawStagePage()
        {
            GUILayout.BeginHorizontal();
            DrawStageList();
            DrawStageDetail();
            GUILayout.EndHorizontal();
        }

        private void DrawStageList()
        {
            GUILayout.BeginVertical(GUILayout.Width(ListWidth));

            EditorGUILayout.LabelField($"关卡 {_stages.Count} 张", EditorStyles.boldLabel);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("＋ 新建关卡", GUILayout.Height(22f))) CreateStage();
            if (GUILayout.Button("刷新", GUILayout.Width(48f))) Refresh();
            GUILayout.EndHorizontal();

            _leftScroll = GUILayout.BeginScrollView(_leftScroll, GUILayout.ExpandHeight(true));

            for (int i = 0; i < _stages.Count; i++) DrawStageRow(_stages[i], i);

            if (_stages.Count == 0)
                EditorGUILayout.HelpBox("还没有关卡", MessageType.Info);

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawStageRow(MapStageSO asset, int index)
        {
            Rect row = GUILayoutUtility.GetRect(0f, 34f, GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                if (asset == _stage)
                    EditorGUI.DrawRect(row, new Color(0.24f, 0.45f, 0.72f, 0.55f));
                else if (index % 2 == 0)
                    EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, 0.03f));
            }

            GUI.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 16f, 16f),
                      $"{asset.stageId}  {asset.stageName}", EditorStyles.miniBoldLabel);
            GUI.Label(new Rect(row.x + 8f, row.y + 17f, row.width - 16f, 16f),
                      $"{asset.layerCount} 层 × {asset.columnCount} 列 · {asset.nodes.Count} 节点 · seed {asset.seed}",
                      EditorStyles.miniLabel);

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                row.Contains(Event.current.mousePosition))
            {
                SelectStage(asset);
                Event.current.Use();
            }
        }

        private void DrawStageDetail()
        {
            GUILayout.BeginVertical();

            if (_stage == null)
            {
                EditorGUILayout.HelpBox("左侧选一张关卡", MessageType.Info);
                GUILayout.EndVertical();
                return;
            }

            _rightScroll = GUILayout.BeginScrollView(_rightScroll, GUILayout.ExpandHeight(true));

            WorkshopGUI.Section("生成参数");
            _stageSo.Update();
            Field(_stageSo, "stageId", "关卡号");
            Field(_stageSo, "stageName", "关卡名");
            Field(_stageSo, "layerCount", "层数");
            Field(_stageSo, "columnCount", "列数");
            Field(_stageSo, "seed", "种子 (0 = 随机)");
            Field(_stageSo, "templates", "模板池");
            _stageSo.ApplyModifiedProperties();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("生成关卡 (按模板池随机引用)", GUILayout.Height(24f))) GenerateStage();
            if (GUILayout.Button("保存资产", GUILayout.Height(24f))) AssetDatabase.SaveAssets();
            GUILayout.EndHorizontal();

            EditorGUILayout.HelpBox(
                "生成拓扑复用 MapGenerator.Build; 固定层(起点/BOSS/终点/休息/宝箱)保持原类型, " +
                "只在同类型模板变体里按权重随机。本阶段游戏内仍走随机生成, 尚未读取这些关卡资产。",
                MessageType.Info);

            DrawIssues();
            DrawGrid();
            DrawNodeTable();

            if (_status.Length > 0) EditorGUILayout.LabelField(_status, EditorStyles.miniLabel);

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawIssues()
        {
            if (_issues.Count == 0) return;

            int shown = Mathf.Min(_issues.Count, 6);
            for (int i = 0; i < shown; i++)
            {
                string text = _issues[i];
                MessageType type = text.StartsWith("错误") ? MessageType.Error
                                 : text.StartsWith("警告") ? MessageType.Warning
                                 : MessageType.Info;
                EditorGUILayout.HelpBox(text, type);
            }
        }

        /// <summary>层 × 列网格预览, 点格子选中节点.</summary>
        private void DrawGrid()
        {
            WorkshopGUI.Section("节点网格 (点格子编辑)");

            int layers = Mathf.Clamp(_stage.layerCount, 1, 40);
            int columns = Mathf.Clamp(_stage.columnCount, 1, 16);

            _gridScroll = GUILayout.BeginScrollView(_gridScroll, GUILayout.Height(210f));

            for (int layer = layers - 1; layer >= 0; layer--)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("L" + layer, EditorStyles.miniLabel, GUILayout.Width(34f));

                for (int col = 0; col < columns; col++)
                {
                    int index = FindNodeIndex(layer, col);
                    Rect cell = GUILayoutUtility.GetRect(56f, 22f, GUILayout.Width(56f), GUILayout.Height(22f));

                    if (index < 0)
                    {
                        EditorGUI.DrawRect(cell, new Color(0.18f, 0.18f, 0.20f));
                    }
                    else
                    {
                        MapNodeDef node = _stage.nodes[index];
                        Color color = node.template != null
                            ? node.template.baseColor
                            : MapNodeStyle.BaseColorOf(node.nodeType);

                        if (index == _nodeIndex) color = Color.Lerp(color, Color.white, 0.35f);
                        EditorGUI.DrawRect(cell, color);

                        string label = node.template != null && !string.IsNullOrEmpty(node.template.label)
                            ? node.template.label
                            : MapNodeStyle.LabelOf(node.nodeType);

                        GUI.Label(cell, label, EditorStyles.centeredGreyMiniLabel);
                    }

                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                        cell.Contains(Event.current.mousePosition) && index >= 0)
                    {
                        _nodeIndex = index;
                        _host?.Repaint();
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
        }

        private int FindNodeIndex(int layer, int col)
        {
            if (_stage == null || _stage.nodes == null) return -1;

            for (int i = 0; i < _stage.nodes.Count; i++)
            {
                MapNodeDef node = _stage.nodes[i];
                if (node != null && node.layer == layer && node.col == col) return i;
            }
            return -1;
        }

        private void DrawNodeTable()
        {
            WorkshopGUI.Section("节点明细");

            if (_stage.nodes == null || _stage.nodes.Count == 0)
            {
                EditorGUILayout.LabelField("(尚未生成节点)", EditorStyles.miniLabel);
                return;
            }

            for (int i = 0; i < _stage.nodes.Count; i++)
            {
                MapNodeDef node = _stage.nodes[i];
                if (node == null) continue;

                string name = node.template != null ? node.template.variantName : "(无模板)";
                if (string.IsNullOrEmpty(name)) name = MapNodeStyle.NameOf(node.nodeType);

                GUILayout.BeginHorizontal();
                bool selected = GUILayout.Toggle(i == _nodeIndex, "", GUILayout.Width(16f));
                if (selected) _nodeIndex = i;
                GUILayout.Label($"id {node.id} · L{node.layer} C{node.col}", EditorStyles.miniLabel, GUILayout.Width(110f));
                GUILayout.Label($"{node.nodeType} / {name}", EditorStyles.miniLabel, GUILayout.Width(180f));
                GUILayout.Label($"出边 {node.nextIds.Count} · 敌 {node.enemyCharacterIds.Count} · 掉 {node.loot.Count}",
                                EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }

            if (_nodeIndex >= 0 && _nodeIndex < _stage.nodes.Count)
            {
                WorkshopGUI.Section("选中节点");
                _stageSo.Update();
                SerializedProperty nodes = _stageSo.FindProperty("nodes");
                SerializedProperty element = nodes.GetArrayElementAtIndex(_nodeIndex);
                EditorGUILayout.PropertyField(element.FindPropertyRelative("nodeType"), new GUIContent("类型"), true);
                EditorGUILayout.PropertyField(element.FindPropertyRelative("template"), new GUIContent("模板"), true);
                EditorGUILayout.PropertyField(element.FindPropertyRelative("nextIds"), new GUIContent("后继 id"), true);
                EditorGUILayout.PropertyField(element.FindPropertyRelative("enemyCharacterIds"),
                                              new GUIContent("敌人 characterId"), true);
                EditorGUILayout.PropertyField(element.FindPropertyRelative("loot"), new GUIContent("掉落"), true);
                _stageSo.ApplyModifiedProperties();
            }
        }

        private static void Field(SerializedObject so, string name, string label)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) return;

            EditorGUILayout.PropertyField(p, new GUIContent(label), true);
        }

        // ------------------------------------------------------------------
        // 资产创建
        // ------------------------------------------------------------------

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(DataRoot)) AssetDatabase.CreateFolder("Assets/Map", "Data");
            if (!AssetDatabase.IsValidFolder(TemplateDir)) AssetDatabase.CreateFolder(DataRoot, "NodeTemplate");
            if (!AssetDatabase.IsValidFolder(StageDir)) AssetDatabase.CreateFolder(DataRoot, "Stage");
        }

        private void CreateTemplate(MapNodeType type)
        {
            EnsureFolders();

            MapNodeTemplateSO asset = ScriptableObject.CreateInstance<MapNodeTemplateSO>();
            asset.nodeType = type;
            asset.variantName = MapNodeStyle.NameOf(type);
            asset.label = MapNodeStyle.LabelOf(type);
            asset.baseColor = MapNodeStyle.BaseColorOf(type);
            asset.weight = 100;
            asset.minLayer = 0;
            asset.maxLayer = 99;
            FillDefaultEnemies(asset, type);

            string path = AssetDatabase.GenerateUniqueAssetPath(
                TemplateDir + "/Node_" + type + ".asset");

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            MapTemplateLibrarySync.Rebuild();   // 立即纳入运行时模板库
            Refresh();
            SelectTemplate(asset);
            _status = "已新建模板 " + path;
        }

        private void CreateBaseTemplates()
        {
            EnsureFolders();
            int created = 0;

            foreach (MapNodeType type in Enum.GetValues(typeof(MapNodeType)))
            {
                bool exists = false;
                for (int i = 0; i < _templates.Count; i++)
                    if (_templates[i].nodeType == type) exists = true;
                if (exists) continue;

                MapNodeTemplateSO asset = ScriptableObject.CreateInstance<MapNodeTemplateSO>();
                asset.nodeType = type;
                asset.variantName = MapNodeStyle.NameOf(type);
                asset.label = MapNodeStyle.LabelOf(type);
                asset.baseColor = MapNodeStyle.BaseColorOf(type);
                asset.weight = 100;
                asset.minLayer = 0;
                asset.maxLayer = 99;
                FillDefaultEnemies(asset, type);

                string path = TemplateDir + "/Node_" + type + ".asset";
                AssetDatabase.CreateAsset(asset, path);
                created++;
            }

            AssetDatabase.SaveAssets();
            Refresh();
            _status = $"已生成 {created} 份基础模板 (类型已存在的会跳过)";
        }

        private static void FillDefaultEnemies(MapNodeTemplateSO asset, MapNodeType type)
        {
            switch (type)
            {
                case MapNodeType.Monster:
                    asset.enemyCharacterIds.Add(MapEnemyTable.Skeleton);
                    break;
                case MapNodeType.Elite:
                    asset.enemyCharacterIds.Add(MapEnemyTable.SkeletonCaster);
                    asset.enemyCharacterIds.Add(MapEnemyTable.SkeletonCaster);
                    asset.enemyCharacterIds.Add(MapEnemyTable.Skeleton);
                    break;
                case MapNodeType.Boss:
                    asset.enemyCharacterIds.Add(MapEnemyTable.SkeletonBlade);
                    asset.enemyCharacterIds.Add(MapEnemyTable.SkeletonCaster);
                    break;
            }
        }

        private void CreateStage()
        {
            EnsureFolders();

            int maxId = 0;
            for (int i = 0; i < _stages.Count; i++)
                if (_stages[i].stageId > maxId) maxId = _stages[i].stageId;

            MapStageSO asset = ScriptableObject.CreateInstance<MapStageSO>();
            asset.stageId = maxId + 1;
            asset.stageName = "关卡" + asset.stageId;
            asset.layerCount = 15;
            asset.columnCount = 7;
            asset.templates = new List<MapNodeTemplateSO>(_templates);

            string path = AssetDatabase.GenerateUniqueAssetPath(
                StageDir + "/Stage_" + asset.stageId + ".asset");

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Refresh();
            SelectStage(asset);
            _status = "已新建关卡 " + path;
        }

        // ------------------------------------------------------------------
        // 生成: 复用 MapGenerator.Build 的公开产物
        // ------------------------------------------------------------------

        private void GenerateStage()
        {
            if (_stage == null) return;

            int layers = _stage.layerCount;
            int columns = _stage.columnCount;

            if (layers < 4 || columns < 3)
            {
                _status = "层数至少 4, 列数至少 3 (MapGenerator.Build 的约束)";
                return;
            }

            int seed = _stage.seed != 0 ? _stage.seed : UnityEngine.Random.Range(1, int.MaxValue);

            MapGraph graph;
            try
            {
                graph = MapGenerator.Build(layers, columns, seed);
            }
            catch (Exception e)
            {
                _status = "生成失败: " + e.Message;
                return;
            }

            if (!graph.Validate(out string error))
            {
                _status = "生成的图非法: " + error;
                return;
            }

            System.Random rng = new System.Random(unchecked(seed ^ 0x51A6E));
            List<MapNodeDef> result = new List<MapNodeDef>();
            int withTemplate = 0;

            for (int i = 0; i < graph.Nodes.Count; i++)
            {
                MapNode node = graph.Nodes[i];
                MapNodeTemplateSO pick = PickTemplate(node.Type, node.Layer, rng);
                if (pick != null) withTemplate++;

                MapNodeDef def = new MapNodeDef
                {
                    id = node.Id,
                    layer = node.Layer,
                    col = node.Col,
                    nodeType = node.Type,
                    template = pick
                };

                for (int n = 0; n < node.Next.Count; n++) def.nextIds.Add(node.Next[n]);

                if (pick != null && pick.enemyCharacterIds != null && pick.enemyCharacterIds.Count > 0)
                    def.enemyCharacterIds.AddRange(pick.enemyCharacterIds);
                else
                    for (int n = 0; n < node.EnemyCharacterIds.Count; n++)
                        def.enemyCharacterIds.Add(node.EnemyCharacterIds[n]);

                if (pick != null && pick.loot != null && pick.loot.Count > 0)
                    CopyLoot(pick.loot, def.loot);
                else
                    CopyLoot(node.Loot, def.loot);

                result.Add(def);
            }

            Undo.RecordObject(_stage, "生成关卡节点");
            _stage.seed = seed;
            _stage.nodes = result;
            EditorUtility.SetDirty(_stage);
            AssetDatabase.SaveAssets();

            if (_stageSo != null) _stageSo.Update();
            _nodeIndex = -1;
            ValidateStage();

            int crossing = graph.FindCrossingLayer();
            _status = $"已生成 {result.Count} 节点, {withTemplate} 个引用了模板, seed={seed}" +
                      (crossing >= 0 ? $" (第 {crossing} 层有交叉边)" : "");
            Debug.Log("[数据工坊] " + _status);
        }

        private static void CopyLoot(IReadOnlyList<ItemEntrySave> source, List<ItemEntrySave> target)
        {
            if (source == null) return;

            for (int i = 0; i < source.Count; i++)
            {
                ItemEntrySave e = source[i];
                if (e == null) continue;

                target.Add(new ItemEntrySave { id = e.id, count = e.count });
            }
        }

        /// <summary>同类型内按权重随机, 固定层由 graph 的 Type 保证.</summary>
        private MapNodeTemplateSO PickTemplate(MapNodeType type, int layer, System.Random rng)
        {
            if (_stage.templates == null) return null;

            List<MapNodeTemplateSO> candidates = new List<MapNodeTemplateSO>();
            int total = 0;

            for (int i = 0; i < _stage.templates.Count; i++)
            {
                MapNodeTemplateSO t = _stage.templates[i];
                if (t == null || t.nodeType != type || t.weight <= 0) continue;
                if (layer < t.minLayer || layer > t.maxLayer) continue;

                candidates.Add(t);
                total += t.weight;
            }

            // 层数限制把所有候选挡掉时, 放宽层数但保持类型
            if (candidates.Count == 0)
            {
                for (int i = 0; i < _stage.templates.Count; i++)
                {
                    MapNodeTemplateSO t = _stage.templates[i];
                    if (t == null || t.nodeType != type || t.weight <= 0) continue;

                    candidates.Add(t);
                    total += t.weight;
                }
            }

            if (candidates.Count == 0) return null;

            int roll = rng.Next(total);
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= candidates[i].weight;
                if (roll < 0) return candidates[i];
            }

            return candidates[candidates.Count - 1];
        }

        // ------------------------------------------------------------------
        // 校验: 规则与 MapGraph.Validate 对齐
        // ------------------------------------------------------------------

        private void ValidateStage()
        {
            _issues.Clear();
            if (_stage == null || _stage.nodes == null) return;

            List<MapNodeDef> nodes = _stage.nodes;
            if (nodes.Count == 0)
            {
                _issues.Add("提示 · 关卡还没有节点");
                return;
            }

            Dictionary<int, MapNodeDef> byId = new Dictionary<int, MapNodeDef>();
            HashSet<int> incoming = new HashSet<int>();
            int missingTemplate = 0;

            for (int i = 0; i < nodes.Count; i++)
            {
                MapNodeDef node = nodes[i];
                if (node == null)
                {
                    _issues.Add("错误 · 节点 [" + i + "] 为空引用");
                    continue;
                }

                if (byId.ContainsKey(node.id))
                    _issues.Add("错误 · 节点 id " + node.id + " 重复");
                else byId.Add(node.id, node);

                if (node.layer < 0 || node.layer >= _stage.layerCount ||
                    node.col < 0 || node.col >= _stage.columnCount)
                    _issues.Add("错误 · 节点 " + node.id + " 的层列越界");

                if (node.template == null) missingTemplate++;

                if (node.nextIds == null) continue;

                for (int n = 0; n < node.nextIds.Count; n++)
                {
                    int to = node.nextIds[n];
                    incoming.Add(to);

                    if (!byId.ContainsKey(to) && !HasId(nodes, to))
                    {
                        _issues.Add("错误 · 节点 " + node.id + " 指向不存在的 id " + to);
                        continue;
                    }

                    MapNodeDef target = FindNode(nodes, to);
                    if (target != null && target.layer != node.layer + 1)
                        _issues.Add("错误 · 边 " + node.id + "->" + to + " 跨层非法");
                }
            }

            for (int layer = 0; layer < _stage.layerCount; layer++)
            {
                int count = CountLayer(nodes, layer);
                if (layer == 0 || layer == _stage.layerCount - 1 || layer == _stage.layerCount - 2)
                {
                    if (count != 1) _issues.Add($"错误 · 第 {layer} 层节点数应为 1, 实际 {count}");
                }
                else if (count < 1 || count > 3)
                {
                    _issues.Add($"错误 · 第 {layer} 层节点数 {count}, 应在 1..3");
                }

                for (int i = 0; i < nodes.Count; i++)
                {
                    MapNodeDef node = nodes[i];
                    if (node == null || node.layer != layer) continue;

                    bool hasOut = node.nextIds != null && node.nextIds.Count > 0;
                    if (layer < _stage.layerCount - 1 && !hasOut)
                        _issues.Add("错误 · 节点 " + node.id + " 无出边");
                    if (layer > 0 && !incoming.Contains(node.id))
                        _issues.Add("错误 · 节点 " + node.id + " 无入边");
                }
            }

            MapNodeDef start = FindNode(nodes, FirstIdAtLayer(nodes, 0));
            MapNodeDef end = FindNode(nodes, FirstIdAtLayer(nodes, _stage.layerCount - 1));
            MapNodeDef boss = FindNode(nodes, FirstIdAtLayer(nodes, _stage.layerCount - 2));

            if (start != null && start.nodeType != MapNodeType.Start)
                _issues.Add("错误 · 起点层不是 Start");
            if (end != null && end.nodeType != MapNodeType.End)
                _issues.Add("错误 · 终点层不是 End");
            if (boss != null && boss.nodeType != MapNodeType.Boss)
                _issues.Add("错误 · 倒数第二层不是 Boss");

            if (missingTemplate > 0)
                _issues.Add($"警告 · {missingTemplate} 个节点没有引用模板, 会沿用生成器默认敌人/掉落");

            int crossing = FindCrossing(nodes);
            if (crossing >= 0) _issues.Add($"警告 · 第 {crossing} 层存在交叉边");
        }

        private static bool HasId(List<MapNodeDef> nodes, int id) => FindNode(nodes, id) != null;

        private static MapNodeDef FindNode(List<MapNodeDef> nodes, int id)
        {
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null && nodes[i].id == id) return nodes[i];
            return null;
        }

        private static int FirstIdAtLayer(List<MapNodeDef> nodes, int layer)
        {
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null && nodes[i].layer == layer) return nodes[i].id;
            return -1;
        }

        private static int CountLayer(List<MapNodeDef> nodes, int layer)
        {
            int n = 0;
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i] != null && nodes[i].layer == layer) n++;
            return n;
        }

        /// <summary>同层出边端点顺序反转即交叉.</summary>
        private static int FindCrossing(List<MapNodeDef> nodes)
        {
            List<StageEdge> edges = new List<StageEdge>();

            for (int i = 0; i < nodes.Count; i++)
            {
                MapNodeDef node = nodes[i];
                if (node == null || node.nextIds == null) continue;

                for (int n = 0; n < node.nextIds.Count; n++)
                    edges.Add(new StageEdge { From = node.col, To = -1, Layer = node.layer, NextId = node.nextIds[n] });
            }

            for (int e = 0; e < edges.Count; e++)
            {
                MapNodeDef target = FindNode(nodes, edges[e].NextId);
                if (target != null) edges[e] = new StageEdge
                {
                    From = edges[e].From, To = target.col, Layer = edges[e].Layer, NextId = edges[e].NextId
                };
            }

            for (int layer = 0; layer < 40; layer++)
            {
                List<StageEdge> pair = new List<StageEdge>();
                for (int e = 0; e < edges.Count; e++)
                    if (edges[e].Layer == layer && edges[e].To >= 0) pair.Add(edges[e]);

                for (int i = 0; i < pair.Count; i++)
                {
                    for (int j = i + 1; j < pair.Count; j++)
                    {
                        if (pair[i].From == pair[j].From || pair[i].To == pair[j].To) continue;
                        if ((pair[i].From < pair[j].From) != (pair[i].To < pair[j].To)) return layer;
                    }
                }
            }

            return -1;
        }

        private struct StageEdge
        {
            public int From;
            public int To;
            public int Layer;
            public int NextId;
        }
    }
}
