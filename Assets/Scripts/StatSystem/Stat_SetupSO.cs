using UnityEngine;

[CreateAssetMenu(fileName = "StatSetup_", menuName = "沧澜界/角色基础属性配置")]
public class Stat_SetupSO : ScriptableObject
{
    [Header("角色基础属性")]
    public float maxHp =100;
    public float attack = 100;
    public float defense = 100;
    public float speed = 100;
    public float critChance = 5;
    public float critDamage = 110;
    public float maxMana = 100;
    public float manaRegen = 1;
    public float damageBoost = 0;
    public float damageResist = 0;
}
