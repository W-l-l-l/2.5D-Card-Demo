using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 批量把工程内 TMP 文本的字体换成中文字体（或还原回默认西文字体），
/// 并修复因字体资产重建而**悬空的材质引用**。
///
/// 用法：菜单 沧澜界 → 字体 →
///   1. 应用中文字体到全部文本
///   2. 还原为默认西文字体
///   3. 检查并修复文本字体引用（不动字体，只修悬空引用）
///
/// ---------------------------------------------------------------------------
/// 为什么需要这个工具，而不是在 Unity 里手工一个个拖：
///
///   1. **重建字体资产会让材质引用悬空** —— ChineseFontBuilder 走
///      DeleteAsset + CreateAsset。实测（2026-09-14）：
///        · GUID **不会**变（仍是 047cff6d…）—— 所以"字体"这一侧看不出问题；
///        · 变的是**材质子资产的 local fileID**。
///      于是 prefab 里 `m_sharedMaterial: {fileID: 旧ID, guid: 同一个GUID}`
///      变成悬空引用，Editor 里报：
///        MissingReferenceException: The variable m_sharedMaterial of
///        TextMeshProUGUI doesn't exist anymore.
///      报错点还不在出问题的文本上，而在**任意一个 TMP 材质被选中时**
///      （TMP_SubMeshUI.ON_MATERIAL_PROPERTY_CHANGED 是全局事件），
///      所以很难反查。重烘之后必须点一次本工具修回。
///
///   2. **粗体要单独接** —— 普惠体 55-Regular 与 85-Bold 是两份独立资产。
///      TMP 只有在 fontWeightTable[7] 里挂了 85-Bold 才会用真粗体，
///      否则用 SDF 膨胀出来的伪粗体（中文笔画密，伪粗体糊成一团）。
///      注意：**字重表挂在字体资产上，重建资产即丢失**，所以也要一并重接。
///
/// ---------------------------------------------------------------------------
/// 两个关键实现约束（都踩过）：
///
///   · **不能靠 `text.font = font` 来顺带修材质。** TMP_Text.font 的 setter 是
///     `if (m_fontAsset == value) return;`（TMP_Text.cs:176）—— 字体相同时直接返回，
///     连 LoadFontAsset() 都不调，材质永远修不到。必须显式赋 fontSharedMaterial。
///
///   · **只有 `fontSharedMaterial == null` 才能判定"悬空"。** Unity 解析不出引用时
///     给的就是 null；反过来，值不为 null 却不能保证它落盘正确，所以对
///     "字体资产内嵌材质"这一类还要主动重写一次（见 NeedsRewrite）。
///
/// ---------------------------------------------------------------------------
/// 只处理 **prefab**，场景（.unity）一律只读检查、不落盘：
///   - 文本都在 prefab 里，场景里直挂的 TMP 文本为零；
///   - 保存场景是侵入性操作，会打断正在编辑的场景；
///   - 场景新文本走 TMP 默认字体，而默认字体已指向中文字体，无需处理。
/// </summary>
public static class ChineseFontSwitcher
{
    //==================== 路径 ====================

    private const string ChineseFontPath = "Assets/Graphics/Font/Chinese/AlibabaPuHuiTi-3-55-Regular SDF.asset";
    private const string ChineseBoldPath = "Assets/Graphics/Font/Chinese/AlibabaPuHuiTi-3-85-Bold SDF.asset";
    private const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    /// <summary>TMP 自带的第三方示例资源，不动它。</summary>
    private static readonly string[] ExcludedPrefixes = { "Assets/TextMesh Pro/" };

    /// <summary>TMP 取字重表的下标是 fontWeight / 100；FontWeight.Bold = 700 → 下标 7。</summary>
    private const int BoldWeightIndex = 7;

    //==================== 统计 ====================

    private sealed class Report
    {
        public int prefabsSaved;      // 实际写盘的 prefab 数
        public int fontChanged;       // 改掉字体的文本数
        public int fontMissing;       // 字体本身悬空的文本数（原本就是坏引用）
        public int matAssigned;       // 重写的材质引用数（含本来就正确的）
        public int matBroken;         // 其中**原本悬空/未落盘**的材质引用数
        public int sceneFontMissing;  // 场景内只读检查：字体悬空
        public int sceneMatMissing;   // 场景内只读检查：材质悬空
    }

    //==================== 入口 ====================

    [MenuItem("沧澜界/字体/应用中文字体到全部文本", false, 110)]
    public static void ApplyChineseFont()
    {
        TMP_FontAsset font = LoadFont(ChineseFontPath);
        if (font == null) return;

        LinkBoldWeight(font);
        ProcessAllPrefabs(font, true, "应用中文字体");
    }

    [MenuItem("沧澜界/字体/还原为默认西文字体", false, 111)]
    public static void RestoreDefaultFont()
    {
        TMP_FontAsset font = LoadFont(DefaultFontPath);
        if (font == null) return;

        ProcessAllPrefabs(font, false, "还原默认西文字体");
    }

    /// <summary>
    /// 不动字体，只修悬空引用。字体万一真的悬空（极罕见）就回落到 TMP 默认字体。
    /// 重建字体资产之后跑这一个即可。
    /// </summary>
    [MenuItem("沧澜界/字体/检查并修复文本字体引用", false, 112)]
    public static void RepairReferences()
    {
        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;

        if (fallback == null)
        {
            Debug.LogError("[字体] TMP 默认字体为空，无法确定修复目标。请先执行「构建中文字体资产」。");
            return;
        }

        ProcessAllPrefabs(fallback, false, "修复引用");
    }

    //==================== 粗体字重 ====================

    /// <summary>
    /// 把 85-Bold 挂到 55-Regular 的 fontWeightTable[Bold] 上。
    ///
    /// fontWeightTable 是 public 只读属性（TMP_FontAsset.cs:396），getter 直接返回内部数组本身，
    /// 所以对数组元素赋值能落盘 —— 不需要反射，也不用戳私有字段 m_FontWeightTable。
    /// 重建字体资产后这张表会回到全空，必须重接。
    /// </summary>
    private static void LinkBoldWeight(TMP_FontAsset regular)
    {
        TMP_FontAsset bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChineseBoldPath);

        if (bold == null)
        {
            Debug.LogWarning($"[字体] 找不到粗体资产：{ChineseBoldPath}，粗体将退化为伪粗体。");
            return;
        }

        TMP_FontWeightPair[] table = regular.fontWeightTable;

        if (table == null || table.Length <= BoldWeightIndex)
        {
            int len = table == null ? 0 : table.Length;
            Debug.LogWarning($"[字体] {regular.name} 的字重表长度不足（{len}），跳过粗体连接。");
            return;
        }

        if (table[BoldWeightIndex].regularTypeface == bold)
        {
            Debug.Log($"[字体] {regular.name} 的 Bold 字重已指向 {bold.name}，无需重复连接。");
            return;
        }

        table[BoldWeightIndex].regularTypeface = bold;
        EditorUtility.SetDirty(regular);
        Debug.Log($"[字体] 已把 {bold.name} 接为 {regular.name} 的 Bold 字重（fontWeightTable[{BoldWeightIndex}]）。");
    }

    //==================== 批量处理 ====================

    private static void ProcessAllPrefabs(TMP_FontAsset target, bool changeFont, string label)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

        var rep = new Report();
        int skipped = 0;

        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (IsExcluded(path))
                {
                    skipped++;
                    continue;
                }

                EditorUtility.DisplayProgressBar("切换 TMP 字体", path, (float)i / Mathf.Max(1, guids.Length));
                ProcessPrefab(path, target, changeFont, rep);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        ScanOpenScenes(rep);

        Debug.Log($"[字体] {label} 完成：写盘 {rep.prefabsSaved} 个 prefab；" +
                  $"改字体 {rep.fontChanged} 处；重写材质引用 {rep.matAssigned} 处" +
                  $"（其中**原本是坏引用** {rep.matBroken} 处）；" +
                  $"字体悬空 {rep.fontMissing} 处；跳过 {skipped} 个 TMP 示例文件。");

        if (rep.sceneFontMissing + rep.sceneMatMissing > 0)
        {
            Debug.LogWarning($"[字体] 场景内仍有悬空引用（只读检查，未改动场景）：" +
                             $"字体 {rep.sceneFontMissing} 处、材质 {rep.sceneMatMissing} 处。" +
                             $" 让 Unity 刷新一次（Ctrl+R）；若仍在，重开一次场景。");
        }
        else
        {
            Debug.Log("[字体] 场景内只读检查通过：没有悬空引用。");
        }

        Debug.Log("[字体] 若 Console 仍在刷 MissingReferenceException，那是编辑器内存里" +
                  "残留的旧对象（重建时被销毁的材料），重开场景或重启编辑器即清干净。");
    }

    /// <summary>
    /// 处理单个 prefab。用 LoadPrefabContents / SaveAsPrefabAsset 这一对：
    /// 读的是**磁盘上的 prefab 资产**，不碰你正在编辑的场景，prefab 的 GUID 也不变。
    /// </summary>
    private static void ProcessPrefab(string path, TMP_FontAsset target, bool changeFont, Report rep)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);

        try
        {
            bool dirty = false;
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);

            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];

                // 跳过嵌套 prefab 实例里的文本 —— 它们归各自的 prefab 资产管。
                // 在这里改只会在父 prefab 里留下一堆冗余 override，日后改子 prefab 不再联动。
                GameObject nearest = PrefabUtility.GetNearestPrefabInstanceRoot(text.gameObject);
                if (nearest != null && nearest != root) continue;

                if (FixOneText(text, target, changeFont, rep)) dirty = true;
            }

            if (!dirty) return;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            rep.prefabsSaved++;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>修一个文本组件。返回 true 表示改动了，需要写盘。</summary>
    private static bool FixOneText(TMP_Text text, TMP_FontAsset target, bool changeFont, Report rep)
    {
        bool changed = false;
        TMP_FontAsset owner = text.font;

        // ---------- 字体 ----------
        if (owner == null)
        {
            // 字体引用悬空：只有目标字体可回落。这一条要人眼复核，故单独计数并告警。
            rep.fontMissing++;
            Debug.LogWarning($"[字体] {text.name}：字体引用悬空，已回落到 {target.name}。请确认这是期望的字体。");
            text.font = target;
            owner = target;
            changed = true;
            rep.fontChanged++;
        }
        else if (changeFont && owner != target)
        {
            // setter 内部会调 LoadFontAsset()，材质一并重配
            text.font = target;
            owner = target;
            changed = true;
            rep.fontChanged++;
        }

        if (owner == null) return changed;

        // ---------- 材质 ----------
        Material want = owner.material;

        if (want == null)
        {
            // 字体资产自身没有内嵌材质（不该出现）。不要静默跳过 —— 那会把问题藏起来。
            Debug.LogWarning($"[字体] {text.name}：字体 {owner.name} 没有内嵌材质，材质未修。");
            return changed;
        }

        if (!NeedsRewrite(text.fontSharedMaterial)) return changed;

        // 区分"真坏引用"与"求稳重写"，报告里分开计数
        if (text.fontSharedMaterial == null ||
            string.IsNullOrEmpty(AssetDatabase.GetAssetPath(text.fontSharedMaterial)))
        {
            rep.matBroken++;
        }

        text.fontSharedMaterial = want;
        rep.matAssigned++;
        return true;
    }

    /// <summary>
    /// 这个材质引用是否该用字体资产的内嵌材质重写一遍。
    ///
    /// 三类命中：
    ///   1. null            —— 悬空引用（重建后旧 ID 从文件里消失）。
    ///   2. 资产路径为空     —— 内存里临时捏出来、没落盘的材质，重启即丢。
    ///   3. 路径以 .asset 结尾 —— **字体资产的内嵌材质**，其子资产 local fileID 会随重建漂移，
    ///                          所以每次都用当前值重写，保证落盘 ID 与资产一致。
    ///
    /// 反例（不动）：独立的 .mat 材质预设（描边、阴影变体）—— 那是故意配的，不能冲掉。
    /// </summary>
    private static bool NeedsRewrite(Material mat)
    {
        if (mat == null) return true;

        string path = AssetDatabase.GetAssetPath(mat);

        if (string.IsNullOrEmpty(path)) return true;

        return path.EndsWith(".asset", System.StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsExcluded(string path)
    {
        for (int i = 0; i < ExcludedPrefixes.Length; i++)
        {
            if (path.StartsWith(ExcludedPrefixes[i])) return true;
        }

        return false;
    }

    private static TMP_FontAsset LoadFont(string path)
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);

        if (font == null)
        {
            Debug.LogError($"[字体] 加载不到字体资产：{path}。请先执行「构建中文字体资产」。");
        }

        return font;
    }

    //==================== 场景只读检查 ====================

    /// <summary>
    /// 只读扫一遍已打开的场景，报出悬空引用，不做任何改动。
    /// 为什么要查场景：编辑器的报错来自**活动对象**上的 TMP_SubMeshUI，
    /// 场景里残留的坏对象恰好就是报错源，必须能看到。
    /// 为什么不改：保存场景会打断正在编辑的内容，而这类问题刷新/重开场景即自愈。
    /// </summary>
    private static void ScanOpenScenes(Report rep)
    {
        for (int s = 0; s < SceneManager.sceneCount; s++)
        {
            Scene scene = SceneManager.GetSceneAt(s);

            if (!scene.isLoaded) continue;

            GameObject[] roots = scene.GetRootGameObjects();

            for (int r = 0; r < roots.Length; r++)
            {
                TMP_Text[] texts = roots[r].GetComponentsInChildren<TMP_Text>(true);

                for (int t = 0; t < texts.Length; t++)
                {
                    if (texts[t].font == null)
                    {
                        rep.sceneFontMissing++;
                    }
                    else if (texts[t].fontSharedMaterial == null)
                    {
                        rep.sceneMatMissing++;
                    }
                }
            }
        }
    }
}
