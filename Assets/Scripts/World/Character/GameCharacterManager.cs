using System.Collections.Generic;
using UnityEngine;

public class GameCharacterManager : MonoSingleton<GameCharacterManager>
{
    private List<Character> characters = new List<Character>();

    private void GetCharacters()
    {
        characters.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            Character c = transform.GetChild(i).GetComponent<Character>();
            if (c != null) characters.Add(c);   // 子物体不是角色就跳过
        }
    }
    public void Init()
    {
        GetCharacters();   // 原先从未调用，characters 永远是空列表

        for (int i = 0; i < characters.Count; i++)
        {
            characters[i].Init();
        }
    }
}
