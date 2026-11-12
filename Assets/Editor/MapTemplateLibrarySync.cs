using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>节点模板增删改后自动重建模板库, 保证运行时读取到最新列表.</summary>
public class MapTemplateLibrarySync : AssetPostprocessor
{
    private const string TemplateDir = "Assets/Map/Data/NodeTemplate";
    private const string LibraryPath = "Assets/Map/Data/MapNodeTemplateLibrary.asset";

    private static bool pending;

    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
                                               string[] movedAssets, string[] movedFromAssetPaths)
    {
        if (!Touches(importedAssets) && !Touches(deletedAssets) && !Touches(movedAssets)) return;

        // 延迟一帧: 导入回调里直接改资产会触发二次导入
        if (pending) return;
        pending = true;
        EditorApplication.delayCall += Flush;
    }

    private static void Flush()
    {
        pending = false;
        Rebuild();
    }

    private static bool Touches(string[] paths)
    {
        if (paths == null) return false;

        for (int i = 0; i < paths.Length; i++)
        {
            string p = paths[i];
            if (string.IsNullOrEmpty(p)) continue;
            if (p.StartsWith(TemplateDir, StringComparison.Ordinal)) return true;
        }

        return false;
    }

    /// <summary>全量重建模板库; 列表没变时不动资产, 避免触发新的导入.</summary>
    [MenuItem("Tools/沧澜界/同步模板库")]
    public static void Rebuild()
    {
        MapNodeTemplateLibrarySO library = AssetDatabase.LoadAssetAtPath<MapNodeTemplateLibrarySO>(LibraryPath);

        if (library == null)
        {
            Debug.LogWarning("[模板库] 未找到 " + LibraryPath + ", 请先创建模板库资产");
            return;
        }

        List<MapNodeTemplateSO> found = new List<MapNodeTemplateSO>();

        if (AssetDatabase.IsValidFolder(TemplateDir))
        {
            string[] guids = AssetDatabase.FindAssets("t:MapNodeTemplateSO", new[] { TemplateDir });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                MapNodeTemplateSO asset = AssetDatabase.LoadAssetAtPath<MapNodeTemplateSO>(path);
                if (asset != null) found.Add(asset);
            }
        }

        // 顺序即抽取顺序: 类型 → 变体名 → 资产路径, 第三项保证同名时也稳定
        found.Sort(Compare);

        if (Same(library.templates, found))
        {
            Debug.Log("[模板库] 已是最新, " + found.Count + " 份模板");
            return;
        }

        Undo.RecordObject(library, "同步模板库");
        library.templates.Clear();
        library.templates.AddRange(found);
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();

        Debug.Log("[模板库] 已同步 " + found.Count + " 份模板");
    }

    private static int Compare(MapNodeTemplateSO a, MapNodeTemplateSO b)
    {
        if (a.nodeType != b.nodeType) return a.nodeType.CompareTo(b.nodeType);

        int byName = string.Compare(a.variantName, b.variantName, StringComparison.Ordinal);
        if (byName != 0) return byName;

        return string.Compare(AssetDatabase.GetAssetPath(a), AssetDatabase.GetAssetPath(b),
                              StringComparison.Ordinal);
    }

    private static bool Same(List<MapNodeTemplateSO> a, List<MapNodeTemplateSO> b)
    {
        if (a == null || b == null) return false;
        if (a.Count != b.Count) return false;

        for (int i = 0; i < a.Count; i++)
            if (a[i] != b[i]) return false;

        return true;
    }
}
