using System;
using UnityEngine;

public class EventCenter : MonoBehaviour
{
    public static event Action<Character> ChangeCharacterEvent;
    public static void CallChangeCharacterEvent(Character character)
    {
        ChangeCharacterEvent?.Invoke(character);
    }

}
