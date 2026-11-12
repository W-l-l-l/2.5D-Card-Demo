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
/// 存档里某个角色的基础属性。字段与 StatSeedSO 的种子行一致。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class CharacterStatSave
{
    public int characterId;
    public float maxHp;
    public float attack;
    public float defence;
    public float speed;
    public float critChance;
    public float critDamage;
    public float maxMana;
    public float manaRegen;
    public float damageBoost;
    public float damageResist;

    /// <summary>当前血量。0 表示旧存档没有这个字段, 读档时按满血处理。</summary>
    public float currentHealth;
}

/// <summary>
/// 存档里一个世界角色：位置 / 是否已击败 / 队伍成员。
/// JsonUtility 只序列化 public 字段，不要改成属性。
/// </summary>
[Serializable]
public class WorldCharacterSave
{
    public int id;                 // 0 = 玩家，>0 = 敌人（沿用 Enemy.id）
    public int kindId;             // 指向 WorldCharacterLibrarySO
    public Vector3 position;       // 世界坐标
    public bool defeated;          // 已击败的不生成
    public List<int> teamMembers = new List<int>();   // 战斗角色 characterId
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

    /// <summary>各角色的基础属性。字段名冻结，改名前先想清楚旧存档。</summary>
    public List<CharacterStatSave> statStates = new List<CharacterStatSave>();

    /// <summary>世界角色（位置/朝向/击败/队伍）。字段名冻结，改名前先想清楚旧存档。</summary>
    public List<WorldCharacterSave> worldCharacters = new List<WorldCharacterSave>();
}

/// <summary>
/// 存档 IO 层：只负责 CardSaveData 与磁盘 JSON 之间的读写。
///
/// 结构：临时档 + 十个正式槽。
///   临时档 Temp\carddeck.json          运行期的唯一工作档，SaveAll / LoadAll 读写它；
///   正式档 SaveN\carddeck.commit.json  只有玩家在保存界面确认后才写。
/// 新游戏清空临时档，读档 / 继续游戏把正式档复制进临时档；退出游戏删临时档，
/// 没保存过的进度随之作废，正式档不受影响。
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
    public const int Version = 6;

    /// <summary>正式存档槽数量，槽号 1..MaxSlots。</summary>
    public const int MaxSlots = 10;

    // 开发期固定到桌面；打包后自动留空，走 ProgramData / persistentDataPath。
#if UNITY_EDITOR
    private const string CustomRoot = @"C:\Users\LEGION\Desktop\GameData\2.5D Demo";
#else
    private const string CustomRoot = "";
#endif

    private const string FolderName = "2.5DCardDemo";               // 仅在回退路径里使用，保持 ASCII
    private const string FileName = "carddeck.json";                // 临时档文件名，保持 ASCII
    private const string SlotFileName = "carddeck.commit.json";     // 正式档文件名，保持 ASCII
    private const string TempFolder = "Temp";                       // 临时档目录名
    private const string SlotPrefix = "Save";                       // 槽目录前缀，拼出 Save1..Save10
    private const string LastSlotKey = "LastSavedSlot";             // 最近一次保存的槽号
    private const string SnapshotFileName = "secret_entry.json";    // 秘境入门快照，保持 ASCII

    private static string _dir;

    private static string Dir => _dir ??= ResolveDir();

    private static string TempDir => Ensure(Path.Combine(Dir, TempFolder));
    private static string SavePath => Path.Combine(TempDir, FileName);
    private static string TempPath => SavePath + ".tmp";
    private static string SnapshotPath => Path.Combine(TempDir, SnapshotFileName);

    /// <summary>最近一次保存的槽号，0 表示从未保存过。</summary>
    public static int LastSavedSlot
    {
        get
        {
            int v = PlayerPrefs.GetInt(LastSlotKey, 0);
            return (v >= 1 && v <= MaxSlots) ? v : 0;
        }
        private set
        {
            PlayerPrefs.SetInt(LastSlotKey, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>该槽是否有正式档。</summary>
    public static bool HasSlotSave(int slot) =>
        slot >= 1 && slot <= MaxSlots && File.Exists(SlotPath(slot));

    /// <summary>最近保存的槽是否有档，用于「继续游戏」是否可用。</summary>
    public static bool HasSave => LastSavedSlot > 0 && HasSlotSave(LastSavedSlot);

    /// <summary>槽目录，不建目录。</summary>
    private static string SlotDirRaw(int slot) => Path.Combine(Dir, SlotPrefix + slot);

    /// <summary>正式档路径。</summary>
    public static string SlotPath(int slot) => Path.Combine(SlotDirRaw(slot), SlotFileName);

    /// <summary>有档的槽号，升序；读档界面与继续游戏用。</summary>
    public static int[] ListUsedSlots()
    {
        List<int> list = new List<int>();
        for (int i = 1; i <= MaxSlots; i++)
            if (HasSlotSave(i)) list.Add(i);
        return list.ToArray();
    }

    /// <summary>正式档的写入时间，无档返回 null。</summary>
    public static DateTime? GetSlotTime(int slot)
    {
        if (!HasSlotSave(slot)) return null;
        try { return File.GetLastWriteTime(SlotPath(slot)); }
        catch { return null; }
    }

    /// <summary>写临时档。先写 .tmp 再替换，避免写一半崩溃把存档写坏。</summary>
    private static bool SaveSession(CardSaveData data)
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
            Directory.CreateDirectory(TempDir);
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
            Debug.LogError($"[Save] 临时档写入失败: {e}");
            return false;
        }
    }

    /// <summary>
    /// 只读临时档；不存在就返回 null，交给懒播种。
    /// 不再回退正式档 —— 新游戏刚清掉临时档，回退会把旧进度又读回来。
    /// </summary>
    private static CardSaveData LoadSession(string path = null)
    {
        if (path == null) path = SavePath;
        if (!File.Exists(path)) return null;

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json)) return null;

            CardSaveData data = JsonUtility.FromJson<CardSaveData>(json);
            if (data == null) return null;

            data.characters ??= new List<CharacterCardSave>();
            data.itemBags ??= new List<CharacterItemSave>();
            data.qiStates ??= new List<CharacterQiSave>();
            data.statStates ??= new List<CharacterStatSave>();
            data.worldCharacters ??= new List<WorldCharacterSave>();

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
    /// 内存 -> 临时档。全项目唯一的运行期落盘入口。
    /// 新增一种存储，就在下面各加一行 FillSave。
    /// </summary>
    public static bool SaveAll() => SaveSession(Collect());

    /// <summary>把全部 Repository 装进一份存档对象，不落盘。</summary>
    private static CardSaveData Collect()
    {
        CardSaveData data = new CardSaveData();

        DeckRepository.FillSave(data);      // 卡组 -> data.characters
        BagRepository.FillSave(data);       // 背包 -> data.itemBags
        QiRepository.FillSave(data);        // 五行气 -> data.qiStates
        StatRepository.FillSave(data);      // 基础属性 -> data.statStates
        WorldCharacterRepository.FillSave(data);   // 世界角色 -> data.worldCharacters

        return data;
    }

    /// <summary>把一份存档对象分发回各 Repository；各 ReadSave 自行清空。</summary>
    private static void Apply(CardSaveData data)
    {
        DeckRepository.ReadSave(data);
        BagRepository.ReadSave(data);
        QiRepository.ReadSave(data);
        StatRepository.ReadSave(data);
        WorldCharacterRepository.ReadSave(data);
    }

    /// <summary>
    /// 整局开始：有最近保存的槽就沿用它，否则从空档开始。
    /// 必须在 LoadAll 之前调用（GameManager.Awake / 进入游戏前）。
    /// </summary>
    public static bool BeginSession()
    {
        int slot = LastSavedSlot;
        if (slot > 0 && HasSlotSave(slot)) return BeginSessionFrom(slot);
        return BeginNewSession();
    }

    /// <summary>新游戏：删掉临时档，进游戏后由各 Repository 懒播种。</summary>
    public static bool BeginNewSession()
    {
        try
        {
            DeleteSessionFiles();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 临时档清理失败: {e}");
            return false;
        }
    }

    /// <summary>
    /// 读档：把正式档复制成临时档。先删再复制，清掉上次崩溃留下的残留。
    /// </summary>
    public static bool BeginSessionFrom(int slot)
    {
        if (!HasSlotSave(slot))
        {
            Debug.LogWarning($"[Save] Save{slot} 没有存档，读档已忽略");
            return false;
        }

        try
        {
            Directory.CreateDirectory(TempDir);
            DeleteSessionFiles();
            File.Copy(SlotPath(slot), SavePath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 读档失败，本局将从初始状态开始: {e}");
            return false;
        }
    }

    /// <summary>
    /// 保存到正式槽：先刷一遍临时档，再原子转正，最后记住槽号。
    /// 全项目唯一写正式档的入口。
    /// </summary>
    public static bool CommitToSlot(int slot)
    {
        if (slot < 1 || slot > MaxSlots)
        {
            Debug.LogError($"[Save] 槽号 {slot} 越界（1..{MaxSlots}），保存已忽略");
            return false;
        }
        if (!SaveAll()) return false;   // 内存 -> 临时档

        string target = SlotPath(slot);
        string temp = target + ".tmp";

        try
        {
            Directory.CreateDirectory(SlotDirRaw(slot));
            File.Copy(SavePath, temp, true);

            if (File.Exists(target))
            {
                try { File.Replace(temp, target, null); }
                catch { File.Delete(target); File.Move(temp, target); }
            }
            else
            {
                File.Move(temp, target);
            }

            LastSavedSlot = slot;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] Save{slot} 写入失败: {e}");
            return false;
        }
    }

    /// <summary>兼容旧调用：存回最近保存的槽，没有就存 Save1。</summary>
    public static bool CommitToLongTerm()
    {
        int slot = LastSavedSlot;
        if (slot <= 0) slot = 1;
        return CommitToSlot(slot);
    }

    /// <summary>删临时档，退出游戏时调用。</summary>
    public static void DeleteTemp()
    {
        try { DeleteSessionFiles(); }
        catch (Exception e) { Debug.LogError($"[Save] 临时档删除失败: {e}"); }
    }

    /// <summary>
    /// 全项目唯一的读档入口。必须在各 Repository 绑好库之后调用。
    /// 各 ReadSave 必须能吃 null（= 无存档/存档损坏），自行清空并交给懒播种。
    /// </summary>
    public static void LoadAll()
    {
        Apply(LoadSession());
    }

    // ------------------------------------------------------------------
    // 秘境入门快照：进门拍一份，失败回滚，通关删除
    // ------------------------------------------------------------------

    /// <summary>是否存在秘境入门快照。</summary>
    public static bool HasSecretSnapshot() => File.Exists(SnapshotPath);

    /// <summary>拍秘境入门快照（落盘，扛崩溃）。</summary>
    public static bool SaveSecretSnapshot()
    {
        CardSaveData data = Collect();
        data.version = Version;

        try
        {
            Directory.CreateDirectory(TempDir);
            File.WriteAllText(SnapshotPath, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 秘境快照写入失败: {e}");
            return false;
        }
    }

    /// <summary>用秘境快照覆盖内存里的全部 Repository；快照缺失返回 false。</summary>
    public static bool RestoreSecretSnapshot()
    {
        CardSaveData data = LoadSession(SnapshotPath);

        if (data == null)
        {
            Debug.LogWarning("[Save] 秘境快照缺失或损坏，回滚已跳过");
            return false;
        }

        Apply(data);
        return true;
    }

    /// <summary>删除秘境快照；通关后调用。</summary>
    public static void DeleteSecretSnapshot()
    {
        try
        {
            if (File.Exists(SnapshotPath)) File.Delete(SnapshotPath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 秘境快照删除失败: {e}");
        }
    }

    /// <summary>删掉指定槽；它正好是最近保存槽时把记录清 0。</summary>
    public static void DeleteSlot(int slot)
    {
        try
        {
            if (HasSlotSave(slot)) File.Delete(SlotPath(slot));
            if (LastSavedSlot == slot) LastSavedSlot = 0;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] Save{slot} 删除失败: {e}");
        }
    }

    /// <summary>删临时档与全部正式档。</summary>
    public static void Delete()
    {
        for (int i = 1; i <= MaxSlots; i++) DeleteSlot(i);
        DeleteTemp();
        LastSavedSlot = 0;
    }

    private static void DeleteSessionFiles()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
        if (File.Exists(TempPath)) File.Delete(TempPath);
        if (File.Exists(SnapshotPath)) File.Delete(SnapshotPath);   // 新游戏不继承上一局的快照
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

        // v4 -> v5：新增角色基础属性。只补空列表，绝不动其余字段。
        if (data.version < 5)
        {
            data.statStates ??= new List<CharacterStatSave>();
        }

        // v5 -> v6：新增世界角色。只补空列表，绝不动其余字段。
        if (data.version < 6)
        {
            data.worldCharacters ??= new List<WorldCharacterSave>();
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
            try { return MigrateLegacy(Ensure(CustomRoot)); }
            catch (Exception e) { Debug.LogWarning($"[Save] CustomRoot 不可写，回退: {e.Message}"); }
        }

#if UNITY_STANDALONE_WIN
        // 1. C:\ProgramData\2.5DCardDemo，与 Windows 用户名无关，恒定 ASCII
        try
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            return MigrateLegacy(Ensure(Path.Combine(root, FolderName)));
        }
        catch (Exception e) { Debug.LogWarning($"[Save] ProgramData 不可写，回退: {e.Message}"); }
#endif

        // 2. 兜底：各平台通用的持久化目录
        return MigrateLegacy(Ensure(Path.Combine(Application.persistentDataPath, FolderName)));
    }

    /// <summary>
    /// 单档时代留在根目录的 carddeck.commit.json 搬进 Save1，并记为最近保存槽。
    /// 已有 Save1 时不覆盖，避免把新存档冲掉。
    /// </summary>
    private static string MigrateLegacy(string dir)
    {
        try
        {
            string legacyCommit = Path.Combine(dir, SlotFileName);
            string legacySession = Path.Combine(dir, FileName);
            string slot1Dir = Path.Combine(dir, SlotPrefix + "1");

            if (File.Exists(legacyCommit) && !Directory.Exists(slot1Dir))
            {
                Directory.CreateDirectory(slot1Dir);
                File.Copy(legacyCommit, Path.Combine(slot1Dir, SlotFileName));
                File.Delete(legacyCommit);
                if (File.Exists(legacySession)) File.Delete(legacySession);

                PlayerPrefs.SetInt(LastSlotKey, 1);
                PlayerPrefs.Save();
                Debug.Log("[Save] 旧单档已迁移到 Save1");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] 旧存档迁移失败: {e}");
        }
        return dir;
    }

    private static string Ensure(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void LogPath() =>
        Debug.Log($"[Save] 根目录: {Dir}\n[Save] 临时档: {SavePath}\n[Save] 最近槽: Save{LastSavedSlot}");

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/存档/打开存档目录")]
    private static void OpenSaveDir() => UnityEditor.EditorUtility.RevealInFinder(Dir);

    [UnityEditor.MenuItem("Tools/存档/打印存档路径")]
    private static void PrintSavePath() => LogPath();

    [UnityEditor.MenuItem("Tools/存档/删除全部存档")]
    private static void DeleteSaveMenu()
    {
        Delete();
        Debug.Log("[Save] 已删除临时档与全部正式档");
    }
#endif
}
