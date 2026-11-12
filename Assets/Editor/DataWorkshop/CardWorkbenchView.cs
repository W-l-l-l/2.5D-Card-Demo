using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 卡牌页: 左侧检索列表, 右侧卡面预览 + 字段表单 + 校验 + 批量操作.
    /// 只读写 CardItemSO 与 CardLibrarySO, 不碰存档与运行时数据.
    /// </summary>
    public class CardWorkbenchView
    {
        private const float SidebarWidth = 358f;
        private const float PreviewHeight = 262f;

        private static readonly string[] ElementNames = { "五行:全部", "金", "木", "水", "火", "土" };
        private static readonly string[] QualityNames = { "品质:全部", "普通", "精良", "稀有", "绝世" };
        private static readonly string[] TypeNames = { "类型:全部", "攻击", "技能", "负面" };
        private static readonly string[] SortNames = { "按卡号", "按卡名", "按费用" };

        private readonly EditorWindow _host;

        private List<CardItemSO> _cards = new List<CardItemSO>();
        private CardLibrarySO _library;
        private HashSet<int> _libraryIds = new HashSet<int>();
        private readonly Dictionary<int, int> _idCount = new Dictionary<int, int>();

        private string _search = "";
        private int _elementFilter;
        private int _qualityFilter;
        private int _typeFilter;
        private int _sortMode;

        private CardItemSO _selected;
        private SerializedObject _serialized;
        private readonly HashSet<int> _batch = new HashSet<int>();

        private Vector2 _listScroll;
        private Vector2 _inspectorScroll;

        private int _batchCost = 1;
        private CardQuality _batchQuality = CardQuality.Common;
        private ElementType _batchElement = ElementType.Metal;

        private readonly List<string> _issues = new List<string>();

        private GUIStyle _rowStyle;

        public CardWorkbenchView(EditorWindow host)
        {
            _host = host;
            Refresh();
        }

        /// <summary>重新扫盘, 清掉失效引用.</summary>
        public void Refresh()
        {
            _cards = WorkshopGUI.LoadAllCards();
            _library = WorkshopGUI.FindLibrary();
            _libraryIds = WorkshopGUI.LoadLibraryIds(_library);

            _idCount.Clear();
            for (int i = 0; i < _cards.Count; i++)
            {
                CardItemSO c = _cards[i];
                _idCount.TryGetValue(c.id, out int n);
                _idCount[c.id] = n + 1;
            }

            if (_selected == null || !_cards.Contains(_selected))
            {
                _selected = null;
                _serialized = null;
            }
        }

        public void Dispose()
        {
            _serialized = null;
            _selected = null;
        }

        public void OnGUI()
        {
            GUILayout.BeginHorizontal();
            DrawSidebar();
            DrawMain();
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------
        // 左侧列表
        // ------------------------------------------------------------------

        private void DrawSidebar()
        {
            GUILayout.BeginVertical(GUILayout.Width(SidebarWidth));

            GUILayout.BeginHorizontal();
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarTextField, GUILayout.Height(18f));
            if (GUILayout.Button("×", EditorStyles.toolbarButton, GUILayout.Width(22f))) _search = "";
            GUILayout.EndHorizontal();

            _elementFilter = EditorGUILayout.Popup("五行", _elementFilter, ElementNames);
            _qualityFilter = EditorGUILayout.Popup("品质", _qualityFilter, QualityNames);
            _typeFilter = EditorGUILayout.Popup("类型", _typeFilter, TypeNames);
            _sortMode = EditorGUILayout.Popup("排序", _sortMode, SortNames);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("刷新")) Refresh();
            if (GUILayout.Button("全选")) SelectAllVisible();
            if (GUILayout.Button("清空")) _batch.Clear();
            if (GUILayout.Button("新建")) CreateCard(false);
            if (GUILayout.Button("复制")) CreateCard(true);
            GUILayout.EndHorizontal();

            List<CardItemSO> visible = Filtered();
            EditorGUILayout.LabelField($"共 {_cards.Count} 张 · 显示 {visible.Count} 张 · 批量已选 {_batch.Count}",
                                       EditorStyles.miniLabel);

            _listScroll = GUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));

            for (int i = 0; i < visible.Count; i++) DrawRow(visible[i], i);

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawRow(CardItemSO card, int index)
        {
            if (_rowStyle == null)
                _rowStyle = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft };

            Rect row = GUILayoutUtility.GetRect(0f, 22f, GUILayout.ExpandWidth(true));

            if (Event.current.type == EventType.Repaint)
            {
                if (card == _selected)
                    EditorGUI.DrawRect(row, new Color(0.24f, 0.45f, 0.72f, 0.55f));
                else if (index % 2 == 0)
                    EditorGUI.DrawRect(row, new Color(1f, 1f, 1f, 0.03f));
            }

            int instanceId = card.GetInstanceID();
            bool picked = _batch.Contains(instanceId);
            bool newPicked = EditorGUI.Toggle(new Rect(row.x + 4f, row.y + 4f, 14f, 14f), picked);
            if (newPicked != picked)
            {
                if (newPicked) _batch.Add(instanceId);
                else _batch.Remove(instanceId);
            }

            EditorGUI.DrawRect(new Rect(row.x + 22f, row.y + 8f, 6f, 6f),
                               WorkshopGUI.ElementColor(card.elementType));

            bool inLibrary = _libraryIds.Contains(card.id);
            _idCount.TryGetValue(card.id, out int dup);

            string flag = (dup > 1 ? "! " : "") + (inLibrary ? "" : "· ");
            string text = $"{flag}{card.id}  {(string.IsNullOrEmpty(card.cardName) ? "(未命名)" : card.cardName)}" +
                          $"    {card.baseCost}费";

            Color old = _rowStyle.normal.textColor;
            _rowStyle.normal.textColor = inLibrary
                ? (dup > 1 ? new Color(0.95f, 0.55f, 0.45f) : EditorStyles.label.normal.textColor)
                : new Color(0.88f, 0.80f, 0.45f);

            GUI.Label(new Rect(row.x + 32f, row.y, row.width - 36f, row.height), text, _rowStyle);
            _rowStyle.normal.textColor = old;

            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                row.Contains(Event.current.mousePosition))
            {
                Select(card);
                Event.current.Use();
            }
        }

        private void Select(CardItemSO card)
        {
            if (_selected == card) return;

            _selected = card;
            _serialized = card != null ? new SerializedObject(card) : null;
            BuildIssues();
            _host?.Repaint();
        }

        private void SelectAllVisible()
        {
            List<CardItemSO> visible = Filtered();
            for (int i = 0; i < visible.Count; i++) _batch.Add(visible[i].GetInstanceID());
        }

        private List<CardItemSO> Filtered()
        {
            List<CardItemSO> result = new List<CardItemSO>();
            string key = string.IsNullOrEmpty(_search) ? "" : _search.Trim();

            for (int i = 0; i < _cards.Count; i++)
            {
                CardItemSO c = _cards[i];
                if (_elementFilter > 0 && (int)c.elementType != _elementFilter) continue;
                if (_qualityFilter > 0 && (int)c.cardQuality != _qualityFilter - 1) continue;
                if (_typeFilter > 0 && (int)c.cardMainType != _typeFilter - 1) continue;
                if (key.Length > 0 && !Match(c, key)) continue;
                result.Add(c);
            }

            if (_sortMode == 1) result.Sort((a, b) => string.Compare(a.cardName, b.cardName, StringComparison.Ordinal));
            else if (_sortMode == 2) result.Sort((a, b) => a.baseCost != b.baseCost
                ? a.baseCost.CompareTo(b.baseCost)
                : a.id.CompareTo(b.id));

            return result;
        }

        private static bool Match(CardItemSO card, string key)
        {
            if (!string.IsNullOrEmpty(card.cardName) &&
                card.cardName.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(card.description) &&
                card.description.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0) return true;

            return card.id.ToString().Contains(key);
        }

        // ------------------------------------------------------------------
        // 右侧主区
        // ------------------------------------------------------------------

        private void DrawMain()
        {
            GUILayout.BeginVertical();

            if (_selected == null)
            {
                EditorGUILayout.HelpBox("左侧选一张卡牌开始编辑。列表里 黄色 = 未登记进卡池, ! = 卡号重复。",
                                        MessageType.Info);
                GUILayout.EndVertical();
                return;
            }

            GUILayout.BeginHorizontal();
            Rect face = GUILayoutUtility.GetRect(182f, PreviewHeight, GUILayout.Width(182f),
                                                 GUILayout.Height(PreviewHeight));
            WorkshopGUI.DrawCardFace(face, _selected);
            DrawSummary();
            GUILayout.EndHorizontal();

            DrawIssues();

            _inspectorScroll = GUILayout.BeginScrollView(_inspectorScroll, GUILayout.ExpandHeight(true));

            if (_serialized == null || _serialized.targetObject != _selected)
                _serialized = new SerializedObject(_selected);

            _serialized.Update();
            DrawFields(_serialized);
            if (_serialized.ApplyModifiedProperties()) BuildIssues();

            GUILayout.EndScrollView();

            DrawActionBar();
            GUILayout.EndVertical();
        }

        private void DrawSummary()
        {
            GUILayout.BeginVertical();
            GUILayout.Label(string.IsNullOrEmpty(_selected.cardName) ? "(未命名)" : _selected.cardName,
                            EditorStyles.boldLabel);

            EditorGUILayout.LabelField("资产路径", AssetDatabase.GetAssetPath(_selected), EditorStyles.miniLabel);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"卡号 {_selected.id}", EditorStyles.miniLabel, GUILayout.Width(90f));
            GUILayout.Label($"费用 {_selected.baseCost}", EditorStyles.miniLabel, GUILayout.Width(90f));
            GUILayout.Label($"效果 {(_selected.effectDatas == null ? 0 : _selected.effectDatas.Count)} 条",
                            EditorStyles.miniLabel);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(_selected.cardMainType.ToString(), EditorStyles.miniLabel, GUILayout.Width(90f));
            GUILayout.Label(_selected.elementType.ToString(), EditorStyles.miniLabel, GUILayout.Width(90f));
            GUILayout.Label(_selected.cardQuality.ToString(), EditorStyles.miniLabel);
            GUILayout.EndHorizontal();

            bool inLibrary = _libraryIds.Contains(_selected.id);
            if (!inLibrary)
            {
                GUILayout.Label("未登记进 CardLibrary.asset, 游戏内不会出现", EditorStyles.miniLabel);
            }
            else
            {
                GUILayout.Label("已登记进卡池", EditorStyles.miniLabel);
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();
        }

        private void DrawIssues()
        {
            if (_issues.Count == 0)
            {
                EditorGUILayout.HelpBox("校验通过", MessageType.Info);
                return;
            }

            int shown = Mathf.Min(_issues.Count, 6);
            for (int i = 0; i < shown; i++)
            {
                string text = _issues[i];
                MessageType type = text.StartsWith("错误") ? MessageType.Error
                                 : text.StartsWith("警告") ? MessageType.Warning
                                 : MessageType.Info;
                EditorGUILayout.HelpBox(text, type);
            }

            if (_issues.Count > shown)
                EditorGUILayout.LabelField($"另有 {_issues.Count - shown} 条", EditorStyles.miniLabel);
        }

        private void DrawFields(SerializedObject so)
        {
            WorkshopGUI.Section("身份");
            Prop(so, "id");
            Prop(so, "cardName");
            Prop(so, "description");

            WorkshopGUI.Section("美术");
            Prop(so, "cardArt");
            Prop(so, "frameSprite");

            WorkshopGUI.Section("分类");
            Prop(so, "cardMainType");
            Prop(so, "elementType");
            Prop(so, "cardQuality");

            WorkshopGUI.Section("消耗与目标");
            Prop(so, "baseCost");
            Prop(so, "cardExitTag");
            Prop(so, "cardTarget");

            WorkshopGUI.Section("效果列表");
            EffectListDrawer.Draw(so);
            GUILayout.Space(6f);
        }

        private static void Prop(SerializedObject so, string name)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) return;

            EditorGUILayout.PropertyField(p, new GUIContent(WorkshopGUI.Label(name)), true);
        }

        private void DrawActionBar()
        {
            WorkshopGUI.Section($"批量操作 (已选 {_batch.Count} 张)");

            GUILayout.BeginHorizontal();
            _batchCost = EditorGUILayout.IntField(_batchCost, GUILayout.Width(60f));
            if (GUILayout.Button("设为该费用")) ApplyBatch("批量改费用", c => c.baseCost = Mathf.Max(0, _batchCost));
            if (GUILayout.Button("费用 +1")) ApplyBatch("批量改费用", c => c.baseCost = Mathf.Max(0, c.baseCost + 1));
            if (GUILayout.Button("费用 -1")) ApplyBatch("批量改费用", c => c.baseCost = Mathf.Max(0, c.baseCost - 1));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            _batchQuality = (CardQuality)EditorGUILayout.EnumPopup(_batchQuality, GUILayout.Width(96f));
            if (GUILayout.Button("应用品质")) ApplyBatch("批量改品质", c => c.cardQuality = _batchQuality);
            _batchElement = (ElementType)EditorGUILayout.EnumPopup(_batchElement, GUILayout.Width(78f));
            if (GUILayout.Button("应用五行")) ApplyBatch("批量改五行", c => c.elementType = _batchElement);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("选中卡登记进卡池")) RegisterSelected();
            if (GUILayout.Button("批量登记进卡池")) RegisterBatch();
            if (GUILayout.Button("保存资产")) AssetDatabase.SaveAssets();
            if (GUILayout.Button("在 Project 中定位")) EditorGUIUtility.PingObject(_selected);
            GUILayout.EndHorizontal();
        }

        // ------------------------------------------------------------------
        // 批量与资产操作
        // ------------------------------------------------------------------

        private void ApplyBatch(string undoName, Action<CardItemSO> mutate)
        {
            if (_batch.Count == 0) return;

            int changed = 0;
            for (int i = 0; i < _cards.Count; i++)
            {
                CardItemSO card = _cards[i];
                if (!_batch.Contains(card.GetInstanceID())) continue;

                Undo.RecordObject(card, undoName);
                mutate(card);
                EditorUtility.SetDirty(card);
                changed++;
            }

            AssetDatabase.SaveAssets();
            _serialized?.Update();
            BuildIssues();
            Debug.Log($"[数据工坊] {undoName}: 已改 {changed} 张");
        }

        private void RegisterSelected()
        {
            if (_selected == null) return;
            if (AddToLibrary(new List<CardItemSO> { _selected }))
                Debug.Log($"[数据工坊] 卡 {_selected.id} 已登记进卡池");
        }

        private void RegisterBatch()
        {
            if (_batch.Count == 0) return;

            List<CardItemSO> list = new List<CardItemSO>();
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_batch.Contains(_cards[i].GetInstanceID())) list.Add(_cards[i]);
            }

            if (!AddToLibrary(list)) return;

            AssetDatabase.SaveAssets();
            _serialized?.Update();
            BuildIssues();
            Debug.Log($"[数据工坊] 已登记 {list.Count} 张卡进卡池");
        }

        private bool AddToLibrary(List<CardItemSO> cards)
        {
            if (_library == null)
            {
                EditorUtility.DisplayDialog("数据工坊", "项目里找不到 CardLibrarySO 资产", "好");
                return false;
            }

            Undo.RecordObject(_library, "登记卡池");
            int added = 0;

            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] == null) continue;
                if (_library.cards.Contains(cards[i])) continue;

                _library.cards.Add(cards[i]);
                added++;
            }

            EditorUtility.SetDirty(_library);
            AssetDatabase.SaveAssets();
            _libraryIds = WorkshopGUI.LoadLibraryIds(_library);
            Debug.Log($"[数据工坊] 卡池新增 {added} 条");
            return true;
        }

        private void CreateCard(bool duplicate)
        {
            int maxId = 0;
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].id < 900 && _cards[i].id > maxId) maxId = _cards[i].id;
            }

            CardItemSO asset = ScriptableObject.CreateInstance<CardItemSO>();
            if (duplicate && _selected != null)
            {
                EditorUtility.CopySerialized(_selected, asset);
                asset.cardName = _selected.cardName + "_副本";
            }
            else
            {
                asset.cardName = "新卡" + (maxId + 1);
                asset.description = "";
                asset.effectDatas = new List<CardEffectData>();
            }

            asset.id = maxId + 1;

            const string folder = "Assets/Data/NewCard";
            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{folder}/Card_{asset.id:0000}_新卡.asset");

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Refresh();
            Select(asset);
            EditorGUIUtility.PingObject(asset);
            Debug.Log($"[数据工坊] 已新建 {path}");
        }

        // ------------------------------------------------------------------
        // 校验
        // ------------------------------------------------------------------

        private void BuildIssues()
        {
            _issues.Clear();
            if (_selected == null) return;

            CardItemSO card = _selected;

            if (card.id <= 0) _issues.Add("错误 · 卡号必须大于 0");

            if (_idCount.TryGetValue(card.id, out int dup) && dup > 1)
                _issues.Add($"错误 · 卡号 {card.id} 与另外 {dup - 1} 张卡重复, 卡池只会认第一张");

            if (!_libraryIds.Contains(card.id))
                _issues.Add("警告 · 未登记进 CardLibrary.asset, 游戏内查不到这张卡");

            if (string.IsNullOrWhiteSpace(card.cardName)) _issues.Add("错误 · 卡名为空");
            if (string.IsNullOrWhiteSpace(card.description)) _issues.Add("提示 · 描述为空");
            if (card.cardArt == null) _issues.Add("警告 · cardArt 为空, 卡面会是空白");
            if (card.frameSprite == null) _issues.Add("警告 · frameSprite 为空, 卡面没有边框");
            if (card.baseCost < 0) _issues.Add("错误 · 费用不能为负");

            if (card.cardMainType == CardMainType.Negative && card.cardExitTag == CardExitTag.Void)
                _issues.Add("错误 · 负面牌不能配 Void 词条");

            if (card.effectDatas == null || card.effectDatas.Count == 0)
            {
                _issues.Add("警告 · 没有任何效果");
                return;
            }

            for (int i = 0; i < card.effectDatas.Count; i++)
            {
                CardEffectData e = card.effectDatas[i];
                if (e == null)
                {
                    _issues.Add("错误 · 效果 [" + (i + 1) + "] 为空引用");
                    continue;
                }

                string tag = "效果 [" + (i + 1) + "] " + e.effectType;

                switch (e.effectType)
                {
                    case EffectType.ApplyStatusToTarget:
                    case EffectType.ApplyStatusToSelf:
                        if (e.buffSO == null) _issues.Add("错误 · " + tag + " 没有选状态 (buffSO)");
                        break;

                    case EffectType.RemoveStatus:
                        if (e.removeStatusId == StatusId.None)
                            _issues.Add("提示 · " + tag + " 没有选要移除的状态");
                        break;

                    case EffectType.AddCardToHand_Self:
                    case EffectType.AddCardToDraw_Self:
                    case EffectType.AddCardToDiscard_Self:
                    case EffectType.AddCardToHand_Target:
                    case EffectType.AddCardToDraw_Target:
                    case EffectType.AddCardToDiscard_Target:
                    case EffectType.ExileCard:
                    case EffectType.DestroyCard:
                        if (e.cardRuntime == null || e.cardRuntime.cardItemSO == null)
                            _issues.Add("错误 · " + tag + " 没有选要生成的卡牌");
                        break;

                    case EffectType.DamageToTarget:
                    case EffectType.DamageToSelf:
                        if (e.damageMultiplier <= 0f && e.damage_True <= 0f)
                            _issues.Add("警告 · " + tag + " 伤害为 0");
                        if (e.hitCount <= 0)
                            _issues.Add("错误 · " + tag + " 段数必须大于 0");
                        break;

                    case EffectType.HealToTarget:
                    case EffectType.HealToSelf:
                        if (e.healMultiplier <= 0f && e.heal_True <= 0f)
                            _issues.Add("警告 · " + tag + " 治疗量为 0");
                        break;
                }

                bool isCardMaker = e.effectType == EffectType.AddCardToHand_Self ||
                                   e.effectType == EffectType.AddCardToDraw_Self ||
                                   e.effectType == EffectType.AddCardToDiscard_Self ||
                                   e.effectType == EffectType.AddCardToHand_Target ||
                                   e.effectType == EffectType.AddCardToDraw_Target ||
                                   e.effectType == EffectType.AddCardToDiscard_Target;

                if (!isCardMaker && e.cardRuntime != null && e.cardRuntime.cardItemSO != null)
                    _issues.Add("提示 · " + tag + " 挂了无用的卡牌引用, 建议清空");
            }
        }
    }
}
