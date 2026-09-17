using System.Collections.Generic;
using UnityEngine;

public class CharacterContainer : MonoBehaviour
{
    public RectTransform rect;

    [SerializeField] private float radius;

    public List<Character> characters = new List<Character>();
    public List<RectTransform> rectTransform = new List<RectTransform>();

    [SerializeField] private TurnOrderItemContainer turnOrderItemContainer;

    [SerializeField] private GameObject characterPrefab;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }
    private void Start()
    {
        AddCharacter();
    }
    public void AddCharacter()
    {
        GameObject newCharacter = Instantiate(characterPrefab, transform.position, Quaternion.identity, transform);
        Character character = newCharacter.GetComponent<Character>();
        turnOrderItemContainer?.AddTurnOrderItem(character);

        ApplyItemPosition();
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
    private void GetAllChildren()
    {
        characters.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            Character character = transform.GetChild(i).GetComponent<Character>();
            rectTransform.Add(character.rect);
            characters.Add(character);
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
