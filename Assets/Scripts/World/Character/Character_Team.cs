using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Character_Team
{
    public List<GameObject> members = new List<GameObject>();

    public void Init()
    {
        for(int i=0; i<members.Count; i++)
        {
            Character_Battle character = members[i].GetComponent<Character_Battle>();

            character.Init(character.isPlayer);
        }

    }
}
