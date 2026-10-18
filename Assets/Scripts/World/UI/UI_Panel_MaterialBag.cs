using System;
using UnityEngine;

public class UI_Panel_MaterialBag : UI_Panel_Move
{
    [Tooltip("材料格子容器；留空则从子物体里找")]
    [SerializeField] private Inventory inventory;

    /// <summary>点了某一格材料。只放行 Material 类型，其余不报。</summary>
    public event Action<ItemRuntime> MaterialPicked;

    protected override void Awake()
    {
        base.Awake();                       // 取 tween/rect；漏了会让基类 Start 复位时空引用

        if (inventory == null) inventory = GetComponentInChildren<Inventory>(true);
        if (inventory == null)
        {
            Debug.LogError("[MaterialBag] 没找到 Inventory，材料不会显示");
            return;
        }

        inventory.OnItemClicked += HandleItemClicked;
    }

    /// <summary>绑角色：取该角色背包，并只显示材料。</summary>
    public void Init(Character_Battle character)
    {
        if (inventory == null) return;
        inventory.Init(character);
        inventory.SetFilter(ItemType.Material);
    }
    /// <summary>背包数据变了之后重取一次。</summary>
    public void Refresh()
    {
        if (inventory == null) return;
        inventory.Reload();
    }

    /// <summary>背包里被点的一格：只放行材料，转给上层。</summary>
    private void HandleItemClicked(ItemRuntime item)
    {
        if (item == null || item.itemSO == null) return;
        if (item.itemSO.itemType != ItemType.Material) return;
        MaterialPicked?.Invoke(item);
    }
}
