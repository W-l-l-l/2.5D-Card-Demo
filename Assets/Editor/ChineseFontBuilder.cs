using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 把 Assets/MyFont 下的「阿里巴巴普惠体 3.0」烘焙成中文 TMP 字体资产。
///
/// 用法：菜单 沧澜界 → 字体 → 构建中文字体资产
///
/// 三条设计要点：
///   1. **AtlasPopulationMode.Dynamic** —— 图集不在编辑期定死，运行时按需补字形。
///      中文有 2 万+ 字形，静态全烘焙既慢又占空间；Dynamic 只为真正用到的字付费。
///   2. **预烘焙 3500 常用字** —— 消除运行中首次出现某个字时的生成卡顿；
///      字符集取 MyFont/3500 symbols.txt（覆盖现代汉语常用字，够 Demo 用）。
///   3. 生成结果写回 TMP Settings：既登记为 fallback，也设为**默认字体**
///      （m_defaultFontAsset）—— 一份字体同时覆盖中英文，新建文本自动用中文。
///
/// ⚠ **重新构建会让 prefab 的材质引用悬空**：本方法走 DeleteAsset + CreateAsset。
///   实测（2026-09-14）：GUID **不变**，但字体资产内嵌的**材质子资产会拿到新的
///   local fileID** —— 于是 prefab 里的 m_sharedMaterial 变成坏引用，Editor 报
///   "The variable m_sharedMaterial of TextMeshProUGUI doesn't exist anymore"。
///   同时新建资产的 fontWeightTable 是空的（粗体连接丢失）。
///   本方法在收尾时会**自动跑一遍应用流程**，把这两件事一起修好，不必手工补操作。
///
/// 迁移提示：本文件放在 Assets/Editor/（Unity 特殊目录，不需要 asmdef）。
///           执行《阶段0操作手册》S03、建好 LanJie.Editor 程序集后，把它移进该程序集。
/// </summary>
public static class ChineseFontBuilder
{
    //==================== 可调参数 ====================

    /// <summary>字体源目录。注意工程里是两层同名目录 —— 压缩包解压带出来的，别改成一层。</summary>
    private const string SourceRoot = "Assets/MyFont/AlibabaPuHuiTi-3/AlibabaPuHuiTi-3";

    /// <summary>产出目录</summary>
    private const string OutputDir = "Assets/Graphics/Font/Chinese";

    /// <summary>预烘焙字符集。置空字符串 = 纯动态生成（资产秒出，但运行中首次用字有生成开销）。</summary>
    private const string PrebakeCharsetPath = "Assets/MyFont/3500 symbols.txt";

    private const int SamplingPointSize = 60;   // 中文笔画密，不宜低于 48
    private const int AtlasPadding = 6;
    private const int AtlasWidth = 1024;
    private const int AtlasHeight = 1024;

    /// <summary>
    /// 要生成的字重。Demo 只需正文 + 强调两档；要用到别的字重就往这里加一行目录名。
    /// 目录里现有 8 档：35-Thin / 45-Light / 55-Regular / 65-Medium / 75-SemiBold / 85-Bold / 95-ExtraBold / 105-Heavy / 115-Black。
    /// 每多一档就多一份图集占用（3500 字约 18MB），别图省事全生成。
    /// </summary>
    private static readonly string[] Weights =
    {
        "AlibabaPuHuiTi-3-55-Regular",
        "AlibabaPuHuiTi-3-85-Bold",
    };

    /// <summary>登记为 fallback 的字重。只登记正文一档 —— 多个字重混进 fallback 会让同一段文字用上不同字重。</summary>
    private const string PrimaryWeight = "AlibabaPuHuiTi-3-55-Regular";

    private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    //==================== 入口 ====================

    [MenuItem("沧澜界/字体/构建中文字体资产", false, 100)]
    public static void BuildChineseFontAssets()
    {
        if (!AssetDatabase.IsValidFolder(SourceRoot))
        {
            Debug.LogError($"[字体] 找不到字体源目录：{SourceRoot}");
            return;
        }

        string charset = LoadCharset(PrebakeCharsetPath);
        if (charset == null)
            Debug.LogWarning($"[字体] 未读到预烘焙字符集（{PrebakeCharsetPath}），改为纯动态生成。");

        EnsureFolder(OutputDir);

        var built = new Dictionary<string, TMP_FontAsset>();

        try
        {
            for (int i = 0; i < Weights.Length; i++)
            {
                string weight = Weights[i];
                EditorUtility.DisplayProgressBar(
                    "构建中文字体", $"{weight}（{i + 1}/{Weights.Length}）", (float)i / Weights.Length);

                TMP_FontAsset asset = BuildOne(weight, charset);
                if (asset != null) built[weight] = asset;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (built.Count == 0)
        {
            Debug.LogError("[字体] 一个字重都没生成成功，检查 SourceRoot 与 ttf 是否存在。");
            return;
        }

        if (built.TryGetValue(PrimaryWeight, out TMP_FontAsset primary))
        {
            RegisterAsFallback(primary);
            SetAsDefaultFont(primary);
        }
        else
        {
            Debug.LogWarning($"[字体] 主字重 {PrimaryWeight} 未生成，跳过 fallback 与默认字体登记。");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[字体] 完成：生成 {built.Count} 个资产 → {OutputDir}。");

        // 重建的三条副作用必须在这里收口，不能留给「记得手动点一下」：
        //   1. 材质子资产换了 local fileID → prefab 里的 m_sharedMaterial 变坏引用；
        //   2. 新建资产的 fontWeightTable 是空的 → 粗体丢失；
        //   3. prefab 里的字体/材质引用需要按新资产校正。
        // ApplyChineseFont() 一次把三条做全（内部含 SaveAssets）。
        Debug.Log("[字体] 正在自动修复 prefab 引用（材质悬空 + 粗体字重）……");
        ChineseFontSwitcher.ApplyChineseFont();

        Debug.Log("[字体] 全部完成。到任意 TMP 文本框里打几个中文，确认渲染与粗体正常。");
    }

    //==================== 单个字重 ====================

    private static TMP_FontAsset BuildOne(string weight, string charset)
    {
        string ttfPath = $"{SourceRoot}/{weight}/{weight}.ttf";

        // Font 资产必须勾选 Include Font Data，否则 FontEngine.LoadFontFace 会失败、
        // CreateFontAsset 直接返回 null（TMP 源码里的原话："Make sure Include Font Data is enabled"）。
        // 默认是勾上的，这里防的是有人手改过导入设置。
        TrueTypeFontImporter importer = AssetImporter.GetAtPath(ttfPath) as TrueTypeFontImporter;
        if (importer != null && !importer.includeFontData)
        {
            importer.includeFontData = true;
            importer.SaveAndReimport();
            Debug.Log($"[字体] {weight}：原本未勾选 Include Font Data，已自动勾选并重新导入。");
        }

        Font source = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);

        if (source == null)
        {
            Debug.LogError($"[字体] 加载不到字体源：{ttfPath}（确认该目录下有 .ttf）。");
            return null;
        }

        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(
            source,
            SamplingPointSize,
            AtlasPadding,
            GlyphRenderMode.SDFAA,
            AtlasWidth,
            AtlasHeight,
            AtlasPopulationMode.Dynamic,
            true);

        if (asset == null)
        {
            Debug.LogError($"[字体] CreateFontAsset 返回空：{weight}。");
            return null;
        }

        asset.name = weight + " SDF";

        // 预烘焙：把常用字先塞进图集，运行时就基本不会再有生成开销。
        if (!string.IsNullOrEmpty(charset))
        {
            asset.TryAddCharacters(charset, out string missing);

            if (!string.IsNullOrWhiteSpace(missing))
                Debug.LogWarning($"[字体] {weight}：{missing.Length} 个字符该字体不含，已跳过（属正常，例如字库未收录的生僻字）。");
        }

        string outPath = $"{OutputDir}/{asset.name}.asset";

        // 重复构建时先删旧资产：不然 material / 图集这些子资产会在原文件里越堆越多。
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath) != null)
            AssetDatabase.DeleteAsset(outPath);

        AssetDatabase.CreateAsset(asset, outPath);
        PersistSubAssets(asset);

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
    }

    /// <summary>
    /// 把材质与图集纹理存成字体资产的**子资产**。
    /// CreateFontAsset 造出来的是内存对象，不显式挂到父资产上，重启编辑器就会丢引用。
    /// </summary>
    private static void PersistSubAssets(TMP_FontAsset asset)
    {
        if (asset.material != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(asset.material)))
        {
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
        }

        if (asset.atlasTextures == null) return;

        for (int i = 0; i < asset.atlasTextures.Length; i++)
        {
            Texture2D tex = asset.atlasTextures[i];
            if (tex == null) continue;
            if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(tex))) continue;

            tex.name = $"{asset.name} Atlas {i}";
            AssetDatabase.AddObjectToAsset(tex, asset);
        }
    }

    //==================== TMP Settings 登记 ====================

    private static void RegisterAsFallback(TMP_FontAsset font)
    {
        TMP_Settings settings = LoadSettings();

        if (settings == null)
        {
            Debug.LogWarning($"[字体] 请手动把 {font.name} 拖进 TMP Settings 的 Fallback Font Assets 列表。");
            return;
        }

        // TMP_Settings.fallbackFontAssets 的 get/set 都是 public（TMP_Settings.cs:260），直接改即可。
        // 别去戳私有字段 m_fallbackFontAssets —— 那会随 TMP 改名而失效，改完还不报错。
        List<TMP_FontAsset> list = TMP_Settings.fallbackFontAssets;

        if (list == null)
        {
            list = new List<TMP_FontAsset>();
            TMP_Settings.fallbackFontAssets = list;
        }

        if (list.Contains(font))
        {
            Debug.Log($"[字体] {font.name} 已在 fallback 列表内，未重复添加。");
            return;
        }

        list.Add(font);
        EditorUtility.SetDirty(settings);
        Debug.Log($"[字体] 已把 {font.name} 登记为 TMP fallback 字体（默认字体之外的兜底）。");
    }

    //==================== 默认字体 ====================

    /// <summary>
    /// 把主字重设为 TMP 的**默认字体** —— 新建文本框、以及 m_fontAsset 为空的文本都取它。
    /// 必须与构建同批执行：重构建会换 GUID，不刷新这个引用就会留下一个死引用。
    /// </summary>
    private static void SetAsDefaultFont(TMP_FontAsset font)
    {
        TMP_Settings settings = LoadSettings();
        if (settings == null) return;

        // TMP_Settings.defaultFontAsset 的 get/set 都是 public（TMP_Settings.cs:167-171）。
        // 不用 SerializedObject 去戳私有字段 m_defaultFontAsset —— 那会随 TMP 改名而静默失效。
        if (TMP_Settings.defaultFontAsset == font)
        {
            Debug.Log($"[字体] {font.name} 已是 TMP 默认字体，无需重复设置。");
            return;
        }

        TMP_Settings.defaultFontAsset = font;
        EditorUtility.SetDirty(settings);
        Debug.Log($"[字体] 已把 {font.name} 设为 TMP 默认字体（新建文本自动使用）。");
    }

    /// <summary>取 TMP Settings。先按固定路径加载，失败再退回 Resources.Load —— TMP 运行时就是这么取它的。</summary>
    private static TMP_Settings LoadSettings()
    {
        TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
        if (settings == null) settings = Resources.Load<TMP_Settings>("TMP Settings");

        if (settings == null)
            Debug.LogWarning($"[字体] 找不到 TMP Settings（{TmpSettingsPath}）。");

        return settings;
    }

    //==================== 工具 ====================

    /// <summary>读字符集并清洗：去掉空白/控制符、去重（重复字符会让烘焙白跑一遍）。</summary>
    private static string LoadCharset(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath)) return null;

        // assetPath 是工程内相对路径（"Assets/..."），而 File 要的是文件系统路径。
        // 编辑器的工作目录恰好是工程根，但别依赖这一点 —— 用 dataPath 显式换算。
        const string assetsPrefix = "Assets/";
        if (!assetPath.StartsWith(assetsPrefix)) return null;

        string fullPath = Path.Combine(Application.dataPath, assetPath.Substring(assetsPrefix.Length));
        if (!File.Exists(fullPath)) return null;

        string raw = File.ReadAllText(fullPath, Encoding.UTF8);
        var sb = new StringBuilder(raw.Length);
        var seen = new HashSet<char>();

        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (char.IsWhiteSpace(c) || char.IsControl(c)) continue;
            if (!seen.Add(c)) continue;
            sb.Append(c);
        }

        return sb.ToString();
    }

    /// <summary>递归创建目录（AssetDatabase 只能逐级建）。</summary>
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string[] parts = path.Split('/');
        string cur = parts[0];                       // "Assets"

        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
