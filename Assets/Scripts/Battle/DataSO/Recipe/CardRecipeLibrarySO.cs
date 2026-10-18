using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 合成配方库：CardRecipeSO 的唯一索引（按 resultCardId）。
///
/// 一条纪律：所有「resultCardId -> 配方」的翻译都必须走这里，
/// 其余模块不得散落遍历配方资产，否则改表时会各读各的。
///
/// 运行时懒建字典，首次访问时建立；编辑器里改 recipes 后需重进播放模式。
/// </summary>
[CreateAssetMenu(fileName = "CardRecipeLibrary_", menuName = "沧澜界/合成配方库", order = 7)]
public class CardRecipeLibrarySO : ScriptableObject
{
    [Tooltip("全项目所有配方。resultCardId 必须唯一，重复以第一条为准。")]
    public List<CardRecipeSO> recipes = new List<CardRecipeSO>();

    private Dictionary<int, CardRecipeSO> _map;

    /// <summary>全部配方（Craft 遍历用）。</summary>
    public IReadOnlyList<CardRecipeSO> All => recipes;

    /// <summary>建索引。resultCardId 重复时保留第一条并告警。</summary>
    public void BuildIndex()
    {
        _map = new Dictionary<int, CardRecipeSO>();
        if (recipes == null) return;

        for (int i = 0; i < recipes.Count; i++)
        {
            CardRecipeSO recipe = recipes[i];
            if (recipe == null)
            {
                Debug.LogWarning($"[RecipeLibrary] recipes[{i}] 为空，已跳过");
                continue;
            }
            if (_map.ContainsKey(recipe.resultCardId))
            {
                Debug.LogWarning($"[RecipeLibrary] resultCardId={recipe.resultCardId} 重复，已跳过");
                continue;
            }
            _map.Add(recipe.resultCardId, recipe);
        }
    }

    /// <summary>按产物卡号取配方。不存在返回 null。</summary>
    public CardRecipeSO Get(int resultCardId)
    {
        TryGet(resultCardId, out CardRecipeSO recipe);
        return recipe;
    }

    /// <summary>按产物卡号取配方。失败不抛异常，由调用方跳过。</summary>
    public bool TryGet(int resultCardId, out CardRecipeSO recipe)
    {
        recipe = null;
        if (_map == null) BuildIndex();
        if (_map == null) return false;
        return _map.TryGetValue(resultCardId, out recipe);
    }

    /// <summary>清掉运行时索引（编辑器热重载或手动改 recipes 后调用）。</summary>
    public void Invalidate() => _map = null;

    private void OnValidate() => _map = null;
}
