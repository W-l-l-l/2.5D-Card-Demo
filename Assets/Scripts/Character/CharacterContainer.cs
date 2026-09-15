using System.Collections.Generic;
using UnityEngine;

public class CharacterContainer : MonoBehaviour
{
    [SerializeField] private float radius;

    [SerializeField] private List<Character> characters = new List<Character>();

    private void Awake()
    {
    }
    private void Start()
    {
        ApplyItemPosition();
    }
    private void GetAllChildren()
    {
        characters.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            Character character = transform.GetChild(i).GetComponent<Character>();
            characters.Add(character);
        }
    }
    public void ApplyItemPosition()
    {
        GetAllChildren();

        Vector2[] targetPositions = CalculateCharacterPosition();

        for (int i = 0; i < characters.Count; i++)
        {
            if (characters[i] != null)
            {
                characters[i].tween.SetTargetPosition(targetPositions[i]);
            }
        }
    }
    private Vector2[] CalculateCharacterPosition()
    {
        int count = characters.Count;
        Vector2[] targetPositions = new Vector2[count];
        if (count == 0) return targetPositions;
        if (count == 1)
        {
            targetPositions[0] = Vector2.zero;
            return targetPositions;
        }

        float startAngleDeg = 90f;
        float deltaAngleDeg = 360f / count;

        for (int i = 0; i < count; i++)
        {
            float angleDeg = startAngleDeg - i * deltaAngleDeg;
            float rad = angleDeg * Mathf.Deg2Rad;
            float x = radius * Mathf.Sin(rad);
            float y = radius * Mathf.Cos(rad);
            targetPositions[i] = new Vector2(x, y);
        }
        return targetPositions;
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
