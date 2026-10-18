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
/// 存档里某个角色背包的一条：物品 Id + 数量。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class ItemEntrySave
{
    public int id;
    public int count;
}

/// <summary>
/// 存档里某个角色的一条：他的背包。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class CharacterItemSave
{
    public int characterId;
    public List<ItemEntrySave> items = new List<ItemEntrySave>();
}


/// <summary>
/// 存档里某个角色某一行的气：五行 + 上限 + 当前值。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class QiEntrySave
{
    public int elementType;
    public float maxValue;
    public float currentValue;
}

/// <summary>
/// 存档里某个角色的一条：他的五行气。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class CharacterQiSave
{
    public int characterId;
    public List<QiEntrySave> qi = new List<QiEntrySave>();
}

/// <summary>
/// 存档根数据。version 用于将来的格式迁移，不要删除。
/// </summary>
[Serializable]
public class CardSaveData
{
    public int version = GameSaveManager.Version;
    public List<CharacterCardSave> characters = new List<CharacterCardSave>();

    /// <summary>各角色的背包。字段名冻结，改名前先想清楚旧存档。</summary>
    public List<CharacterItemSave> itemBags = new List<CharacterItemSave>();

    /// <summary>各角色的五行气。字段名冻结，改名前先想清楚旧存档。</summary>
    public List<CharacterQiSave> qiStates = new List<CharacterQiSave>();
}

/// <summary>
/// 存档 IO 层：只负责 CardSaveData 与磁盘 JSON 之间的读写。
///
/// 两级存档：
///   会话档 carddeck.json        本局的工作档，LoadAll / SaveAll 读写的就是它；
///   长期档 carddeck.commit.json 只有 Setting 面板的保存按钮会写它。
/// 每局开始 BeginSession() 用长期档重建会话档（无条件覆盖）；不点 Setting 保存就退出，
/// 长期档保持不变，本局改动随之作废。
///
/// 纪律：这里不引用 CardItemSO / ItemSO，也不碰任何游戏逻辑；
///       SaveAll / LoadAll 只做编排，翻译交给各 Repository 与 LibrarySO。
/// 这样以后换存储介质（PlayerPrefs / 加密 / 云存档）只需要改这一个文件。
///
/// 继承 Singleton 只为和其余 Manager 写法一致；本类没有实例状态，
/// 对外接口一律静态调用，例如 GameSaveManager.SaveAll()。
/// </summary>
public class GameSaveManager : Singleton<GameSaveManager>
{
    public const int Version = 4;

    // 开发期固定到桌面；打包后自动留空，走 ProgramData / persistentDataPath。
#if UNITY_EDITOR
    private const string CustomRoot = @"C:\Users\LEGION\Desktop\GameData\2.5D Demo";
#else
    private const string CustomRoot = "";
#endif

    private const string FolderName = "2.5DCardDemo";   // 仅在回退路径里使用，保持 ASCII
    private const string FileName = "carddeck.json";    // 保持 ASCII，[会话档]

    // [长期档]：只有 Setting 面板的保存按钮会写它，Deck 面板保存与运行期都不碰
    private const string LongTermFileName = "carddeck.commit.json";   // 保持 ASCII

    private static string _dir;

    private static string Dir => _dir ??= ResolveDir();
    private static string SavePath => Path.Combine(Dir, FileName);
    private static string TempPath => SavePath + ".tmp";
    private static string LongTermPath => Path.Combine(Dir, LongTermFileName);
    private static string LongTermTempPath => LongTermPath + ".tmp";

    /// <summary>是否有[长期档]。会话档每局开始都会被重建，不能拿它判断"存过档"。</summary>
    public static bool HasSave => File.Exists(LongTermPath);

    /// <summary>写盘。先写 .tmp 再替换，避免写一半崩溃把存档写坏。</summary>
    private static bool Save(CardSaveData data)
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
    private static CardSaveData Load()
    {
        // 正常读会话档；会话档缺失（BeginSession 失败等）时退回长期档，
        // 否则已有存档会被当成"无档"而直接走首次播种
        string path = File.Exists(SavePath) ? SavePath
                    : File.Exists(LongTermPath) ? LongTermPath
                    : null;
        if (path == null) return null;

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json)) return null;

            CardSaveData data = JsonUtility.FromJson<CardSaveData>(json);
            if (data == null) return null;

            data.characters ??= new List<CharacterCardSave>();
            data.itemBags ??= new List<CharacterItemSave>();
            data.qiStates ??= new List<CharacterQiSave>();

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

    /// <summary>
    /// 全项目唯一的落盘入口。新增一种存储，就在下面各加一行 FillSave。
    /// </summary>
    public static bool SaveAll()
    {
        CardSaveData data = new CardSaveData();

        DeckRepository.FillSave(data);      // 卡组 -> data.characters
        BagRepository.FillSave(data);       // 背包 -> data.itemBags
        QiRepository.FillSave(data);        // 五行气 -> data.qiStates

        return Save(data);
    }

    /// <summary>
    /// 每局开始：用长期档重建会话档。必须在 LoadAll 之前调用（GameManager.Awake）。
    /// 先删再复制 —— 无条件覆盖，清掉上次崩溃/强杀留下的残留；
    /// 否则那些未保存的改动会在下次启动被 Load 读到而"幽灵复活"。
    /// 长期档不存在（首次玩）时只清残留，会话档不建，交给懒播种。
    /// </summary>
    public static bool BeginSession()
    {
        try
        {
            Directory.CreateDirectory(Dir);

            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(LongTermPath)) File.Copy(LongTermPath, SavePath);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 会话档重建失败，本局将从初始状态开始: {e}");
            return false;
        }
    }

    /// <summary>
    /// Setting 面板保存：把本局提交为长期档。全项目唯一写长期档的入口。
    /// 先 SaveAll() 刷一遍会话档 —— 背包改动只活在内存里，不先落会话档就会丢；
    /// 再把会话档原子转正为长期档。
    /// </summary>
    public static bool CommitToLongTerm()
    {
        if (!SaveAll()) return false;   // 内存 -> 会话档

        try
        {
            File.Copy(SavePath, LongTermTempPath, true);

            if (File.Exists(LongTermPath))
            {
                try { File.Replace(LongTermTempPath, LongTermPath, null); }
                catch { File.Delete(LongTermPath); File.Move(LongTermTempPath, LongTermPath); }
            }
            else
            {
                File.Move(LongTermTempPath, LongTermPath);
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 长期档写入失败: {e}");
            return false;
        }
    }

    /// <summary>
    /// 全项目唯一的读档入口。必须在各 Repository 绑好库之后调用（GameManager.Awake）。
    /// 各 ReadSave 必须能吃 null（= 无存档/存档损坏），自行清空并交给懒播种。
    /// </summary>
    public static void LoadAll()
    {
        CardSaveData data = Load();

        DeckRepository.ReadSave(data);
        BagRepository.ReadSave(data);
        QiRepository.ReadSave(data);
    }

    public static void Delete()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
            if (File.Exists(LongTermPath)) File.Delete(LongTermPath);
            if (File.Exists(LongTermTempPath)) File.Delete(LongTermTempPath);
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

        // v2 -> v3：新增物品背包。只补空列表，绝不动 characters。
        if (data.version < 3)
        {
            data.itemBags ??= new List<CharacterItemSave>();
        }

        // v3 -> v4：新增五行气。只补空列表，绝不动 characters / itemBags。
        if (data.version < 4)
        {
            data.qiStates ??= new List<CharacterQiSave>();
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

    public static void LogPath() =>
        Debug.Log($"[Save] 会话档: {SavePath}\n[Save] 长期档: {LongTermPath}");

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/存档/打开存档目录")]
    private static void OpenSaveDir() => UnityEditor.EditorUtility.RevealInFinder(Dir);

    [UnityEditor.MenuItem("Tools/存档/打印存档路径")]
    private static void PrintSavePath() => LogPath();

    [UnityEditor.MenuItem("Tools/存档/删除存档")]
    private static void DeleteSaveMenu()
    {
        Delete();
        Debug.Log($"[Save] 已删除会话档与长期档");
    }
#endif
}
