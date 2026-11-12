using System.Collections.Generic;
using UnityEngine;

/// <summary>休息面板的队伍列表: 按 teamMembers 逐行生成队员信息.</summary>
public class UI_Container_Rest_Team : MonoBehaviour
{
    [Tooltip("行模板, 留空则取子物体里第一个 UI_Team_Info")]
    [SerializeField] private UI_Team_Info template;

    private readonly List<UI_Team_Info> rows = new List<UI_Team_Info>();

    private void Awake()
    {
        if (template == null) template = GetComponentInChildren<UI_Team_Info>(true);

        if (template == null)
        {
            Debug.LogError("[UI_Container_Rest_Team] 缺少行模板 UI_Team_Info", this);
            return;
        }

        template.gameObject.SetActive(false);
    }

    /// <summary>按队员 id 列表重建所有行, 重复调用会先清空.</summary>
    public void Populate(List<int> teamMembers)
    {
        Clear();

        if (template == null || teamMembers == null || teamMembers.Count == 0) return;

        List<GameObject> prefabs = WorldCharacterRepository.ResolveTeam(teamMembers);

        for (int i = 0; i < teamMembers.Count; i++)
        {
            int id = teamMembers[i];
            if (id <= 0) continue;

            Character_Battle battle = null;
            if (prefabs != null && i < prefabs.Count && prefabs[i] != null)
                battle = prefabs[i].GetComponent<Character_Battle>();

            UI_Team_Info row = Instantiate(template, transform);
            row.gameObject.SetActive(true);
            row.Bind(battle, id);
            rows.Add(row);
        }
    }

    /// <summary>按仓库当前血量重刷所有行.</summary>
    public void RefreshHealth()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i] != null) rows[i].RefreshHealth();
        }
    }

    private void Clear()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i] != null) Destroy(rows[i].gameObject);
        }

        rows.Clear();
    }
}
