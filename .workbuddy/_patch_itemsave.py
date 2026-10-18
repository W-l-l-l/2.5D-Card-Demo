# -*- coding: utf-8 -*-
"""Item persistence: ItemLibrarySO + ItemSeedSO + BagRepository + unified SaveAll/LoadAll.

Covers: 5 new file pairs (cs + meta + asset) and 6 modified files.
Reentrant: every edit is skipped when its target text is already present.
Verifies: encoding round-trip, no U+FFFD, EOL purity, brace balance.
"""
import os
import shutil
import sys
import uuid

ROOT = r"D:\UNproject\2.5D Card Demo"
BAK = r"D:\UNproject\_wb_backup_20261014\fix_itemsave"

P_GAMESAVE = r"Assets\Scripts\Manager\GameSaveManager.cs"
P_DECKREPO = r"Assets\Scripts\Deck\DeckRepository.cs"
P_CHARBAG = r"Assets\Scripts\Battle\Character_Battle\Character_Bag.cs"
P_CHARBAT = r"Assets\Scripts\Battle\Character_Battle\Character_Battle.cs"
P_GAMEMGR = r"Assets\Scripts\Manager\GameManager.cs"
P_PANELDECK = r"Assets\Scripts\World\UI\UI_Panel_Deck.cs"

N_ITEMLIB = r"Assets\Scripts\Inventory\ItemLibrarySO.cs"
N_ITEMSEED = r"Assets\Scripts\Inventory\ItemSeedSO.cs"
N_BAGREPO = r"Assets\Scripts\Inventory\BagRepository.cs"
N_ITEMLIB_ASSET = r"Assets\Data\ItemLibrary.asset"
N_ITEMSEED_ASSET = r"Assets\Data\ItemSeed.asset"

# ------------------------------------------------------------------ helpers


def probe(raw):
    if raw.startswith(b"\xef\xbb\xbf"):
        return "utf-8-sig"
    for enc in ("utf-8", "gb18030"):
        try:
            raw.decode(enc)
            return enc
        except UnicodeDecodeError:
            continue
    raise RuntimeError("cannot decode")


def read_any(p):
    raw = open(p, "rb").read()
    enc = probe(raw)
    bom = raw.startswith(b"\xef\xbb\xbf")
    # utf-8-sig decoding ALREADY strips the BOM -- stripping again eats the first
    # real character (this bug turned "using UnityEngine;" into "sing UnityEngine;").
    text = raw.decode(enc)
    crlf = text.count("\r\n")
    stripped = text.replace("\r\n", "")
    bare_lf = stripped.count("\n")
    bare_cr = stripped.count("\r")
    if crlf and (bare_lf or bare_cr):
        raise RuntimeError("mixed EOL in " + p)
    if bare_cr:
        raise RuntimeError("lone CR in " + p)
    eol = "\r\n" if crlf else "\n"
    return raw, enc, bom, eol, text.replace(eol, "\n")


def write_text(p, text, enc, bom, eol):
    data = text.replace("\n", eol).encode("utf-8" if enc == "utf-8-sig" else enc)
    if bom:
        data = b"\xef\xbb\xbf" + data
    with open(p, "wb") as f:
        f.write(data)


def new_guid(used):
    while True:
        g = uuid.uuid4().hex
        if g not in used:
            used.add(g)
            return g


def brace_ok(text):
    code = "\n".join(l.split("//")[0] for l in text.splitlines())
    return code.count("{"), code.count("}")


def backup(p):
    os.makedirs(BAK, exist_ok=True)
    dst = os.path.join(BAK, os.path.basename(p))
    if not os.path.exists(dst):
        shutil.copy2(p, dst)


RESULTS = []


def edit(rel, label, old, new):
    p = os.path.join(ROOT, rel)
    raw, enc, bom, eol, text = read_any(p)
    if new in text:
        RESULTS.append(("skip", rel, label))
        return
    n = text.count(old)
    if n != 1:
        RESULTS.append(("FAIL", rel, "%s anchor count=%d" % (label, n)))
        raise SystemExit(2)
    backup(p)
    text = text.replace(old, new, 1)
    write_text(p, text, enc, bom, eol)
    chk = open(p, "rb").read()
    if chk.startswith(b"\xef\xbb\xbf") != bom:
        RESULTS.append(("FAIL", rel, label + " BOM drift"))
        raise SystemExit(2)
    if probe(chk) != enc:
        RESULTS.append(("FAIL", rel, label + " encoding drift"))
        raise SystemExit(2)
    RESULTS.append(("ok", rel, label))


# ------------------------------------------------------------------ new files

ITEMLIB_CS = '''using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局物品池：ItemSO 的 Id 与实例之间的唯一索引。
///
/// 一条纪律：所有"Id -> SO"的翻译都必须走这里，
/// 其余模块不得散落引用 ItemSO，否则存档读写会各写各的。
///
/// 运行时懒建字典，首次访问时建立；编辑器里改 items 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "ItemLibrary_", menuName = "沧澜界/物品池", order = 4)]
public class ItemLibrarySO : ScriptableObject
{
    [Tooltip("全项目所有物品 SO。Id 必须唯一，重复以第一条为准。")]
    public List<ItemSO> items = new List<ItemSO>();

    private Dictionary<int, ItemSO> _map;

    /// <summary>建索引。Id 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, ItemSO>();
        if (items == null) return;

        for (int i = 0; i < items.Count; i++)
        {
            ItemSO so = items[i];
            if (so == null)
            {
                Debug.LogWarning($"[ItemLibrary] items[{i}] 为空，已跳过");
                continue;
            }
            if (_map.ContainsKey(so.Id))
            {
                Debug.LogWarning($"[ItemLibrary] Id={so.Id} 重复（{so.itemName}），已跳过");
                continue;
            }
            _map.Add(so.Id, so);
        }
    }

    /// <summary>按 Id 取物品。不存在返回 null。</summary>
    public ItemSO Get(int id)
    {
        TryGet(id, out ItemSO so);
        return so;
    }

    /// <summary>按 Id 取物品。存档读取专用：失败不抛异常，由调用方跳过。</summary>
    public bool TryGet(int id, out ItemSO so)
    {
        so = null;
        if (_map == null) BuildIndex();
        if (_map == null) return false;
        return _map.TryGetValue(id, out so);
    }

    /// <summary>清掉运行时索引（编辑器热重载或手动改 items 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
'''

ITEMSEED_CS = '''using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 首次播种用的物品种子表：characterId -> 一组 (物品 Id, 数量)。
///
/// 这是【独立资产】，不挂在任何 prefab / 场景上。
/// 因此 Unity 保存 prefab 时不会碰它 —— 而把种子塞在 Character_Bag.items 里
/// 曾因序列化不同步被静默吞成空列表（10-11 事故，见 DeckSeedSO 同款注释）。
///
/// 与 ItemLibrarySO 同一套路：懒建字典，编辑器改 rows 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "ItemSeed_", menuName = "沧澜界/物品种子", order = 5)]
public class ItemSeedSO : ScriptableObject
{
    /// <summary>一个角色的一行种子。字段与 GameSaveManager.ItemEntrySave 一致。</summary>
    [System.Serializable]
    public class Row
    {
        [Tooltip("角色身份键，必须与 Character_Battle.characterId 一致")]
        public int characterId;

        [Tooltip("该角色的全部物品。重复 id 表示同一种物品的叠加。")]
        public List<ItemEntrySave> items = new List<ItemEntrySave>();
    }

    [Tooltip("所有角色的种子行。characterId 重复时保留第一条并告警。")]
    public List<Row> rows = new List<Row>();

    private Dictionary<int, List<ItemEntrySave>> _map;

    /// <summary>按 characterId 取种子物品表。没有则返回 null。</summary>
    public List<ItemEntrySave> Get(int characterId)
    {
        if (_map == null) BuildIndex();
        if (_map == null) return null;
        return _map.TryGetValue(characterId, out List<ItemEntrySave> list) ? list : null;
    }

    /// <summary>建索引。characterId 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, List<ItemEntrySave>>();
        if (rows == null) return;

        for (int i = 0; i < rows.Count; i++)
        {
            Row r = rows[i];
            if (r == null)
            {
                Debug.LogWarning($"[ItemSeed] rows[{i}] 为空，已跳过");
                continue;
            }
            if (r.characterId == 0)
            {
                Debug.LogWarning($"[ItemSeed] rows[{i}] 的 characterId 为 0（未填），已跳过");
                continue;
            }
            if (_map.ContainsKey(r.characterId))
            {
                Debug.LogWarning($"[ItemSeed] characterId={r.characterId} 重复，保留第一条，已跳过 rows[{i}]");
                continue;
            }
            _map.Add(r.characterId, r.items ?? new List<ItemEntrySave>());
        }
    }

    /// <summary>清掉运行时索引（编辑器改 rows 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
'''

BAGREPO_CS = '''using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 运行时唯一真相：characterId -> 该角色的背包（List<ItemRuntime>）。
///
/// 纪律：
///  - 外部只读 Get(id)，改数据一律走 Character_Bag 上的方法；
///  - 本类不引用任何显示层；
///  - 翻译 Id<->SO 唯一经由 ItemLibrarySO，本类只做编排。
///
/// 生命周期：Initialize(lib, seed) 由 GameManager 启动时调用；
///           读档统一由 GameSaveManager.LoadAll 触发（内部调 ReadSave）。
/// 播种是懒的：某个 characterId 第一次被访问且库里没有时才用种子表建。
/// </summary>
public static class BagRepository
{
    private static ItemLibrarySO _library;
    private static ItemSeedSO _seed;
    private static readonly Dictionary<int, List<ItemRuntime>> _map = new Dictionary<int, List<ItemRuntime>>();

    /// <summary>物品池就绪标志。未 Initialize 前任何操作都是安全空转。</summary>
    public static bool IsReady => _library != null;

    /// <summary>启动时调用：绑物品池 + 绑种子表。读档由 GameSaveManager.LoadAll 负责。</summary>
    public static void Initialize(ItemLibrarySO library, ItemSeedSO seed = null)
    {
        _library = library;
        _seed = seed;
        if (_library == null)
            Debug.LogError("[BagRepository] ItemLibrarySO 为 null，物品数据将不可用");
        if (_seed == null)
            Debug.LogWarning("[BagRepository] ItemSeedSO 为 null，首次播种将没有种子（新角色会是空背包）");
    }

    /// <summary>取某角色的背包，没有则返回 null（用 GetOrCreate 才会播种）。</summary>
    public static List<ItemRuntime> Get(int characterId)
    {
        return _map.TryGetValue(characterId, out List<ItemRuntime> bag) ? bag : null;
    }

    /// <summary>
    /// 取某角色的背包；不存在时用[种子物品表]播种一个。
    /// 读档优先：只要存档里已有该 id，种子永远不参与。
    /// 返回的是 Repository 持有的那个 List 实例，调用方直接改它即可。
    /// </summary>
    public static List<ItemRuntime> GetOrCreate(int characterId)
    {
        if (_map.TryGetValue(characterId, out List<ItemRuntime> exist)) return exist;

        List<ItemRuntime> bag = new List<ItemRuntime>();

        List<ItemEntrySave> useSeed = _seed != null ? _seed.Get(characterId) : null;
        if (useSeed != null)
        {
            if (_library == null)
            {
                Debug.LogError($"[BagRepository] 角色 {characterId} 播种时物品池为 null，无法翻译 Id");
            }
            else
            {
                for (int i = 0; i < useSeed.Count; i++)
                {
                    ItemEntrySave row = useSeed[i];
                    if (row == null) continue;
                    if (!_library.TryGet(row.id, out ItemSO so))
                    {
                        Debug.LogError($"[BagRepository] 角色 {characterId} 的种子含未知物品 id={row.id}，已跳过");
                        continue;
                    }
                    AddTo(bag, so, row.count);
                }
            }
        }

        _map[characterId] = bag;
        return bag;
    }

    /// <summary>清空所有运行时数据（重新开局用）。</summary>
    public static void Reset() => _map.Clear();

    // ------------------------------------------------------------------
    // 与存档互转（只由 GameSaveManager.SaveAll / LoadAll 调用）
    // ------------------------------------------------------------------
    /// <summary>把内存所有背包填进存档文档（SO -> (Id, count)）。空背包也写，保持角色行完整。</summary>
    public static void FillSave(CardSaveData save)
    {
        if (save == null) return;
        save.itemBags.Clear();

        foreach (KeyValuePair<int, List<ItemRuntime>> kv in _map)
        {
            CharacterItemSave row = new CharacterItemSave { characterId = kv.Key };
            List<ItemRuntime> bag = kv.Value;

            for (int i = 0; i < bag.Count; i++)
            {
                ItemRuntime it = bag[i];
                if (it == null || it.itemSO == null || it.Count <= 0) continue;
                row.items.Add(new ItemEntrySave { id = it.itemSO.Id, count = it.Count });
            }

            save.itemBags.Add(row);
        }
    }

    /// <summary>
    /// 从存档文档翻译成运行时数据（(Id, count) -> ItemRuntime）。
    /// save 为 null（无存档/存档损坏）时只清空，交给懒播种。
    /// </summary>
    public static void ReadSave(CardSaveData save)
    {
        _map.Clear();

        if (save == null || save.itemBags == null) return;

        for (int i = 0; i < save.itemBags.Count; i++)
        {
            CharacterItemSave row = save.itemBags[i];
            if (row == null) continue;

            List<ItemRuntime> bag = new List<ItemRuntime>();

            if (_library == null)
            {
                Debug.LogWarning("[BagRepository] 读档时物品池为 null，跳过 Id 翻译");
                _map[row.characterId] = bag;
                continue;
            }

            if (row.items != null)
            {
                for (int k = 0; k < row.items.Count; k++)
                {
                    ItemEntrySave e = row.items[k];
                    if (e == null || e.count <= 0) continue;

                    if (!_library.TryGet(e.id, out ItemSO so))
                    {
                        Debug.LogWarning($"[BagRepository] 物品 id={e.id} 在物品池中不存在，已跳过（可能物品池改过）");
                        continue;
                    }

                    AddTo(bag, so, e.count);
                }
            }

            _map[row.characterId] = bag;
        }
    }

    /// <summary>同物品叠加、不同物品追加 —— 与 Character_Bag.AddItems 同语义。</summary>
    private static void AddTo(List<ItemRuntime> bag, ItemSO so, int count)
    {
        if (so == null || count <= 0) return;

        for (int i = 0; i < bag.Count; i++)
        {
            if (bag[i].itemSO == so)
            {
                bag[i].Count += count;
                return;
            }
        }
        bag.Add(new ItemRuntime(so, count));
    }

    /// <summary>编辑器调试：打印当前所有角色的物品种数。</summary>
    public static void LogState()
    {
        foreach (KeyValuePair<int, List<ItemRuntime>> kv in _map)
            Debug.Log($"[BagRepository] 角色 {kv.Key}: {kv.Value.Count} 种物品");
    }
}
'''

META_CS = """fileFormatVersion: 2
guid: %s
MonoImporter:
  externalObjects: {}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {instanceID: 0}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

META_ASSET = """fileFormatVersion: 2
guid: %s
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 11400000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

ASSET_HEAD = """%%YAML 1.1
%%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: %s, type: 3}
  m_Name: %s
  m_EditorClassIdentifier: Assembly-CSharp::%s
"""

# the five remaining ItemSO assets
ITEM_GUIDS = [
    ("1", "89d761bdfd944ef997155badd273ac51"),   # 白芷
    ("2", "9da0587d9da64b2d8f4bffd4ba466562"),   # 绿萼
    ("3", "ce79f467015f400f8fb2804f00c243c8"),   # 寒藻
    ("4", "c6a42b1302bc4b08a1d81ed7788e7bde"),   # 赤叶
    ("5", "23073c08792c491fa0d74f97ff9a1e03"),   # 黄精
]

SEED_ROWS = [
    (1, [(1, 3), (2, 2), (3, 5), (4, 1), (5, 1)]),
    (2, [(1, 1), (3, 2)]),
    (3, [(4, 4)]),
    (4, [(5, 2)]),
]


def ensure_meta(rel, guid, tmpl):
    p = os.path.join(ROOT, rel)
    if os.path.exists(p):
        return
    with open(p, "wb") as f:
        f.write((tmpl % guid).encode("utf-8"))


def ensure_file(rel, content, enc="utf-8", eol="\r\n"):
    p = os.path.join(ROOT, rel)
    if os.path.exists(p):
        RESULTS.append(("skip", rel, "exists"))
        return
    with open(p, "wb") as f:
        f.write(content.replace("\n", eol).encode("utf-8" if enc == "utf-8-sig" else enc))


# ------------------------------------------------------------------ main

def main():
    used = set()

    # ---- 1. new script metas first, then the scripts themselves ----
    g_lib = new_guid(used)
    g_seed = new_guid(used)
    g_repo = new_guid(used)
    g_libasset = new_guid(used)
    g_seedasset = new_guid(used)

    ensure_meta(N_ITEMLIB + ".meta", g_lib, META_CS)
    ensure_meta(N_ITEMSEED + ".meta", g_seed, META_CS)
    ensure_meta(N_BAGREPO + ".meta", g_repo, META_CS)
    ensure_meta(N_ITEMLIB_ASSET + ".meta", g_libasset, META_ASSET)
    ensure_meta(N_ITEMSEED_ASSET + ".meta", g_seedasset, META_ASSET)

    ensure_file(N_ITEMLIB, ITEMLIB_CS)
    ensure_file(N_ITEMSEED, ITEMSEED_CS)
    ensure_file(N_BAGREPO, BAGREPO_CS)

    lib = ASSET_HEAD % (g_lib, "ItemLibrary", "ItemLibrarySO")
    lib += "  items:\n"
    for _, g in ITEM_GUIDS:
        lib += "  - {fileID: 11400000, guid: %s, type: 2}\n" % g
    ensure_file(N_ITEMLIB_ASSET, lib, eol="\n")

    seed = ASSET_HEAD % (g_seed, "ItemSeed", "ItemSeedSO")
    seed += "  rows:\n"
    for cid, items in SEED_ROWS:
        seed += "  - characterId: %d\n" % cid
        seed += "    items:\n"
        if not items:
            seed += "    - {id: 0, count: 0}\n"
        for iid, cnt in items:
            seed += "    - id: %d\n      count: %d\n" % (iid, cnt)
    ensure_file(N_ITEMSEED_ASSET, seed, eol="\n")

    # ---- 2. GameSaveManager.cs ----
    edit(P_GAMESAVE, "doc-comment",
         "/// 纪律：这里不引用 CardItemSO，也不碰任何游戏逻辑。\n"
         "/// id 与 CardItemSO 的互相翻译交给 GameSession，\n"
         "/// 这样以后换存储介质（PlayerPrefs / 加密 / 云存档）只需要改这一个文件。",
         "/// 纪律：这里不引用 CardItemSO / ItemSO，也不碰任何游戏逻辑；\n"
         "///       SaveAll / LoadAll 只做编排，翻译交给各 Repository 与 LibrarySO。\n"
         "/// 这样以后换存储介质（PlayerPrefs / 加密 / 云存档）只需要改这一个文件。")

    edit(P_GAMESAVE, "doc-example",
         "/// 对外接口一律静态调用，例如 GameSaveManager.Save(data)。",
         "/// 对外接口一律静态调用，例如 GameSaveManager.SaveAll()。")

    edit(P_GAMESAVE, "version",
         "public const int Version = 2;",
         "public const int Version = 3;")

    edit(P_GAMESAVE, "item-save-classes",
         "    public List<CardEntrySave> cards = new List<CardEntrySave>();   // 重复 id 表示同名的多张\n"
         "}\n",
         "    public List<CardEntrySave> cards = new List<CardEntrySave>();   // 重复 id 表示同名的多张\n"
         "}\n"
         "\n"
         "/// <summary>\n"
         "/// 存档里某个角色背包的一条：物品 Id + 数量。\n"
         "/// JsonUtility 只序列化 public 字段，不要改成属性。\n"
         "/// </summary>\n"
         "[Serializable]\n"
         "public class ItemEntrySave\n"
         "{\n"
         "    public int id;\n"
         "    public int count;\n"
         "}\n"
         "\n"
         "/// <summary>\n"
         "/// 存档里某个角色的一条：他的背包。\n"
         "/// JsonUtility 只序列化 public 字段，不要改成属性。\n"
         "/// </summary>\n"
         "[Serializable]\n"
         "public class CharacterItemSave\n"
         "{\n"
         "    public int characterId;\n"
         "    public List<ItemEntrySave> items = new List<ItemEntrySave>();\n"
         "}\n")

    edit(P_GAMESAVE, "doc-field",
         "    public List<CharacterCardSave> characters = new List<CharacterCardSave>();\n}",
         "    public List<CharacterCardSave> characters = new List<CharacterCardSave>();\n"
         "\n"
         "    /// <summary>各角色的背包。字段名冻结，改名前先想清楚旧存档。</summary>\n"
         "    public List<CharacterItemSave> itemBags = new List<CharacterItemSave>();\n}")

    edit(P_GAMESAVE, "load-fallback",
         "            data.characters ??= new List<CharacterCardSave>();\n",
         "            data.characters ??= new List<CharacterCardSave>();\n"
         "            data.itemBags ??= new List<CharacterItemSave>();\n")

    edit(P_GAMESAVE, "migrate-v3",
         "            data.characters = new List<CharacterCardSave>();\n"
         "        }\n"
         "\n"
         "        data.version = Version;",
         "            data.characters = new List<CharacterCardSave>();\n"
         "        }\n"
         "\n"
         "        // v2 -> v3：新增物品背包。只补空列表，绝不动 characters。\n"
         "        if (data.version < 3)\n"
         "        {\n"
         "            data.itemBags ??= new List<CharacterItemSave>();\n"
         "        }\n"
         "\n"
         "        data.version = Version;")

    edit(P_GAMESAVE, "saveall-loadall",
         "    public static void Delete()",
         "    /// <summary>\n"
         "    /// 全项目唯一的落盘入口。新增一种存储，就在下面各加一行 FillSave。\n"
         "    /// </summary>\n"
         "    public static bool SaveAll()\n"
         "    {\n"
         "        CardSaveData data = new CardSaveData();\n"
         "\n"
         "        DeckRepository.FillSave(data);      // 卡组 -> data.characters\n"
         "        BagRepository.FillSave(data);       // 背包 -> data.itemBags\n"
         "\n"
         "        return Save(data);\n"
         "    }\n"
         "\n"
         "    /// <summary>\n"
         "    /// 全项目唯一的读档入口。必须在各 Repository 绑好库之后调用（GameManager.Awake）。\n"
         "    /// 各 ReadSave 必须能吃 null（= 无存档/存档损坏），自行清空并交给懒播种。\n"
         "    /// </summary>\n"
         "    public static void LoadAll()\n"
         "    {\n"
         "        CardSaveData data = Load();\n"
         "\n"
         "        DeckRepository.ReadSave(data);\n"
         "        BagRepository.ReadSave(data);\n"
         "    }\n"
         "\n"
         "    public static void Delete()")

    edit(P_GAMESAVE, "seal-save",
         "    public static bool Save(CardSaveData data)",
         "    private static bool Save(CardSaveData data)")

    edit(P_GAMESAVE, "seal-load",
         "    public static CardSaveData Load()",
         "    private static CardSaveData Load()")

    # ---- 3. DeckRepository.cs ----
    edit(P_DECKREPO, "init-doc",
         "/// <summary>启动时调用：绑卡池 + 绑种子表 + 尝试读档。</summary>",
         "/// <summary>启动时调用：绑卡池 + 绑种子表。读档由 GameSaveManager.LoadAll 负责。</summary>")

    edit(P_DECKREPO, "init-no-load",
         "            Debug.LogWarning(\"[DeckRepository] DeckSeedSO 为 null，首次播种将没有种子（新角色会是空卡组）\");\n"
         "        LoadFromSave();\n",
         "            Debug.LogWarning(\"[DeckRepository] DeckSeedSO 为 null，首次播种将没有种子（新角色会是空卡组）\");\n"
         "        // 读档统一由 GameSaveManager.LoadAll 触发，这里只绑库。\n")

    edit(P_DECKREPO, "fill-save",
         "    /// <summary>把内存所有角色数据落盘（SO -> (id, inBattle)）。</summary>\n"
         "    public static bool SaveToDisk()\n"
         "    {\n"
         "        CardSaveData save = new CardSaveData();\n",
         "    /// <summary>把内存所有角色数据填进存档文档（SO -> (id, inBattle)）。</summary>\n"
         "    public static void FillSave(CardSaveData save)\n"
         "    {\n"
         "        if (save == null) return;\n"
         "        save.characters.Clear();\n")

    edit(P_DECKREPO, "fill-save-tail",
         "            save.characters.Add(row);\n"
         "        }\n"
         "\n"
         "        return GameSaveManager.Save(save);\n"
         "    }\n",
         "            save.characters.Add(row);\n"
         "        }\n"
         "    }\n")

    edit(P_DECKREPO, "read-save",
         "    /// <summary>从磁盘读档并翻译成运行时数据（(id, inBattle) -> CardEntry）。</summary>\n"
         "    public static void LoadFromSave()\n"
         "    {\n"
         "        _map.Clear();\n"
         "\n"
         "        CardSaveData save = GameSaveManager.Load();\n"
         "        if (save == null || save.characters == null) return;\n",
         "    /// <summary>从存档文档翻译成运行时数据（(id, inBattle) -> CardEntry）。\n"
         "    /// save 为 null（无存档/存档损坏）时只清空，交给懒播种。</summary>\n"
         "    public static void ReadSave(CardSaveData save)\n"
         "    {\n"
         "        _map.Clear();\n"
         "\n"
         "        if (save == null || save.characters == null) return;\n")

    # ---- 4. Character_Bag.cs ----
    edit(P_CHARBAG, "setup",
         "    public void AddItems(ItemSO newItemSO, int count)\n"
         "    {\n"
         "        if (newItemSO == null || count <= 0) return;\n",
         "    /// <summary>\n"
         "    /// 从 BagRepository 取该角色的背包（读档优先，无存档则按种子播种）。\n"
         "    /// 必须在 BagRepository.Initialize 之后调用。\n"
         "    /// items 直接引用 Repository 里的那个 List 实例，不是拷贝，\n"
         "    /// 所以增删改就是对存档数据本身的增删改，不需要额外写回。\n"
         "    /// </summary>\n"
         "    public void Setup(int characterId)\n"
         "    {\n"
         "        if (characterId == 0)\n"
         "            Debug.LogError(\"[Bag] characterId 为 0（未在 Inspector 手填），背包会与别的角色串号，请补上\");\n"
         "\n"
         "        items = BagRepository.GetOrCreate(characterId);\n"
         "    }\n"
         "\n"
         "    public void AddItems(ItemSO newItemSO, int count)\n"
         "    {\n"
         "        if (newItemSO == null || count <= 0) return;\n")

    # ---- 5. Character_Battle.cs (has BOM) ----
    edit(P_CHARBAT, "bag-setup",
         "        // 卡组注入：从 DeckRepository 取该角色的出战卡组\n"
         "        if (cardBag != null) cardBag.Setup(characterId);\n",
         "        // 卡组注入：从 DeckRepository 取该角色的出战卡组\n"
         "        if (cardBag != null) cardBag.Setup(characterId);\n"
         "\n"
         "        // 背包注入：从 BagRepository 取该角色的背包\n"
         "        if (bag != null) bag.Setup(characterId);\n")

    # ---- 6. GameManager.cs ----
    edit(P_GAMEMGR, "fields",
         "    [Tooltip(\"首次播种用的卡组种子表（独立资产，不挂 prefab）。\")]\n"
         "    [SerializeField] private DeckSeedSO deckSeed;\n",
         "    [Tooltip(\"首次播种用的卡组种子表（独立资产，不挂 prefab）。\")]\n"
         "    [SerializeField] private DeckSeedSO deckSeed;\n"
         "\n"
         "    [Tooltip(\"全局物品池：Id 与 ItemSO 的唯一索引。BagRepository 启动时依赖它。\")]\n"
         "    [SerializeField] private ItemLibrarySO itemLibrary;\n"
         "\n"
         "    [Tooltip(\"首次播种用的物品种子表（独立资产，不挂 prefab）。\")]\n"
         "    [SerializeField] private ItemSeedSO itemSeed;\n")

    edit(P_GAMEMGR, "awake",
         "        DeckRepository.Initialize(cardLibrary, deckSeed);\n    }",
         "        // 顺序不能倒：先把各库绑好，再统一读档（ReadSave 要靠 _library 翻译 id）。\n"
         "        DeckRepository.Initialize(cardLibrary, deckSeed);\n"
         "        BagRepository.Initialize(itemLibrary, itemSeed);\n"
         "        GameSaveManager.LoadAll();\n"
         "    }")

    # ---- 7. UI_Panel_Deck.cs (gb18030) ----
    edit(P_PANELDECK, "saveall",
         "        if (DeckRepository.SaveToDisk())",
         "        if (GameSaveManager.SaveAll())")

    # ---- print results ----
    print("== edits ==")
    bad = 0
    for st, rel, label in RESULTS:
        if st == "FAIL":
            bad += 1
        print("%-5s %-52s %s" % (st, rel, label))

    print("\n== new files ==")
    for rel, guid in ((N_ITEMLIB, g_lib), (N_ITEMSEED, g_seed), (N_BAGREPO, g_repo),
                      (N_ITEMLIB_ASSET, g_libasset), (N_ITEMSEED_ASSET, g_seedasset)):
        p = os.path.join(ROOT, rel)
        exists = os.path.exists(p)
        print("%-52s %-8s guid=%s" % (rel, "ok" if exists else "MISSING", guid))
        if not exists:
            bad += 1

    print("\n== verify ==")
    for rel in (P_GAMESAVE, P_DECKREPO, P_CHARBAG, P_CHARBAT, P_GAMEMGR, P_PANELDECK,
                N_ITEMLIB, N_ITEMSEED, N_BAGREPO):
        p = os.path.join(ROOT, rel)
        raw, enc, bom, eol, text = read_any(p)
        crlf = raw.count(b"\r\n")
        bare = raw.replace(b"\r\n", b"").count(b"\n")
        o, c = brace_ok(text)
        flag = "OK" if (text.count("\ufffd") == 0 and o == c) else "BAD"
        if flag == "BAD":
            bad += 1
        print("%-6s %-52s %-9s bom=%-5s crlf=%-4d lf=%-4d braces=%d/%d" % (
            flag, rel, enc, bom, crlf, bare, o, c))

    for rel in (N_ITEMLIB_ASSET, N_ITEMSEED_ASSET):
        p = os.path.join(ROOT, rel)
        raw = open(p, "rb").read()
        print("%-6s %-52s %-9s bom=%-5s crlf=%-4d lf=%-4d" % (
            "OK", rel, probe(raw), raw.startswith(b"\xef\xbb\xbf"),
            raw.count(b"\r\n"), raw.replace(b"\r\n", b"").count(b"\n")))

    print("\n== guid consistency ==")
    for cs_meta, asset in ((N_ITEMLIB, N_ITEMLIB_ASSET), (N_ITEMSEED, N_ITEMSEED_ASSET)):
        gm = open(os.path.join(ROOT, cs_meta + ".meta"), "rb").read().decode("utf-8")
        ga = open(os.path.join(ROOT, asset), "rb").read().decode("utf-8")
        g_cs = [l.split("guid:")[1].strip() for l in gm.splitlines() if l.startswith("guid:")][0]
        g_ms = [l.split("guid:")[1].split(",")[0].strip() for l in ga.splitlines() if "m_Script:" in l][0]
        ok = g_cs == g_ms
        if not ok:
            bad += 1
        print("%-6s %s.cs.meta=%s  m_Script=%s" % ("OK" if ok else "BAD", cs_meta, g_cs, g_ms))

    print("\n==== DONE bad=%d ====" % bad)
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
