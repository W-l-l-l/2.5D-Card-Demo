using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LanJie.DataWorkshop
{
    /// <summary>
    /// 数据工坊共用绘制工具: 颜色表, 字段中文名, 精灵与卡面预览, 资产查找.
    /// 全部静态无状态, 不持有任何资产引用.
    /// </summary>
    public static class WorkshopGUI
    {
        /// <summary>字段名 -> 中文标签, 只收录面板上会出现的字段.</summary>
        private static readonly Dictionary<string, string> LabelMap = new Dictionary<string, string>
        {
            { "id", "卡号" },
            { "cardName", "卡名" },
            { "description", "描述" },
            { "cardArt", "卡面图" },
            { "frameSprite", "卡框" },
            { "cardMainType", "类型" },
            { "elementType", "五行" },
            { "cardQuality", "品质" },
            { "baseCost", "费用" },
            { "cardExitTag", "离场词条" },
            { "cardTarget", "目标" },
            { "effectDatas", "效果列表" },
            { "effectType", "效果类型" },
            { "value", "数值" },
            { "damageType", "伤害来源属性" },
            { "damage_True", "固定伤害" },
            { "damageMultiplier", "伤害倍率" },
            { "hitCount", "段数" },
            { "healType", "治疗来源属性" },
            { "heal_True", "固定治疗" },
            { "healMultiplier", "治疗倍率" },
            { "shieldType", "护盾来源属性" },
            { "shield_True", "固定护盾" },
            { "shieldMultiplier", "护盾倍率" },
            { "buffSO", "施加的状态" },
            { "AddBuffStackCount", "施加层数" },
            { "removeStatusId", "移除的状态" },
            { "removeBuffStackCount", "移除层数" },
            { "cardRuntime", "增加卡牌" },
            { "cardItemSO", "卡牌" }
        };

        /// <summary>取字段中文名, 未收录时原样返回.</summary>
        public static string Label(string field) =>
            field != null && LabelMap.TryGetValue(field, out string s) ? s : field;

        /// <summary>五行配色, 用于色条与列表圆点.</summary>
        public static Color ElementColor(ElementType e)
        {
            switch (e)
            {
                case ElementType.Metal: return new Color(0.86f, 0.74f, 0.36f);
                case ElementType.Wood: return new Color(0.42f, 0.76f, 0.45f);
                case ElementType.Water: return new Color(0.38f, 0.64f, 0.92f);
                case ElementType.Fire: return new Color(0.90f, 0.40f, 0.33f);
                case ElementType.Earth: return new Color(0.72f, 0.58f, 0.38f);
                default: return new Color(0.55f, 0.55f, 0.58f);
            }
        }

        /// <summary>品质配色.</summary>
        public static Color QualityColor(CardQuality q)
        {
            switch (q)
            {
                case CardQuality.Fine: return new Color(0.42f, 0.78f, 0.46f);
                case CardQuality.Rare: return new Color(0.38f, 0.62f, 0.95f);
                case CardQuality.Peerless: return new Color(0.92f, 0.58f, 0.24f);
                default: return new Color(0.62f, 0.62f, 0.66f);
            }
        }

        /// <summary>按精灵在纹理中的区域绘制, 兼容图集.</summary>
        public static void DrawSprite(Rect rect, Sprite sprite, Color tint)
        {
            if (sprite == null) return;

            Texture texture = sprite.texture;
            if (texture == null) return;

            Rect r = sprite.rect;
            if (r.width <= 0f || r.height <= 0f) return;

            Rect uv = new Rect(r.x / texture.width, r.y / texture.height,
                               r.width / texture.width, r.height / texture.height);

            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
            GUI.color = old;
        }

        private static GUIStyle _nameStyle;
        private static GUIStyle _smallStyle;
        private static GUIStyle _centerStyle;

        /// <summary>延迟创建样式, GUI.skin 只能在 OnGUI 内取.</summary>
        private static void EnsureStyles()
        {
            if (_nameStyle != null) return;

            _nameStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.UpperCenter,
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            _nameStyle.normal.textColor = new Color(0.96f, 0.93f, 0.84f);

            _smallStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.UpperCenter,
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            _smallStyle.normal.textColor = new Color(0.82f, 0.82f, 0.84f);

            _centerStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                alignment = TextAnchor.MiddleCenter
            };
        }

        /// <summary>在给定矩形里画一张卡面预览.</summary>
        public static void DrawCardFace(Rect rect, CardItemSO card)
        {
            EnsureStyles();

            if (card == null)
            {
                EditorGUI.DrawRect(rect, new Color(0.14f, 0.14f, 0.16f));
                GUI.Label(rect, "未选择卡牌", _centerStyle);
                return;
            }

            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.14f));

            if (card.frameSprite != null)
                DrawSprite(rect, card.frameSprite, Color.white);
            else
                EditorGUI.DrawRect(rect, new Color(0.20f, 0.20f, 0.23f));

            Rect art = new Rect(rect.x + rect.width * 0.07f,
                                rect.y + rect.height * 0.06f,
                                rect.width * 0.86f,
                                rect.height * 0.58f);

            if (card.cardArt != null)
            {
                DrawSprite(art, card.cardArt, Color.white);
            }
            else
            {
                EditorGUI.DrawRect(art, new Color(0.24f, 0.24f, 0.27f));
                GUI.Label(art, "无卡面图", _centerStyle);
            }

            Rect band = new Rect(rect.x + rect.width * 0.08f,
                                 rect.y + rect.height * 0.64f,
                                 rect.width * 0.84f,
                                 rect.height * 0.30f);
            EditorGUI.DrawRect(band, new Color(0f, 0f, 0f, 0.55f));

            Rect nameRect = new Rect(band.x + 4f, band.y + 3f, band.width - 8f, 26f);
            GUI.Label(nameRect, string.IsNullOrEmpty(card.cardName) ? "(未命名)" : card.cardName, _nameStyle);

            Rect descRect = new Rect(band.x + 6f, band.y + 30f, band.width - 12f, band.height - 34f);
            GUI.Label(descRect, card.description ?? "", _smallStyle);

            EditorGUI.DrawRect(new Rect(rect.x + rect.width * 0.02f, rect.y + rect.height * 0.02f,
                                         rect.width * 0.025f, rect.height * 0.96f), ElementColor(card.elementType));

            Rect costRect = new Rect(rect.x + rect.width * 0.02f, rect.y + rect.height * 0.02f, 30f, 30f);
            EditorGUI.DrawRect(costRect, new Color(0f, 0f, 0f, 0.72f));
            GUI.Label(costRect, card.baseCost.ToString(), _centerStyle);

            Rect qualityRect = new Rect(rect.xMax - 14f, rect.y + rect.height * 0.02f,
                                        rect.width * 0.03f, rect.height * 0.96f);
            EditorGUI.DrawRect(qualityRect, QualityColor(card.cardQuality));
        }

        /// <summary>取项目里全部卡牌资产, 按卡号升序.</summary>
        public static List<CardItemSO> LoadAllCards()
        {
            List<CardItemSO> list = new List<CardItemSO>();
            string[] guids = AssetDatabase.FindAssets("t:CardItemSO", new[] { "Assets" });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                CardItemSO card = AssetDatabase.LoadAssetAtPath<CardItemSO>(path);
                if (card != null) list.Add(card);
            }

            list.Sort((a, b) => a.id.CompareTo(b.id));
            return list;
        }

        /// <summary>取全局卡池资产, 找不到返回 null.</summary>
        public static CardLibrarySO FindLibrary()
        {
            string[] guids = AssetDatabase.FindAssets("t:CardLibrarySO");
            if (guids.Length == 0) return null;

            return AssetDatabase.LoadAssetAtPath<CardLibrarySO>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        /// <summary>取卡池里已登记的卡号集合.</summary>
        public static HashSet<int> LoadLibraryIds(CardLibrarySO library)
        {
            HashSet<int> set = new HashSet<int>();
            if (library == null || library.cards == null) return set;

            for (int i = 0; i < library.cards.Count; i++)
            {
                CardItemSO c = library.cards[i];
                if (c != null) set.Add(c.id);
            }
            return set;
        }

        /// <summary>取卡号 -> 卡牌资产的映射, 存档页显示卡名用.</summary>
        public static Dictionary<int, CardItemSO> LoadCardMap()
        {
            Dictionary<int, CardItemSO> map = new Dictionary<int, CardItemSO>();
            List<CardItemSO> cards = LoadAllCards();

            for (int i = 0; i < cards.Count; i++)
            {
                if (!map.ContainsKey(cards[i].id)) map.Add(cards[i].id, cards[i]);
            }
            return map;
        }

        /// <summary>小标题: 一条分隔线加标题.</summary>
        public static void Section(string title)
        {
            EditorGUILayout.Space(4f);
            Rect r = EditorGUILayout.GetControlRect(false, 18f);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - 1f, r.width, 1f), new Color(0.32f, 0.32f, 0.35f));
            GUI.Label(r, title, EditorStyles.boldLabel);
        }

        /// <summary>解析存档根目录: 优先反射 GameSaveManager 的私有 Dir, 其次手填缓存.</summary>
        public static string ResolveSaveRoot()
        {
            try
            {
                Type type = null;
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

                for (int i = 0; i < assemblies.Length; i++)
                {
                    type = assemblies[i].GetType("GameSaveManager", false);
                    if (type != null) break;
                }

                if (type != null)
                {
                    PropertyInfo p = type.GetProperty("Dir",
                        BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

                    if (p != null)
                    {
                        string dir = p.GetValue(null) as string;
                        if (!string.IsNullOrEmpty(dir)) return dir;
                    }
                }
            }
            catch (Exception)
            {
                // 反射失败不阻断, 退回手填路径
            }

            return EditorPrefs.GetString("LanJie.DataWorkshop.SaveRoot", "");
        }

        /// <summary>槽位存档路径: 0 = Temp 临时档, 1..10 = 正式档.</summary>
        public static string SaveFilePath(string root, int slot)
        {
            if (string.IsNullOrEmpty(root)) return "";

            return slot <= 0
                ? Path.Combine(root, "Temp", "carddeck.json")
                : Path.Combine(root, "Save" + slot, "carddeck.commit.json");
        }
    }
}
