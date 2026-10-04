using System.Collections.Generic;
using UnityEngine;

public class Character_Patrol : MonoBehaviour
{
    [Header("Ñ²Âß")]
    public bool startPatrol = false;
    public List<Transform> patrolPoint = new List<Transform>();
    public float patrolTime;
    public int patrolIndex;

}
