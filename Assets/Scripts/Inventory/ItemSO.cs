using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Item_", menuName = "沧澜界/物品", order = 0)]
public class ItemSO : ScriptableObject
{
    public int Id;
    public string itemName;
    public Sprite icon;
    [TextArea]
    public string description;

    public ItemType itemType;

    public float element_Metal = 0;
    public float element_Wood = 0;
    public float element_Water = 0;
    public float element_Fire = 0;
    public float element_Earth = 0;
}
public enum ItemType
{
    Consumable, //消耗品
    Material,   //材料
    QuestItem,  //任务物品
    Equipment   //装备（后续扩展）
}
