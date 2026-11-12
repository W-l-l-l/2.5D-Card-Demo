using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>地图面板: 生成随机分支图, 分发点击并滚动到当前节点.</summary>
public sealed class UI_Panel_Map : MonoBehaviour
{
    [SerializeField] private StageGenerator stageGenerator;

    [SerializeField] private ScrollRect scrollRect;

    [SerializeField] private int seed;

    [SerializeField] private bool scrollToCurrent = true;

    [Tooltip("点完节点先让高亮显示出来, 再切场景")]
    [SerializeField] private float battleEnterDelay = 0.25f;

    [Tooltip("休息面板在独立 Canvas 下, 只能按类型查找")]
    [SerializeField] private UI_Panel_Rest restPanel;

    [Tooltip("事件面板同样是独立 Canvas")]
    [SerializeField] private UI_Panel_Event eventPanel;

    [Tooltip("宝箱面板同样是独立 Canvas")]
    [SerializeField] private UI_Panel_Treasure treasurePanel;

    [Tooltip("节点模板库; 为空则完全走 MapEnemyTable 的默认分配")]
    [SerializeField] private MapNodeTemplateLibrarySO templateLibrary;

    private MapGraph graph;

    private MapProgress progress;

    private void Awake()
    {
        if (stageGenerator == null) stageGenerator = GetComponentInChildren<StageGenerator>(true);
        if (scrollRect == null) scrollRect = GetComponentInParent<ScrollRect>(true);

        Build();
    }

    private IEnumerator Start()
    {
        PushInfoOwner();

        if (!scrollToCurrent || progress == null) yield break;

        // 视口尺寸首帧可能为 0, 最多重试三帧
        for (int i = 0; i < 3; i++)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (ScrollTo(progress.Current)) yield break;
        }
    }

    private void Build()
    {
        if (stageGenerator == null)
        {
            Debug.LogError("[UI_Panel_Map] 未找到 StageGenerator", this);
            return;
        }

        // 从战斗回来复用本局种子, 首次进入才随机
        bool resume = MapSession.Active;
        int realSeed = resume
            ? MapSession.Seed
            : (seed != 0 ? seed : unchecked(Environment.TickCount ^ (GetInstanceID() * 397)));

        graph = MapGenerator.Build(stageGenerator.LayerCount, stageGenerator.ColumnCount, realSeed,
                                   templateLibrary);

        if (!graph.Validate(out string error))
        {
            Debug.LogError($"[Map] 图非法: {error}  seed={realSeed}");
        }
        else
        {
            int crossing = graph.FindCrossingLayer();

            if (crossing >= 0)
            {
                Debug.LogError($"[Map] 第 {crossing} 层存在交叉边  seed={realSeed}");
            }
            else
            {
                Debug.Log($"[Map] seed={realSeed}, layers={graph.LayerCount}, " +
                          $"nodes={graph.Nodes.Count}, edges={graph.Edges.Count}, resume={resume}");
            }
        }

        stageGenerator.Render(graph, OnNodeClicked);

        if (resume && MapSession.Current >= 0 && graph.GetNode(MapSession.Current) != null)
        {
            progress = new MapProgress(graph, MapSession.Visited, MapSession.Current);
        }
        else
        {
            if (!resume) MapSession.Begin(realSeed);
            progress = new MapProgress(graph);
        }

        SaveSession();
        stageGenerator.SetState(progress);
    }

    private void OnNodeClicked(int id)
    {
        if (progress == null) return;
        if (!progress.TryMove(id)) return;

        MapNode node = graph.GetNode(id);
        if (node == null) return;

        SaveSession();
        stageGenerator.SetState(progress);

        if (scrollToCurrent) ScrollTo(id);

        if (node.Type == MapNodeType.End)
        {
            StartCoroutine(ReturnToWorld());
            return;
        }

        if (node.Type == MapNodeType.Rest)
        {
            ShowRest();
            return;
        }

        if (node.Type == MapNodeType.Event)
        {
            ShowEvent(id);
            return;
        }

        if (node.Type == MapNodeType.Treasure)
        {
            ShowTreasure(node);
            return;
        }

        if (node.IsBattleNode)
        {
            StartCoroutine(EnterBattle(node));
            return;
        }

        LogPool.Show(MapNodeStyle.NameOf(node.Type) + "节点, 暂未开放");
    }

    /// <summary>休息节点: 打开面板让玩家二选一, 节点不可回退.</summary>
    private void ShowRest()
    {
        if (restPanel == null)
            restPanel = FindFirstObjectByType<UI_Panel_Rest>(FindObjectsInactive.Include);

        if (restPanel != null)
        {
            restPanel.Open();
            return;
        }

        // 面板缺失时也要给回血, 否则这个节点白吃
        LogPool.Show("休息面板缺失, 已直接调息");
        MapRestNode.Heal(MapRestNode.TeamRow(), MapRestNode.RestHealRatio);
    }

    /// <summary>事件节点: 按节点 id 与地图种子取事件, 打开面板二选一.</summary>
    private void ShowEvent(int nodeId)
    {
        if (eventPanel == null)
            eventPanel = FindFirstObjectByType<UI_Panel_Event>(FindObjectsInactive.Include);

        MapEvent evt = MapEventTable.Roll(nodeId, MapSession.Seed);

        if (eventPanel == null || evt == null)
        {
            // 面板或事件缺失时给个保底结果, 别让节点白吃
            LogPool.Show("事件未能展开, 全队恢复 10% 气血");
            MapParty.Heal(MapParty.TeamRow(), 0.1f);
            return;
        }

        eventPanel.Open(evt);
    }

    /// <summary>宝箱节点: 奖励在生成时已定好, 点「打开」才发放.</summary>
    private void ShowTreasure(MapNode node)
    {
        if (treasurePanel == null)
            treasurePanel = FindFirstObjectByType<UI_Panel_Treasure>(FindObjectsInactive.Include);

        if (treasurePanel != null)
        {
            treasurePanel.Open(node);
            return;
        }

        // 面板缺失时直接发放, 别让节点白吃
        OpenTreasureDirect(node);
    }

    /// <summary>没有面板时的保底发放: 逐条进背包并播报.</summary>
    private void OpenTreasureDirect(MapNode node)
    {
        WorldCharacterSave row = MapParty.TeamRow();
        if (row == null)
        {
            LogPool.Show("角色数据丢失, 无法开启宝箱");
            return;
        }

        List<string> parts = new List<string>();

        for (int i = 0; i < node.Loot.Count; i++)
        {
            ItemEntrySave e = node.Loot[i];
            if (e == null || e.count <= 0) continue;
            if (!MapParty.GiveMaterial(row, e.id, e.count)) continue;
            parts.Add($"{MapParty.ItemName(e.id)}×{e.count}");
        }

        LogPool.Show(parts.Count == 0 ? "宝箱是空的" : "开启宝箱: " + string.Join(", ", parts));
    }

    /// <summary>按节点配置进战斗: 玩家队伍来自世界数据, 敌人来自节点.</summary>
    private IEnumerator EnterBattle(MapNode node)
    {
        yield return new WaitForSecondsRealtime(battleEnterDelay);

        WorldCharacterSave row = WorldCharacterRepository.Get(WorldCharacterRepository.PlayerId);
        if (row == null)
        {
            LogPool.Show("玩家队伍丢失, 无法进入战斗");
            yield break;
        }

        List<GameObject> players = WorldCharacterRepository.ResolveTeam(row.teamMembers);
        List<GameObject> enemies = WorldCharacterRepository.ResolveTeam(new List<int>(node.EnemyCharacterIds));

        if (players == null || players.Count == 0)
        {
            LogPool.Show("玩家队伍为空, 无法进入战斗");
            yield break;
        }

        if (enemies == null || enemies.Count == 0)
        {
            LogPool.Show("该节点未配置敌人");
            yield break;
        }

        GameSession.SetTeams(players, enemies);

        // 秘境战斗不认世界敌人: 置 0 防止胜利时误标世界敌人已击败
        GameSession.PendingEnemyId = 0;

        // 奖励以节点为准, 传空表也会清掉上一场残留
        GameSession.SetPendingLoot(new List<ItemEntrySave>(node.Loot));

        GameSession.InSecretBattle = true;

        GameManager.Scene.ChangeToBattleScene();
    }

    /// <summary>终点: 等一会儿让高亮显示出来, 再回秘境入口场景.</summary>
    private IEnumerator ReturnToWorld()
    {
        yield return new WaitForSecondsRealtime(0.4f);

        // 通关 = 保留秘境内收益: 删掉回滚点并固化当前数据
        GameSaveManager.DeleteSecretSnapshot();
        GameSaveManager.SaveAll();

        string target = string.IsNullOrEmpty(GameSession.SecretEntryScene)
            ? "SampleScene"
            : GameSession.SecretEntryScene;

        GameManager.Scene.ChangeScene(target);
    }

    /// <summary>地图里没有 Character 实例, 用事件把队伍首个成员注入信息面板.</summary>
    private void PushInfoOwner()
    {
        WorldCharacterSave row = WorldCharacterRepository.Get(WorldCharacterRepository.PlayerId);
        if (row == null) return;

        List<GameObject> prefabs = WorldCharacterRepository.ResolveTeam(row.teamMembers);
        if (prefabs == null || prefabs.Count == 0) return;

        Character_Battle battle = prefabs[0].GetComponent<Character_Battle>();
        if (battle == null) return;

        EventCenter.CallChangeCharacterEvent(battle);
    }

    /// <summary>把当前进度写进跨场景会话, 战斗回来靠它恢复.</summary>
    private void SaveSession()
    {
        if (progress == null) return;
        MapSession.Record(progress.Current, progress.Visited);
    }

    /// <summary>把指定节点滚到视口中央, 成功返回 true.</summary>
    private bool ScrollTo(int id)
    {
        if (scrollRect == null || scrollRect.content == null || scrollRect.viewport == null) return false;

        MapNodeItem item = stageGenerator == null ? null : stageGenerator.GetItem(id);
        if (item == null) return false;

        float contentH = scrollRect.content.rect.height;
        float viewH = scrollRect.viewport.rect.height;
        float hidden = contentH - viewH;

        if (hidden <= 0f || viewH <= 0f) return false;

        float offset = contentH * 0.5f + item.Rect.anchoredPosition.y - viewH * 0.5f;

        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(offset / hidden);
        return true;
    }
}
