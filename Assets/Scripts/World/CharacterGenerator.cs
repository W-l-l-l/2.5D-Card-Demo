using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 世界角色生成：玩家接管场景里手摆的 Player，敌人按世界数据生成。
/// 位置 / 队伍 / 击败状态全部来自 WorldCharacterRepository。
///
/// 顺序不能倒：先播种，再接管玩家，再清手摆敌人，最后生成敌人。
/// 不调 Character.Init：那会遍历 team.members 里的 prefab 资产并把 Qi 等写回资产。
/// </summary>
public class CharacterGenerator : MonoBehaviour
{
    private void Start()
    {
        WorldCharacterRepository.SeedIfEmpty();

        AdoptPlayer();
        ClearHandPlacedEnemies();
        SpawnEnemies();
    }

    /// <summary>把实时位置写回内存（存档 / 进战斗前调用）。</summary>
    public void Capture()
    {
        WorldCharacterRepository.CaptureAll();
    }

    /// <summary>玩家唯一，直接接管场景实例，不实例化。</summary>
    private void AdoptPlayer()
    {
        Player player = GetComponentInChildren<Player>(true);
        if (player == null)
        {
            Debug.LogError("[Generator] CharacterGenerator 下没有 Player，玩家位置无法恢复", this);
            return;
        }

        WorldCharacterSave row = WorldCharacterRepository.Get(WorldCharacterRepository.PlayerId);
        if (row == null)
        {
            Debug.LogWarning("[Generator] 世界数据里没有玩家行（id=0），玩家保持场景默认位置");
            return;
        }

        ApplyTransform(player, row);
        ApplyTeam(player, row);
    }

    /// <summary>清掉场景里手摆的敌人，避免和生成物重复。</summary>
    private void ClearHandPlacedEnemies()
    {
        Enemy[] handPlaced = GetComponentsInChildren<Enemy>(true);
        for (int i = 0; i < handPlaced.Length; i++)
        {
            if (handPlaced[i] == null) continue;
            Destroy(handPlaced[i].gameObject);
        }
    }

    private void SpawnEnemies()
    {
        foreach (WorldCharacterSave row in WorldCharacterRepository.All())
        {
            if (row == null || row.id == WorldCharacterRepository.PlayerId) continue;
            if (row.defeated) continue;

            if (!WorldCharacterRepository.TryGetPrefab(row.kindId, out GameObject prefab))
            {
                Debug.LogWarning($"[Generator] id={row.id} 的 kindId={row.kindId} 不在索引里，已跳过");
                continue;
            }

            // 玩家唯一: 场景已有一个 Player, 指向玩家外观的 prefab 不能再生成
            if (prefab.GetComponent<Player>() != null)
            {
                Debug.LogWarning($"[Generator] id={row.id} 的 kindId={row.kindId} 指向玩家 prefab {prefab.name}，已跳过");
                continue;
            }

            GameObject go = Instantiate(prefab, transform);
            go.name = "Character_" + row.id;

            Character c = go.GetComponent<Character>();
            if (c == null)
            {
                Debug.LogError($"[Generator] prefab {prefab.name} 上没有 Character 组件，已销毁", this);
                Destroy(go);
                continue;
            }

            if (c is Enemy enemy) enemy.id = row.id;   // 身份由存档决定，prefab 上的值只是默认值

            ApplyTransform(c, row);
            ApplyTeam(c, row);
            DisablePatrol(c);
        }
    }

    /// <summary>位置：物理位置与 transform 都要写，否则会被物理步覆盖。</summary>
    private static void ApplyTransform(Character c, WorldCharacterSave row)
    {
        Vector3 p = row.position;
        if (c.rb != null) c.rb.position = p;
        c.transform.position = p;
    }

    /// <summary>队伍只存 characterId，这里翻译回战斗 prefab。</summary>
    private static void ApplyTeam(Character c, WorldCharacterSave row)
    {
        if (c.team == null) return;

        List<GameObject> members = WorldCharacterRepository.ResolveTeam(row.teamMembers);
        if (members != null) c.team.members = members;
    }

    /// <summary>巡逻这一版不做：清空路线，敌人停在原地。</summary>
    private static void DisablePatrol(Character c)
    {
        Character_Patrol patrol = c.GetComponent<Character_Patrol>();
        if (patrol == null) return;

        patrol.startPatrol = false;
        if (patrol.patrolPoint != null) patrol.patrolPoint.Clear();
    }
}
