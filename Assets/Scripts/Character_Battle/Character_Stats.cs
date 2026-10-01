using UnityEngine;

public class Character_Stats : MonoBehaviour
{
    public Stat_Group statGroup;

    public void Setup_Stats(Stat_SetupSO stat_SetupSO)
    {
        statGroup.Setup(stat_SetupSO);
    }
}
