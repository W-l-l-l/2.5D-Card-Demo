using UnityEngine;

public class Character_Stats : MonoBehaviour
{
    public Stat_Group statGroup;

    /// <summary>按 characterId 从 StatRepository 取属性；库里没有则懒播种。</summary>
    public void Setup_Stats(int characterId)
    {
        statGroup.Setup(StatRepository.GetOrCreate(characterId));
    }
}
