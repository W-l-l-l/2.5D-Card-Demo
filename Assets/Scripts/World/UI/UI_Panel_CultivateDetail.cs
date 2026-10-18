using UnityEngine;

public class UI_Panel_CultivateDetail : UI_Panel_Move
{
    [Header("左槽")]
    [UnityEngine.Tooltip("放材料的左槽，留空则从子物体里找")]
    [SerializeField] private Item itemSlot;
    [UnityEngine.Tooltip("左槽物品的悬浮提示，一般指向场景里那个 Tooltip")]
    [SerializeField] private Tooltip tooltip;

    protected override void Awake()
    {
        base.Awake();                       // 取 tween/rect；漏了会让基类 Start 复位时空引用

        if (itemSlot == null) itemSlot = GetComponentInChildren<Item>(true);
        if (itemSlot == null)
        {
            Debug.LogError("[CultivateDetail] 没找到 ItemSlot，材料放不进去");
            return;
        }

        // 左槽空了也得能点（空槽进加材料模式），所以常驻可点
        itemSlot.SetClickableWhenEmpty(true);
    }

    /// <summary>把待用材料显示到左槽，传 null 表示清空。</summary>
    public void SetMaterial(ItemRuntime material)
    {
        if (itemSlot == null) return;
        itemSlot.Init(material, tooltip);
    }
}
