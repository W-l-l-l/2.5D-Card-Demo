using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BuffLibrary", menuName = "沧澜界/Buff 图鉴", order = 11)]
public class BuffLibrary : ScriptableObject
{
    [Tooltip("全项目全部状态资产。一个 StatusId 一份；缺哪个，哪个状态在界面上就没图标没名字")]
    public BuffSO[] buffs;

    Dictionary<StatusId, BuffSO> _index;

    public BuffSO Get(StatusId id)
    {
        if (id == StatusId.None) return null;
        if (_index == null) BuildIndex();
        return _index.TryGetValue(id, out var so) ? so : null;
    }

    public string NameOf(StatusId id)
    {
        var so = Get(id);
        return so != null && !string.IsNullOrWhiteSpace(so.buffName) ? so.buffName : id.ToString();
    }

    public Sprite IconOf(StatusId id) => Get(id)?.icon;


    /// <summary>
    /// 建立索引。返回收录条数；发现重复 StatusId 或空槽时打警告。
    /// 资产在编辑器里被改动后由 OnValidate 置空，下次访问自动重建。
    /// </summary>
    public int BuildIndex()
    {
        _index = new Dictionary<StatusId, BuffSO>();
        if (buffs == null) return 0;

        for (int i = 0; i < buffs.Length; i++)
        {
            var so = buffs[i];
            if (so == null)
            {
                Debug.LogWarning($"[BuffLibrary] 第 {i} 格为空，请清理。", this);
                continue;
            }
            if (so.statusId == StatusId.None)
            {
                Debug.LogWarning($"[BuffLibrary] {so.name} 的 statusId 为 None，不会被索引。", this);
                continue;
            }
            if (_index.ContainsKey(so.statusId))
            {
                Debug.LogWarning($"[BuffLibrary] StatusId.{so.statusId} 重复：已收录 {_index[so.statusId].name}，本次跳过 {so.name}。", this);
                continue;
            }
            _index.Add(so.statusId, so);
        }

        return _index.Count;
    }

#if UNITY_EDITOR
    void OnValidate() => _index = null;   // 资产变了，索引作废
#endif
}
