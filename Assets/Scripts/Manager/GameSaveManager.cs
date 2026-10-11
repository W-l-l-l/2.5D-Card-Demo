using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// 存档里某一张卡：id + 是否出战。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class CardEntrySave
{
    public int id;
    public bool inBattle;
}

/// <summary>
/// 存档里某个角色的一条：他的一组卡（每张自带出战标志）。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class CharacterCardSave
{
    public int characterId;
    public List<CardEntrySave> cards = new List<CardEntrySave>();   // 重复 id 表示同名的多张
}

/// <summary>
/// 存档根数据。version 用于将来的格式迁移，不要删除。
/// </summary>
[Serializable]
public class CardSaveData
{
    public int version = GameSaveManager.Version;
    public List<CharacterCardSave> characters = new List<CharacterCardSave>();
}

/// <summary>
/// 存档 IO 层：只负责 CardSaveData 与磁盘 JSON 之间的读写。
///
/// 纪律：这里不引用 CardItemSO，也不碰任何游戏逻辑。
/// id 与 CardItemSO 的互相翻译交给 GameSession，
/// 这样以后换存储介质（PlayerPrefs / 加密 / 云存档）只需要改这一个文件。
///
/// 继承 Singleton 只为和其余 Manager 写法一致；本类没有实例状态，
/// 对外接口一律静态调用，例如 GameSaveManager.Save(data)。
/// </summary>
public class GameSaveManager : Singleton<GameSaveManager>
{
    public const int Version = 2;

    // 开发期固定到桌面；打包后自动留空，走 ProgramData / persistentDataPath。
#if UNITY_EDITOR
    private const string CustomRoot = @"C:\Users\LEGION\Desktop\GameData\2.5D Demo";
#else
    private const string CustomRoot = "";
#endif

    private const string FolderName = "2.5DCardDemo";   // 仅在回退路径里使用，保持 ASCII
    private const string FileName = "carddeck.json";    // 保持 ASCII

    private static string _dir;

    private static string Dir => _dir ??= ResolveDir();
    private static string SavePath => Path.Combine(Dir, FileName);
    private static string TempPath => SavePath + ".tmp";

    public static bool HasSave => File.Exists(SavePath);

    /// <summary>写盘。先写 .tmp 再替换，避免写一半崩溃把存档写坏。</summary>
    public static bool Save(CardSaveData data)
    {
        if (data == null)
        {
            Debug.LogError("[Save] data 为 null，已忽略");
            return false;
        }

        data.version = Version;
        string json = JsonUtility.ToJson(data, true);   // true = 缩进，方便人肉查看

        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(TempPath, json, new UTF8Encoding(false));

            if (File.Exists(SavePath))
            {
                // 原子替换；个别平台不支持时退回删除再移动
                try { File.Replace(TempPath, SavePath, null); }
                catch { File.Delete(SavePath); File.Move(TempPath, SavePath); }
            }
            else
            {
                File.Move(TempPath, SavePath);
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 写入失败: {e}");
            return false;
        }
    }

    /// <summary>读盘。无存档或存档损坏时返回 null，调用方自行走首次播种。</summary>
    public static CardSaveData Load()
    {
        if (!File.Exists(SavePath)) return null;

        try
        {
            string json = File.ReadAllText(SavePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json)) return null;

            CardSaveData data = JsonUtility.FromJson<CardSaveData>(json);
            if (data == null) return null;

            data.characters ??= new List<CharacterCardSave>();

            if (data.version > Version)
            {
                Debug.LogWarning($"[Save] 存档版本 {data.version} 高于程序 {Version}，已忽略");
                return null;
            }
            if (data.version < Version) Migrate(data);

            return data;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 读取失败（存档损坏，将从初始状态开始）: {e}");
            return null;
        }
    }

    public static void Delete()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 删除失败: {e}");
        }
    }

    /// <summary>
    /// 按 version 逐级升级旧存档。
    ///
    /// v1 -> v2：存档结构从 { all:List&lt;int&gt;, battle:List&lt;int&gt; } 改为
    ///           { cards:List&lt;CardEntrySave&gt; }（每张自带 inBattle）。
    ///           本阶段[不做自动迁移]：旧档视为无效，走首次播种。
    ///           如需迁移，在此把 v1 的 all+battle 转成 cards 即可。
    /// </summary>
    private static void Migrate(CardSaveData data)
    {
        if (data.version < 2)
        {
            Debug.LogWarning($"[Save] 检测到 v{data.version} 旧存档，当前程序为 v{Version}，" +
                             "旧格式不含逐张出战标志，已忽略并重新播种（如需保留请用备份迁移）");
            data.characters = new List<CharacterCardSave>();
        }

        data.version = Version;
        Debug.Log($"[Save] 存档已迁移到 v{Version}");
    }

    /// <summary>解析存档根目录：CustomRoot 优先，其次 ProgramData，最后 persistentDataPath。</summary>
    private static string ResolveDir()
    {
        // 0. 指定目录：整段就是目录本身，不再追加 FolderName
        if (!string.IsNullOrEmpty(CustomRoot))
        {
            try { return Ensure(CustomRoot); }
            catch (Exception e) { Debug.LogWarning($"[Save] CustomRoot 不可写，回退: {e.Message}"); }
        }

#if UNITY_STANDALONE_WIN
        // 1. C:\ProgramData\2.5DCardDemo，与 Windows 用户名无关，恒定 ASCII
        try
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            return Ensure(Path.Combine(root, FolderName));
        }
        catch (Exception e) { Debug.LogWarning($"[Save] ProgramData 不可写，回退: {e.Message}"); }
#endif

        // 2. 兜底：各平台通用的持久化目录
        return Ensure(Path.Combine(Application.persistentDataPath, FolderName));
    }

    private static string Ensure(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void LogPath() => Debug.Log($"[Save] 存档路径: {SavePath}");

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/存档/打开存档目录")]
    private static void OpenSaveDir() => UnityEditor.EditorUtility.RevealInFinder(Dir);

    [UnityEditor.MenuItem("Tools/存档/打印存档路径")]
    private static void PrintSavePath() => LogPath();

    [UnityEditor.MenuItem("Tools/存档/删除存档")]
    private static void DeleteSaveMenu()
    {
        Delete();
        Debug.Log($"[Save] 已删除: {SavePath}");
    }
#endif
}
