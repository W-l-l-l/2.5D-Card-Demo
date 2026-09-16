using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TurnOrderItem_View : MonoBehaviour
{
    [SerializeField] private TurnOrderItem item;
    private Character character;

    [SerializeField] private Image frameImage;
    [SerializeField] private Image avatarImage;
    [SerializeField] private Image buffInatanceContainer;
    [SerializeField] private TextMeshProUGUI initiativeNumText;
    [SerializeField] private TextMeshProUGUI nameText;

    private void Awake()
    {
    }
    public void Init(Character character)
    {
        this.character = character;
        Refresh();
    }
    private void Refresh()
    {
        avatarImage.sprite = character.Avatar;
        nameText.text = character.CharacterName;
    }
}
