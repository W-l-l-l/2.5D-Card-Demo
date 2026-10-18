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
            characters.Add(transform.GetChild(i).GetComponent<Character>());
        }
    }
    public void Init()
    {
        for (int i = 0; i < characters.Count; i++)
        {
            characters[i].Init();
        }
    }
}
