using System.Collections.Generic;
using UnityEngine;

public class CharacterContainer : MonoBehaviour
{
    public RectTransform rect;

    [SerializeField] private float radius;

    public List<Character_Battle> characters = new List<Character_Battle>();
    public List<RectTransform> rectTransforms = new List<RectTransform>();

    public TurnOrderItemContainer turnOrderItemContainer;

    [SerializeField] private GameObject characterPrefab;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }
    private void Start()
    {
    }
    public void Init(List<GameObject> characterGroup,bool isPlayer)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            child.SetParent(null);
            Destroy(child.gameObject);
        }
        characters.Clear();
        rectTransforms.Clear();

        for (int i = 0; i < characterGroup.Count; i++)
        {
            AddCharacter(characterGroup[i], isPlayer);
        }
    }
    public void AddCharacter(bool isPlayer)
    {
        AddCharacter(characterPrefab,isPlayer);
    }
    public void AddCharacter(GameObject _character,bool isPlayer) 
    {
        GameObject newCharacter = Instantiate(_character, transform.position, Quaternion.identity, transform);
        newCharacter.SetActive(true);

        Character_Battle character = newCharacter.GetComponent<Character_Battle>();
        character.Init(isPlayer);
        ApplyItemPosition();
    }
    public void RemoveCharacter(Character_Battle targetChar)
    {
        if (targetChar == null) return;
        Destroy(targetChar.gameObject);
        ApplyItemPosition();
    }
    public void ApplyItemPosition()
    {
        GetAllChildren();

        Vector2[] targetPositions = CalculateCharacterPosition();

        for (int i = 0; i < characters.Count; i++)
        {
            var c = characters[i];
            if (c == null || c.tween == null) continue;
            if (!c.isActiveAndEnabled) continue;
            c.tween.SetTargetPosition(targetPositions[i]);
        }
    }
    private void GetAllChildren()
    {
        characters.Clear();
        rectTransforms.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Character_Battle character = transform.GetChild(i).GetComponent<Character_Battle>();
            rectTransforms.Add(character.rect);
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
